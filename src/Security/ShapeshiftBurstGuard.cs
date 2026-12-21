using System.Collections.Generic;
using HarmonyLib;
using Hazel;
using InnerNet;
using UnityEngine;

namespace Nocturne;

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
[HarmonyPriority(Priority.First)]
internal static class ShapeshiftBurstGuard
{
    private const int RepeatLimit = 4;
    private const float BurstWindow = 0.8f;
    private const float BlockDuration = 3f;

    private sealed class Burst
    {
        internal int Count;
        internal float LastAt;
        internal float BlockUntil;
        internal float NoticeAt = -10f;
    }

    private static readonly Dictionary<int, Burst> Bursts = new Dictionary<int, Burst>();

    private static bool Prefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        if (callId != (byte)RpcCalls.CheckShapeshift || __instance == null || reader == null)
            return true;

        AmongUsClient net = AmongUsClient.Instance;
        if (net == null || !net.AmHost || ShipStatus.Instance == null || __instance == PlayerControl.LocalPlayer
            || __instance.Data == null || __instance.Data.Disconnected)
            return true;

        int ownerId = __instance.OwnerId;
        if (ownerId < 0 || ownerId == net.ClientId || ownerId == net.HostId)
            return true;

        int pos = reader.Position;
        PlayerControl target;
        bool shouldAnimate;
        try
        {
            target = reader.ReadNetObject<PlayerControl>();
            shouldAnimate = reader.ReadBoolean();
        }
        finally
        {
            reader.Position = pos;
        }

        if (target != __instance || shouldAnimate)
        {
            Bursts.Remove(ownerId);
            return true;
        }

        float now = Time.realtimeSinceStartup;
        if (!Bursts.TryGetValue(ownerId, out Burst burst))
        {
            burst = new Burst();
            Bursts.Add(ownerId, burst);
        }

        if (burst.BlockUntil > now)
        {
            burst.LastAt = now;
            burst.BlockUntil = now + BlockDuration;
            return false;
        }

        if (now - burst.LastAt > BurstWindow)
            burst.Count = 0;

        burst.LastAt = now;
        burst.Count++;
        if (burst.Count < RepeatLimit)
            return true;

        burst.Count = 0;
        burst.BlockUntil = now + BlockDuration;
        if (now - burst.NoticeAt > 5f)
        {
            burst.NoticeAt = now;
            string action = NocturneConfig.ShapeshiftBurstAction != null
                ? NocturneConfig.ShapeshiftBurstAction.Value
                : "Warn";
            if (action != "Warn" && action != "Kick" && action != "Ban")
                action = "Warn";

            NocturneAccess.Act(net, ownerId, action, NocturneAccess.ClientName(net, ownerId),
                NocturneText.T("серия RPC превращения на себя", "self-shapeshift RPC burst"));
        }

        return false;
    }
}
