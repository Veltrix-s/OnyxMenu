using System.Collections;
using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using UnityEngine;

namespace Nocturne;

internal static class NocturneEnderman
{
    private static string _backup;
    private static Vector2 _backPos;
    private static PlayerControl _owner;
    private static int _run;

    internal static bool Running
    {
        get; private set;
    }

    private static bool Imp(PlayerControl pc)
    {
        return pc.Data != null && pc.Data.Role != null && pc.Data.Role.IsImpostor && pc.Data.Role.Role != RoleTypes.Viper;
    }

    private static bool Ready(out PlayerControl me)
    {
        me = PlayerControl.LocalPlayer;
        return me != null && me.Data != null && !me.Data.IsDead
            && ShipStatus.Instance != null && MeetingHud.Instance == null
            && me.NetTransform != null && Imp(me);
    }

    private static bool Target(PlayerControl t, PlayerControl me)
        => t != null && t.Data != null && !t.Data.Disconnected && !t.Data.IsDead
           && t != me && !t.inVent && !Imp(t);

    private static void Murder(PlayerControl me, PlayerControl t)
    {
        if (AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost)
            me.RpcMurderPlayer(t, true);
        else
            me.CmdCheckMurder(t);
    }

    internal static string Kill(PlayerControl target)
    {
        if (Running)
            return NocturneText.T("Занято.", "Busy.");
        if (!Ready(out PlayerControl me))
            return NocturneText.T("Только импостером, в матче.", "Impostor only, in match.");
        if (!Target(target, me))
            return NocturneText.NoTarget;
        if (!NocturneConfig.BuffNoKillCd.Value && me.killTimer > 0f)
            return NocturneText.T("КД килла активен.", "Kill cooldown active.");

        try
        {
            AmongUsClient.Instance.StartCoroutine(Co(target).WrapToIl2Cpp());
        }
finally{}        return NocturneText.T("Эндермен: ", "Enderman: ") + NocturneNameColor.Strip(target.Data.PlayerName);
    }

    private static IEnumerator Co(PlayerControl target)
    {
        PlayerControl me = PlayerControl.LocalPlayer;
        _backup = NocturneOutfits.Capture(me);
        _backPos = me.GetTruePosition();
        _owner = me;
        int run = ++_run;
        Running = true;
        try
        {
            NocturneOutfits.Randomize(me);
            yield return new WaitForSeconds(0.05f);
            if (Interrupted(run) || !Target(target, me))
                yield break;

            me.NetTransform.RpcSnapTo(target.GetTruePosition());
            yield return new WaitForSeconds(0.05f);
            if (Interrupted(run) || !Target(target, me))
                yield break;

            Murder(me, target);

            float t = 0f;
            while (t < 0.35f)
            {
                if (Interrupted(run))
                    yield break;
                t += Time.deltaTime;
                yield return null;
            }
        }
        finally
        {
            if (run == _run)
                Restore();
        }
    }

    private static bool Interrupted(int run)
        => run != _run || !Running || MeetingHud.Instance != null || PlayerControl.LocalPlayer == null
           || PlayerControl.LocalPlayer != _owner || PlayerControl.LocalPlayer.Data == null;

    internal static void Restore()
    {
        if (!Running)
            return;
        _run++;
        Running = false;

        PlayerControl me = _owner;
        _owner = null;
        if (me == null)
            return;

        try
        {
            if (me.NetTransform != null)
            {
                me.NetTransform.SnapTo(_backPos);
                me.NetTransform.RpcSnapTo(_backPos);
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(_backup))
                NocturneOutfits.Apply(me, _backup);
        }
    }
}
