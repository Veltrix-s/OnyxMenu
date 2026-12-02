using System;
using HarmonyLib;
using Hazel;
using InnerNet;

namespace Nocturne;

internal static class JoinGate
{
    private const byte AddPlayerTag = 1;

    private static RandomNameGenerator _generator;

    internal static bool Allow(InnerNetClient net, MessageReader reader)
    {
        if (net == null || reader == null || !net.AmHost)
            return true;
        if (reader.Tag != AddPlayerTag || !NocturneConfig.AccessFcGuardEnabled.Value)
            return true;

        int clientId = -1;
        string name = string.Empty;
        string code = string.Empty;
        string puid = string.Empty;

        MessageReader copy = null;
        MessageReader platform = null;
        try
        {
            copy = MessageReader.Get(reader);
            if (copy.ReadInt32() != net.GameId)
                return true;

            clientId = copy.ReadInt32();
            copy.ReadInt32();
            if (clientId < 0 || clientId == net.ClientId || clientId == net.HostId)
                return true;

            name = copy.ReadString();
            platform = copy.ReadMessage();
            platform.ReadString();
            int tag = platform.Tag;
            if (tag == 4 || tag == 9 || tag == 10)
                platform.ReadUInt64();

            copy.ReadPackedUInt32();
            puid = copy.ReadString();
            code = copy.ReadString();
        }
        finally
        {
            platform?.Recycle();
            copy?.Recycle();
        }

        string v = (code ?? string.Empty).Trim();
        if (NocturneAccess.IsWhite(code, puid))
            return true;
        if (LooksValid(v) && Known(v.Substring(0, v.IndexOf('#'))))
            return true;

        Reject(net, clientId, name, code, puid);
        return false;
    }

    private static bool LooksValid(string v)
    {
        int sep = v.IndexOf('#');
        if (sep < 7 || sep > 10 || sep != v.Length - 5)
            return false;

        for (int i = 0; i < sep; i++)
        {
            char ch = v[i];
            if ((ch < 'a' || ch > 'z') && (ch < 'A' || ch > 'Z'))
                return false;
        }

        for (int i = sep + 1; i < v.Length; i++)
        {
            if (v[i] < '0' || v[i] > '9')
                return false;
        }

        return true;
    }

    private static bool Known(string prefix)
    {
        if (_generator == null)
        {
            if (!DestroyableSingleton<AccountManager>.InstanceExists)
                return true;
            AccountManager manager = DestroyableSingleton<AccountManager>.Instance;
            _generator = manager != null ? manager.GetComponent<RandomNameGenerator>() : null;
        }
        return _generator == null || _generator.ValidateName(prefix.ToLowerInvariant());
    }

    private static void Reject(InnerNetClient net, int clientId, string name, string code, string puid)
    {
        bool ban = string.Equals(NocturneConfig.AccessFcGuardAction.Value, "Ban", StringComparison.OrdinalIgnoreCase);
        string who = string.IsNullOrWhiteSpace(name) ? "#" + clientId : name.Trim();
        if (ban)
            NocturneAccess.AddBan(who, code, puid);

        NocturneAccess.Kick(net, clientId, ban);
        NocturneSecurityNotify.Fire(
            $"Битый FriendCode до входа: {who} ({Show(code)})",
            $"Broken FriendCode before join: {who} ({Show(code)})");
    }

    private static string Show(string code)
    {
        string v = (code ?? string.Empty).Trim();
        if (v.Length == 0)
            return "empty";
        return v.Length <= 26 ? v : v.Substring(0, 26) + "…";
    }
}

[HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.HandleMessage))]
internal static class JoinGatePatch
{
    [HarmonyPriority(Priority.First)]
    public static bool Prefix(InnerNetClient __instance, [HarmonyArgument(0)] MessageReader reader)
    {
        return JoinGate.Allow(__instance, reader);
    }
}