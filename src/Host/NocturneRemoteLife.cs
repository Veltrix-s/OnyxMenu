using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Nocturne;

internal static class NocturneRemoteLife
{
    private static bool _guard;
    internal static bool Guard => _guard && Utils.Host && Utils.InGame;

    internal static void Tick()
    {
        if (!Utils.Host || !Utils.InGame) _guard = false;
    }

    internal static string Revive(PlayerControl target) => Execute(target, false);
    internal static string NoClip(PlayerControl target) => Execute(target, true);

    private static string Execute(PlayerControl target, bool noclip)
    {
        AmongUsClient net = AmongUsClient.Instance;
        if (net == null || !net.AmHost || !Utils.InGame || MeetingHud.Instance != null || ExileController.Instance != null)
            return NocturneText.T("Только хост в матче, вне собрания.", "Host only during a match, outside meetings.");
        if (target == null || target == PlayerControl.LocalPlayer || target.Data == null || target.Data.Disconnected || target.OwnerId < 0)
            return NocturneText.T("Выберите другого подключённого игрока.", "Select another connected player.");
        if (target.Data.IsDead == noclip)
            return noclip ? NocturneText.T("Игрок уже мёртв.", "Player is already dead.") : NocturneText.T("Игрок уже жив.", "Player is already alive.");
        if (net.PlayerPrefab == null || PlayerControl.LocalPlayer == null)
            return NocturneText.T("Нет игрового объекта.", "Player prefab unavailable.");

        PlayerControl proxy = null;
        try
        {
            proxy = Object.Instantiate(net.PlayerPrefab);
            proxy.PlayerId = target.PlayerId;
            proxy.DespawnOnDestroy = false;
            RoleTypes role = noclip ? target.Data.RoleType : RoleTypes.Crewmate;
            RpcBatch batch = noclip ? RpcBatch.To(target.OwnerId) : RpcBatch.All();
            if (noclip) batch.Murder(PlayerControl.LocalPlayer, target, MurderResultFlags.Succeeded);
            batch.SpawnRemote(proxy, net.ClientId).RemoteRole(proxy, role).DespawnRemote(proxy.MyPhysics);
            if (!batch.Send()) return NocturneText.T("Пакет не отправлен.", "Packet was not sent.");
            _guard = true;
            if (!noclip)
            {
                target.Data.RoleType = RoleTypes.Crewmate;
                target.Data.IsDead = false;
            }
            return NocturneText.T("Отправлено. Возможны остаточные эффекты призрака.", "Sent. Ghost effects may remain.");
        }
        finally
        {
            if (proxy != null) Object.Destroy(proxy.gameObject);
        }
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetRole))]
internal static class RemoteLifeRoleGuard
{
    private static bool Prefix() => !NocturneRemoteLife.Guard;
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcShapeshift))]
internal static class RemoteLifeMorphGuard
{
    private static bool Prefix(PlayerControl __instance)
    {
        if (!NocturneRemoteLife.Guard) return true;
        if (__instance != null) __instance.RejectShapeshift();
        return false;
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.ReportDeadBody))]
internal static class RemoteLifeReportGuard
{
    private static bool Prefix(PlayerControl __instance, NetworkedPlayerInfo target) =>
        !NocturneRemoteLife.Guard || __instance == null || target == null || __instance.PlayerId != target.PlayerId;
}
