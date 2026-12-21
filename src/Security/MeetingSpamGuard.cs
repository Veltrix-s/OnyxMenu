using System;
using System.Collections.Generic;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Nocturne;

internal static class MeetingSpamGuard
{
    private const float Window = 4f;
    private const int Burst = 2;
    private const int DefaultGrace = 5;

    private static ShipStatus _ship;
    private static float _shipAt;
    private static readonly Dictionary<int, float> _last = new Dictionary<int, float>();
    private static readonly Dictionary<int, int> _count = new Dictionary<int, int>();

    internal static bool On => NocturneConfig.BlockMeetingSpam != null && NocturneConfig.BlockMeetingSpam.Value;

    internal static void OnShip()
    {
        _ship = ShipStatus.Instance;
        _shipAt = Time.realtimeSinceStartup;
        _last.Clear();
        _count.Clear();
    }

    internal static bool Block(PlayerControl sender, byte callId)
    {
        if (!On || sender == null)
            return false;
        if (callId != (byte)RpcCalls.ReportDeadBody && callId != (byte)RpcCalls.StartMeeting)
            return false;

        AmongUsClient net = AmongUsClient.Instance;
        if (net == null || !net.AmHost)
            return false;
        if (sender == PlayerControl.LocalPlayer || sender.OwnerId == net.ClientId || sender.OwnerId == net.HostId)
            return false;

        ShipStatus ship = ShipStatus.Instance;
        if (ship == null)
            return false;

        float now = Time.realtimeSinceStartup;
        if (ship != _ship)
        {
            _ship = ship;
            _shipAt = now;
            _last.Clear();
            _count.Clear();
        }

        bool start = callId == (byte)RpcCalls.StartMeeting;
        int grace = NocturneConfig.MeetingSpamGrace != null ? NocturneConfig.MeetingSpamGrace.Value : DefaultGrace;
        bool initial = now - _shipAt < grace;

        int cid = sender.OwnerId;
        if (!_last.TryGetValue(cid, out float last) || now - last > Window)
            _count[cid] = 0;
        _last[cid] = now;
        int n = (_count.TryGetValue(cid, out int c) ? c : 0) + 1;
        _count[cid] = n;
        bool burst = n >= Burst;

        if (!start && !initial && !burst)
            return false;

        string action = NocturneConfig.MeetingSpamAction != null ? NocturneConfig.MeetingSpamAction.Value : "Kick";
        if (!string.Equals(action, "Null", StringComparison.OrdinalIgnoreCase))
            NocturneAccess.Act(net, cid, action, NocturneAccess.ClientName(net, cid), NocturneText.T($"спам собраниями ({callId})", $"meeting spam ({callId})"));

        NocturneSecurityNotify.Once("meetingspam", 1f, "Заблокирован спам собраниями", "Blocked meeting spam");
        return true;
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
[HarmonyPriority(Priority.First)]
internal static class MeetingSpamPatch
{
    public static bool Prefix(PlayerControl __instance, byte callId)
    {
        return !MeetingSpamGuard.Block(__instance, callId);
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
internal static class MeetingSpamShipPatch
{
    public static void Postfix() => MeetingSpamGuard.OnShip();
}
