using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using Discord;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace Nocturne;

public sealed class NocturneDiscordPresence : MonoBehaviour
{
    private const long AppId = 1523454610860412999L;
    private const float Tick = 2f;
    private const float AckTimeout = 10f;
    private const string Site = "https://discord.gg/cP4MrVUfM7";
    private const int MaxFrameSize = 1024 * 1024;

    private static NocturneDiscordPresence _instance;
    internal static bool OverridesGamePresence => _instance?._published == true;

    private readonly object _pipeLock = new object();
    private readonly object _writeLock = new object();
    private NamedPipeClientStream _pipe;
    private bool _writePending;
    private string _pendingNonce;
    private string _pendingBody;
    private float _ackBy;
    private volatile bool _published;
    private volatile bool _up;
    private volatile bool _dialing;
    private volatile bool _dialFail;
    private volatile bool _destroyed;
    private volatile int _gen;
    private long _start;
    private float _next;
    private float _retryAt = -1f;
    private int _fails;
    private string _last;
    private int _pid;

    public void Start()
    {
        _start = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        using var process = Process.GetCurrentProcess();
        _pid = process.Id;
        _instance = this;
    }

    public void FixedUpdate()
    {
        if (Application.platform == RuntimePlatform.Android || _destroyed)
            return;

        if (!NocturneConfig.DiscordPresence.Value)
        {
            NamedPipeClientStream pipe;
            lock (_pipeLock)
            {
                if (!_up && !_dialing)
                    return;
                _gen++;
                pipe = _pipe;
                ClearConnection();
                _retryAt = -1f;
            }
            if (pipe != null)
                ThreadPool.QueueUserWorkItem(_ => pipe.Dispose());
            return;
        }

        if (!_up)
        {
            if (_dialing)
                return;
            if (_dialFail)
            {
                _dialFail = false;
                _fails++;
                _retryAt = Time.unscaledTime + (_fails < 5 ? 30f : 120f);
                return;
            }
            if (_retryAt >= 0f && Time.unscaledTime < _retryAt)
                return;
            _dialing = true;
            ThreadPool.QueueUserWorkItem(DialWork, _gen);
            return;
        }

        _fails = 0;
        _retryAt = -1f;
        float now = Time.unscaledTime;
        NamedPipeClientStream expired = null;
        lock (_pipeLock)
        {
            if (_pendingNonce != null && now >= _ackBy)
            {
                expired = _pipe;
                ClearConnection(retry: true);
            }
        }
        if (expired != null)
        {
            ThreadPool.QueueUserWorkItem(_ => expired.Dispose());
            return;
        }
        if (now < _next)
            return;
        _next = now + Tick;
        Push(now);
    }

    [HideFromIl2Cpp]
    private void DialWork(object state) => Dial((int)state);

    public void OnDestroy()
    {
        _destroyed = true;
        if (ReferenceEquals(_instance, this))
            _instance = null;

        NamedPipeClientStream pipe;
        lock (_pipeLock)
        {
            _gen++;
            pipe = _pipe;
            ClearConnection();
        }
        if (pipe != null)
            ThreadPool.QueueUserWorkItem(_ => pipe.Dispose());
    }

