using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using UnityEngine;
using NetPing = System.Net.NetworkInformation.Ping;

namespace Nocturne;

internal static class ServerPicker
{
    private const int TimeoutMs = 1200;
    private const float Period = 45f;
    private const float Gain = 0.25f;
    private const float Smooth = 0.35f;
    private const int MissesToDrop = 2;

    private sealed class Entry
    {
        internal readonly string Addr;
        internal readonly string Ip;
        internal readonly ushort Port;
        internal float Ms = -1f;
        internal int Miss;

        internal Entry(string addr, string ip, ushort port)
        {
            Addr = addr;
            Ip = ip;
            Port = port;
        }
    }

    private static readonly List<Entry> _pool = new List<Entry>();
    private static readonly object _sync = new object();
    private static Task _job;
    private static float _due;
    private static bool _primed;

    internal static void Tick()
    {
        Load();
        if (!NocturneConfig.AutoServerPick.Value)
            return;

        Task job = _job;
        if (job != null)
        {
            if (!job.IsCompleted)
                return;
            _job = null;
            if (job.IsFaulted)
                _ = job.Exception;
            Choose();
        }

        if (Time.realtimeSinceStartup < _due)
            return;
        _due = Time.realtimeSinceStartup + Period;
        Refresh();
    }

    private static void Load()
    {
        lock (_sync)
        {
            if (_primed)
                return;
            _primed = true;

            string raw = NocturneConfig.ServerPickList.Value ?? string.Empty;
            string[] parts = raw.Split(new[] { ',', ';', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
                Add(parts[i]);

            string ip = (NocturneConfig.CustomServerIp.Value ?? string.Empty).Trim();
            if (Patches.CustomServer.Valid(ip))
                Add(ip + ":" + NocturneConfig.CustomServerPort.Value);
        }
    }

    private static bool Add(string text)
    {
        string[] parts = (text ?? string.Empty).Trim().Split(new[] { ':' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
            return false;
        if (!IPAddress.TryParse(parts[0], out IPAddress addr) || addr.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            return false;
        if (!ushort.TryParse(parts[1], out ushort port) || port == 0)
            return false;

        string key = parts[0] + ":" + port;
        for (int i = 0; i < _pool.Count; i++)
            if (_pool[i].Addr == key)
                return false;
        _pool.Add(new Entry(key, parts[0], port));
        return true;
    }

    internal static void Remember(string address)
    {
        Load();
        bool added;
        lock (_sync)
            added = Add(address);
        if (!added)
            return;

        string raw = NocturneConfig.ServerPickList.Value ?? string.Empty;
        NocturneConfig.ServerPickList.Value = raw.Length == 0 ? address : raw + "," + address;
    }

    private static float Ping(string ip)
    {
        if (!IPAddress.TryParse(ip, out IPAddress addr))
            return -1f;
        using NetPing ping = new NetPing();
        PingReply reply = ping.Send(addr, TimeoutMs);
        if (reply == null || reply.Status != IPStatus.Success)
            return -1f;
        return reply.RoundtripTime;
    }

    private static void Refresh()
    {
        Entry[] snapshot;
        lock (_sync)
        {
            if (_pool.Count == 0)
                return;
            snapshot = _pool.ToArray();
        }

        _job = Task.Run(() =>
        {
            Task[] jobs = new Task[snapshot.Length];
            for (int i = 0; i < snapshot.Length; i++)
            {
                Entry e = snapshot[i];
                jobs[i] = Task.Run(() =>
                {
                    float ms = Ping(e.Ip);
                    if (ms < 0f)
                    {
                        e.Miss++;
                        return;
                    }
                    e.Miss = 0;
                    e.Ms = e.Ms < 0f ? ms : e.Ms + (ms - e.Ms) * Smooth;
                });
            }
            return Task.WhenAll(jobs);
        });
    }

    private static string Current()
    {
        string ip = (NocturneConfig.CustomServerIp.Value ?? string.Empty).Trim();
        if (!NocturneConfig.CustomServerEnabled.Value || !Patches.CustomServer.Valid(ip))
            return string.Empty;
        return ip + ":" + NocturneConfig.CustomServerPort.Value;
    }

    private static void Choose()
    {
        string current = Current();
        Entry best = null;
        Entry here = null;
        lock (_sync)
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                Entry e = _pool[i];
                if (e.Addr == current)
                    here = e;
                if (e.Ms < 0f || e.Miss >= MissesToDrop)
                    continue;
                if (best == null || e.Ms < best.Ms)
                    best = e;
            }
        }

        if (best == null)
            return;

        if (current.Length == 0)
        {
            Apply(best);
            return;
        }
        if (here == null)
        {
            Apply(best);
            return;
        }
        if (here.Miss >= MissesToDrop || here.Ms < 0f)
        {
            Apply(best);
            return;
        }
        if (best.Ms < here.Ms * (1f - Gain))
            Apply(best);
    }

    private static void Apply(Entry e)
    {
        if (e.Addr == Current())
            return;
        NocturneConfig.CustomServerIp.Value = e.Ip;
        NocturneConfig.CustomServerPort.Value = e.Port;
        NocturneConfig.CustomServerEnabled.Value = true;
        NocturneToast.Push(NocturneText.T("Сервер", "Server"), e.Addr + " · " + Ui.RoundToInt(e.Ms) + " ms", 3f, NocturneNotifyKind.Info);
    }
}
