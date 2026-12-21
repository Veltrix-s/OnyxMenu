using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using UnityEngine;

namespace Nocturne;

internal static class CooldownLock
{
    private static float _next;

    internal static void Tick()
    {
        if (!NocturneConfig.RoleCdLock.Value || !Ready())
        {
            _next = 0f;
            return;
        }

        float now = Time.unscaledTime;
        if (now < _next) return;

        _next = now + Ui.Clamp(NocturneConfig.RoleCdLockStep.Value, 0.5f, 10f);

        PlayerControl shield = Shield();
        if (shield == null) return;

        foreach (PlayerControl p in PlayerControl.AllPlayerControls)
            Lock(p, shield);
    }

    private static void Lock(PlayerControl p, PlayerControl shield)
    {
        if (p == null || p.Data == null || p.Data.Role == null) return;
        if (p == PlayerControl.LocalPlayer) return;
        if (p.Data.Disconnected || p.Data.IsDead) return;

        RoleTypes role = p.Data.RoleType;
        if (role == RoleTypes.Crewmate || role == RoleTypes.Impostor || (int)role == 255) return;
        if (NocturneForceRoles.GhostRole(role)) return;

        AmongUsClient net = AmongUsClient.Instance;
        if (net == null) return;

        int color = 0;
        if (p.Data.DefaultOutfit != null)
            color = p.Data.DefaultOutfit.ColorId;

        MessageWriter w = net.StartRpcImmediately(p.NetId, (byte)RpcCalls.ProtectPlayer, SendOption.Reliable, p.OwnerId);
        w.WriteNetObject(shield);
        w.Write(color);
        net.FinishRpcImmediately(w);
    }

    private static PlayerControl Shield()
    {
        PlayerControl imp = null;
        foreach (PlayerControl p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null) continue;
            if (p.Data.IsDead) return p;
            if (imp == null && NocturneForceRoles.ImpTeam(p.Data.RoleType)) imp = p;
        }
        return imp != null ? imp : PlayerControl.LocalPlayer;
    }

    private static bool Ready()
    {
        if (!Utils.Host || !Utils.InGame) return false;
        if (PlayerControl.LocalPlayer == null) return false;

        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.GameHasStarted) return false;
        if (IntroCutscene.Instance != null || MeetingHud.Instance != null || ExileController.Instance != null) return false;

        return true;
    }
}