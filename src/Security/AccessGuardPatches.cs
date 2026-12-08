using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Nocturne.Patches;

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerJoined))]
internal static class NocturneAccessJoinPatch
{
    public static void Postfix(AmongUsClient __instance, [HarmonyArgument(0)] ClientData client)
    {
        NocturneAccess.Enforce(__instance, client);
        RejoinGuard.Joined(__instance, client);
    }
}


[HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.KickPlayer))]
internal static class NocturneKickSelfGuardPatch
{
    public static bool Prefix(InnerNetClient __instance, int clientId)
    {
        if (__instance == null || !__instance.AmHost)
            return true;
        return clientId != __instance.ClientId && clientId != __instance.HostId;
    }
}

public sealed class NocturneAccessGuard : MonoBehaviour
{
    private float _next;

    public void FixedUpdate()
    {
        if (Time.realtimeSinceStartup < _next)
            return;
        _next = Time.realtimeSinceStartup + 0.6f;

        if (AmongUsClient.Instance == null || LobbyBehaviour.Instance == null)
            return;
        var net = AmongUsClient.Instance;
        if (!net.AmHost || net.allClients == null)
            return;
        bool fg = NocturneConfig.KickFortegreen.Value;
        bool colorRes = NocturneConfig.ColorReservationsEnabled.Value;
        if (!fg && !colorRes && !ForeignMods.Acting && !NocturneConfig.AccessBanEnabled.Value && !NocturneConfig.AccessWhitelistOnly.Value
            && !NocturneConfig.AccessNickBanEnabled.Value && !NocturneConfig.MinLevelEnabled.Value && !NocturneConfig.MaxLevelEnabled.Value)
            return;

        try
        {
            var e = net.allClients.GetEnumerator();
            while (e.MoveNext())
            {
                ClientData c = e.Current;
                if (c == null)
                    continue;
                if (colorRes)
                    NocturneColorReservations.TryApplyOnJoin(c.Character);
                if (fg && c.Id != net.ClientId && c.Id != net.HostId && IsFortegreen(c))
                {
                    NocturneAccess.Kick(net, c.Id, false);
                    NocturneToast.Push("Fortegreen", NocturneAccess.SafeName(c), 2.5f, NocturneNotifyKind.Warning);
                    continue;
                }
                NocturneAccess.Enforce(net, c);
                ForeignMods.Recheck(c);
            }
        }
        finally { }
    }

    private static bool IsFortegreen(ClientData c)
    {
        return c.Character != null && c.Character.CurrentOutfit != null && c.Character.CurrentOutfit.ColorId == 18;
    }
}
