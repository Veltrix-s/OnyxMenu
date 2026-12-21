using System;
using System.Collections.Generic;
using HarmonyLib;
using Hazel;
using InnerNet;

namespace Nocturne;

internal static class ForeignMods
{
    private const byte VanillaTop = 90;

    private const string Chocoo = "ChocooMenu";
    private const string Sicko = "SickoMenu";
    private const string CrewCore = "SlopMenuCrew";

    private static readonly Dictionary<int, string> Seen = new Dictionary<int, string>();
    private static readonly Dictionary<long, int> Pending = new Dictionary<long, int>();
    private static readonly HashSet<int> Toasted = new HashSet<int>();
    private static readonly HashSet<int> Punished = new HashSet<int>();

    internal static bool Acting => On(NocturneConfig.GuardChocooAction.Value) || NocturneConfig.GuardCrewBan.Value;

    internal static string Name(int clientId) => Seen.TryGetValue(clientId, out string s) ? s : null;

    internal static void Reset()
    {
        Seen.Clear();
        Pending.Clear();
        Toasted.Clear();
        Punished.Clear();
    }

    internal static void Inspect(PlayerControl src, byte callId, MessageReader reader)
    {
        if (callId == 242 || src == null || src == PlayerControl.LocalPlayer)
            return;

        int cid = src.OwnerId;
        bool refine = Seen.TryGetValue(cid, out string marked);
        if (refine && marked != CrewCore)
            return;

        string known = KnownId(callId);
        if (known != null)
        {
            Mark(src, cid, known);
            return;
        }

        if (callId < VanillaTop)
            return;

        MessageReader copy = null;
        try
        {
            copy = MessageReader.Get(reader);

            if (callId == 201)
            {
                Mark(src, cid, CrewCore);
                return;
            }

            if (!ReadSignature(copy, callId, out string sig, out byte claimed, out string ver, out bool enabled))
                return;

            if (callId == 212)
            {
                if (enabled)
                    Mark(src, cid, string.IsNullOrWhiteSpace(sig) || sig.Length > 32 ? "BanMod" : sig);
                return;
            }

            if (callId == 121)
            {
                if (sig == "CHOCOO_PING")
                    Mark(src, cid, Chocoo);
                else if (!refine)
                    Unknown(src, cid, callId);
                return;
            }

            if (claimed == src.PlayerId && !string.IsNullOrEmpty(sig) && sig.Length <= 24 && ver != null && ver.Length <= 16)
            {
                if (sig.IndexOf("MMC", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Mark(src, cid, CrewCore + " " + ver);
                    return;
                }
                if (LooksVersion(ver))
                {
                    Mark(src, cid, sig + " " + ver);
                    return;
                }
            }
        }
        finally { copy?.Recycle(); }

        if (!refine)
            Unknown(src, cid, callId);
    }

    private static bool ReadSignature(MessageReader reader, byte callId, out string sig, out byte claimed, out string ver, out bool enabled)
    {
        sig = null;
        claimed = 0;
        ver = null;
        enabled = false;

        if (!ReadString(reader, out sig)) return false;
        if (callId == 121) return true;
        if (reader.BytesRemaining < 1) return false;
        if (callId == 212)
        {
            enabled = reader.ReadBoolean();
            return true;
        }

        claimed = reader.ReadByte();
        return ReadString(reader, out ver);
    }

    private static bool ReadString(MessageReader reader, out string value)
    {
        value = null;
        int pos = reader.Position;
        uint size = 0;
        for (int shift = 0; shift < 35; shift += 7)
        {
            if (reader.BytesRemaining < 1) return false;
            byte b = reader.ReadByte();
            if (shift == 28 && b > 15) return false;
            size |= (uint)(b & 0x7f) << shift;
            if ((b & 0x80) != 0) continue;
            if (size > reader.BytesRemaining) return false;

            reader.Position = pos;
            value = reader.ReadString();
            return true;
        }
        return false;
    }

    private static void Unknown(PlayerControl src, int cid, byte callId)
    {
        long key = ((long)cid << 8) | callId;
        Pending.TryGetValue(key, out int hits);
        hits++;
        Pending[key] = hits;

        if (hits < 2)
            return;

        Mark(src, cid, NocturneText.T("Неизвестный", "Unknown") + " (" + callId + ")");
    }

    private static string KnownId(byte callId)
    {
        switch (callId)
        {
            case 164:
                return Sicko;
            case 103:
                return "ASKIN";
            case 144:
            case 145:
                return "Gaff Menu";
            case 146:
                return "ViperMenu";
            case 150:
                return "BetterAmongUs";
            case 169:
                return NocturneText.T("Неизвестный", "Unknown");
            case 176:
                return "HostGuard";
            case 195:
            case 204:
                return "Polar Client";
            case 219:
            case 240:
                return "BanMod";
            case 250:
                return "KillNetwork";
            default:
                return null;
        }
    }

    private static void Mark(PlayerControl src, int cid, string mod)
    {
        Seen[cid] = mod;
        Punish(src, cid, mod);

        if (!NocturneConfig.ModHandshake.Value || !Toasted.Add(cid))
            return;

        string who = src.Data != null ? NocturneNameColor.Strip(src.Data.PlayerName) : "?";
        NocturneToast.Push(NocturneText.T("Чужой мод", "Foreign mod"), who + " · " + mod, 4f, NocturneNotifyKind.Warning);
    }

    internal static void Recheck(ClientData c)
    {
        if (c != null && c.Character != null && !NocturneAccess.OnCooldown(c.Id) && Seen.TryGetValue(c.Id, out string mod))
            Punish(c.Character, c.Id, mod);
    }

    private static bool On(string action) => !string.IsNullOrEmpty(action) && !string.Equals(action, "Null", StringComparison.OrdinalIgnoreCase);

    private static void Punish(PlayerControl src, int cid, string mod)
    {
        string action = mod == Chocoo ? NocturneConfig.GuardChocooAction.Value
            : mod.StartsWith(CrewCore, StringComparison.Ordinal) && NocturneConfig.GuardCrewBan.Value ? "Ban"
            : null;
        if (!On(action) || src == null || Punished.Contains(cid))
            return;

        var net = AmongUsClient.Instance;
        bool warn = string.Equals(action, "Warn", StringComparison.OrdinalIgnoreCase);
        if (net == null || (!warn && !net.AmHost) || NocturneAccess.IsWhite(NocturneAccess.FindClient(net, cid)))
            return;

        Punished.Add(cid);
        string who = src.Data != null ? NocturneNameColor.Strip(src.Data.PlayerName) : "#" + cid;
        string reason = mod == Chocoo ? NocturneText.T("меню ChocooMenu", "ChocooMenu")
            : NocturneText.T("юзер SlopMenuCrew", "SlopMenuCrew user");
        NocturneAccess.Act(net, cid, action, who, reason);
    }

    private static bool LooksVersion(string s)
    {
        if (s.Length < 3 || s.Length > 16)
            return false;

        bool digit = false;
        bool dot = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c >= '0' && c <= '9')
                digit = true;
            else if (c == '.')
                dot = true;
            else if (!char.IsLetter(c) && c != '-' && c != '_')
                return false;
        }
        return digit && dot;
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
[HarmonyPriority(Priority.Low)]
internal static class ForeignModsRpcPatch
{
    public static void Prefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        if (reader != null)
            ForeignMods.Inspect(__instance, callId, reader);
    }
}