    [HideFromIl2Cpp]
    private void Dial(int gen)
    {
        bool dialingReleased = false;
        try
        {
            for (int i = 0; i < 10; i++)
            {
                if (_destroyed || gen != _gen)
                    return;
                NamedPipeClientStream p = null;
                try
                {
                    p = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut, PipeOptions.Asynchronous);
                    p.Connect(200);
                    if (!p.IsConnected || !WriteFrame(p, 0, "{\"v\":1,\"client_id\":\"" + AppId + "\"}"))
                    {
                        p.Dispose();
                        continue;
                    }

                    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                    {
                        if (!ReadFrame(p, timeout.Token, out int op, out byte[] payload) || op != 1 || !IsReady(payload))
                        {
                            p.Dispose();
                            continue;
                        }
                    }

                    lock (_pipeLock)
                    {
                        if (_destroyed || gen != _gen)
                        {
                            p.Dispose();
                            return;
                        }
                        _pipe = p;
                        _up = true;
                    }
                    dialingReleased = true;
                    _dialing = false;
                    ReadLoop(p, gen);
                    return;
                }
                catch (Exception ex) when (ex is IOException or TimeoutException or OperationCanceledException or InvalidOperationException or UnauthorizedAccessException or JsonException)
                {
                    p?.Dispose();
                }
            }
            if (!_destroyed && gen == _gen)
                _dialFail = true;
        }
        finally
        {
            if (!dialingReleased)
                _dialing = false;
        }
    }

    [HideFromIl2Cpp]
    private static bool IsReady(byte[] payload)
    {
        using (JsonDocument doc = JsonDocument.Parse(payload))
        {
            JsonElement root = doc.RootElement;
            return root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("evt", out JsonElement evt) &&
                evt.ValueKind == JsonValueKind.String && evt.GetString() == "READY";
        }
    }

    [HideFromIl2Cpp]
    private static bool ReadFrame(NamedPipeClientStream pipe, CancellationToken token, out int op, out byte[] payload)
    {
        op = 0;
        payload = null;
        byte[] header = new byte[8];
        if (!ReadExact(pipe, header, token))
            return false;
        op = BitConverter.ToInt32(header, 0);
        int length = BitConverter.ToInt32(header, 4);
        if (length < 0 || length > MaxFrameSize)
            return false;
        payload = new byte[length];
        return ReadExact(pipe, payload, token);
    }

    [HideFromIl2Cpp]
    private static bool ReadExact(NamedPipeClientStream pipe, byte[] buffer, CancellationToken token)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int count = pipe.ReadAsync(buffer, offset, buffer.Length - offset, token).GetAwaiter().GetResult();
            if (count == 0)
                return false;
            offset += count;
        }
        return true;
    }

    [HideFromIl2Cpp]
    private void ReadLoop(NamedPipeClientStream pipe, int gen)
    {
        try
        {
            while (ReadFrame(pipe, CancellationToken.None, out int op, out byte[] payload))
            {
                if (op == 2)
                    break;
                if (op == 1)
                    HandleReply(pipe, payload);
                if (op == 3)
                {
                    lock (_writeLock)
                        if (!WriteFrameBytes(pipe, 4, payload))
                            break;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException or JsonException)
        {
        }
        finally
        {
            lock (_pipeLock)
            {
                if (_pipe == pipe && gen == _gen)
                    ClearConnection(retry: true);
            }
            pipe.Dispose();
        }
    }

    [HideFromIl2Cpp]
    private void HandleReply(NamedPipeClientStream pipe, byte[] payload)
    {
        using var doc = JsonDocument.Parse(payload);
        JsonElement root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("nonce", out var nonce) || nonce.ValueKind != JsonValueKind.String)
            return;
        string id = nonce.GetString();
        bool error = root.TryGetProperty("evt", out var evt) && evt.ValueKind == JsonValueKind.String && evt.GetString() == "ERROR";
        lock (_pipeLock)
        {
            if (_pipe != pipe || _pendingNonce == null || _pendingNonce != id)
                return;
            _published = !error;
            _last = error ? null : _pendingBody;
            _pendingNonce = null;
            _pendingBody = null;
        }
    }

    [HideFromIl2Cpp]
    private void Push(float now)
    {
        string details = "💎 NocturneMenu · v" + NocturnePlugin.PluginVersion;
        string state = Scene();
        string large = LargeText();
        var party = Party();

        var sb = new StringBuilder(640);
        sb.Append("{\"cmd\":\"SET_ACTIVITY\",\"args\":{\"pid\":").Append(_pid);
        sb.Append(",\"activity\":{\"details\":\"");
        Esc(sb, details);
        sb.Append("\",\"state\":\"");
        Esc(sb, state);
        sb.Append("\",\"timestamps\":{\"start\":").Append(_start).Append('}');
        if (party != null)
        {
            sb.Append(",\"party\":{\"id\":\"");
            Esc(sb, party.Value.id);
            sb.Append("\",\"size\":[").Append(party.Value.cur).Append(',').Append(party.Value.max).Append("]}");
        }
        sb.Append(",\"assets\":{\"large_image\":\"nocturne\",\"large_text\":\"");
        Esc(sb, large);
        sb.Append("\"}");
        sb.Append(",\"buttons\":[{\"label\":\"Discord\",\"url\":\"");
        Esc(sb, Site);
        sb.Append("\"}]");
        sb.Append("}}");

        string body = sb.ToString();
        NamedPipeClientStream pipe;
        string nonce;
        lock (_pipeLock)
        {
            if (!_up || _writePending || _pendingNonce != null || body == _last)
                return;
            pipe = _pipe;
            nonce = Guid.NewGuid().ToString();
            _pendingNonce = nonce;
            _pendingBody = body;
            _ackBy = now + AckTimeout;
            _writePending = true;
        }
        string frame = sb.Append(",\"nonce\":\"").Append(nonce).Append("\"}").ToString();
        ThreadPool.QueueUserWorkItem(_ => SendActivity(pipe, frame));
    }

    [HideFromIl2Cpp]
    private void SendActivity(NamedPipeClientStream pipe, string frame)
    {
        bool sent;
        lock (_writeLock)
            sent = WriteFrame(pipe, 1, frame);
        lock (_pipeLock)
        {
            if (_pipe != pipe)
                return;
            _writePending = false;
            if (sent)
                return;
            ClearConnection(retry: true);
        }
        pipe.Dispose();
    }

    [HideFromIl2Cpp]
    private static string Scene()
    {
        string m = MapName();
        string tail = m != null ? " · " + m : "";
        if (MeetingHud.Instance != null)
            return "🗳 " + NocturneText.T("Собрание", "Meeting") + tail;
        if (ShipStatus.Instance != null)
            return "🎮 " + NocturneText.T("В игре", "In game") + tail;
        if (LobbyBehaviour.Instance != null)
            return "🚪 " + NocturneText.T("Лобби", "Lobby") + tail;
        return "🌟 " + NocturneText.T("В меню", "In menu");
    }

    [HideFromIl2Cpp]
    private static string LargeText()
    {
        string m = MapName();
        if (m != null && (LobbyBehaviour.Instance != null || ShipStatus.Instance != null))
            return "Nocturne for Among Us • " + m;
        return "Nocturne for Among Us";
    }

    [HideFromIl2Cpp]
    private static string MapName()
    {
        GameOptionsManager gm = GameOptionsManager.Instance;
        if (gm == null || !gm.HasOptions)
            return null;
        switch (gm.CurrentGameOptions.MapId)
        {
            case 0: return "The Skeld";
            case 1: return "Mira HQ";
            case 2: return "Polus";
            case 3: return "dlekS";
            case 4: return "Airship";
            case 5: return "Fungle";
        }
        return null;
    }

    [HideFromIl2Cpp]
    private static (int cur, int max, string id)? Party()
    {
        if (LobbyBehaviour.Instance == null && ShipStatus.Instance == null)
            return null;
        int max = 15;
        GameOptionsManager gm = GameOptionsManager.Instance;
        if (gm != null && gm.HasOptions)
            max = gm.CurrentGameOptions.MaxPlayers;
        int cur = 0;
        var c = AmongUsClient.Instance != null ? AmongUsClient.Instance.allClients : null;
        if (c != null)
            cur = c.Count;
        if (cur <= 0 && PlayerControl.AllPlayerControls != null)
            cur = PlayerControl.AllPlayerControls.Count;
        if (cur <= 0)
            return null;
        if (max < cur)
            max = cur;
        if (max <= 0)
            max = 15;
        string id = "nocturne-party";
        if (AmongUsClient.Instance != null)
        {
            int g = AmongUsClient.Instance.GameId;
            if (g != 0)
                id = "au-" + g;
        }
        return (cur, max, id);
    }

    [HideFromIl2Cpp]
    private static void Esc(StringBuilder sb, string s)
    {
        if (s == null)
            return;
        foreach (char c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20)
                        sb.AppendFormat("\\u{0:X4}", (int)c);
                    else
                        sb.Append(c);
                    break;
            }
        }
    }

    [HideFromIl2Cpp]
    private static bool WriteFrame(NamedPipeClientStream pipe, int op, string json) =>
        WriteFrameBytes(pipe, op, Encoding.UTF8.GetBytes(json));

    [HideFromIl2Cpp]
    private static bool WriteFrameBytes(NamedPipeClientStream pipe, int op, byte[] data)
    {
        try
        {
            if (pipe == null || !pipe.IsConnected)
                return false;
            byte[] frame = new byte[8 + data.Length];
            BitConverter.GetBytes(op).CopyTo(frame, 0);
            BitConverter.GetBytes(data.Length).CopyTo(frame, 4);
            data.CopyTo(frame, 8);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            pipe.WriteAsync(frame, 0, frame.Length, timeout.Token).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or OperationCanceledException)
        {
            return false;
        }
    }

    [HideFromIl2Cpp]
    private void ClearConnection(bool retry = false)
    {
        _pipe = null;
        _writePending = false;
        _pendingNonce = null;
        _pendingBody = null;
        _published = false;
        _last = null;
        _dialFail = retry;
        _up = false;
    }
}

[HarmonyPatch(typeof(ActivityManager), nameof(ActivityManager.UpdateActivity))]
internal static class NocturneDiscordSilence
{
    public static bool Prefix() => !NocturneDiscordPresence.OverridesGamePresence;
}
