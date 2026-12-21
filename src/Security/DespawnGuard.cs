using System;
using System.Collections.Generic;
using AmongUs.InnerNet.GameDataMessages;
using HarmonyLib;
using Hazel;
using InnerNet;
using UnityEngine;

namespace Nocturne;

internal static class DespawnGuard
{
    private const float NotifyGap = 1f;
    private const float RepeatWindow = 10f;
    private const int PunishSlots = 32;

    private static readonly Dictionary<int, float> Punished = new Dictionary<int, float>(PunishSlots);

    private static int punishRoom;

    internal static bool On => NocturneConfig.BlockDespawn.Value;

    internal static bool PassBatch(MessageReader reader)
    {
        if (reader == null || !On)
            return true;

        InnerNetClient net = AmongUsClient.Instance;
        if (net == null)
            return true;

        if (!HostilePacket(net, reader, false, false, -1, out uint netId))
            return true;

        InnerNetObject target = net.FindObjectByNetId<InnerNetObject>(netId);
        ClientData owner = target != null ? net.FindClientById(target.OwnerId) : null;
        string who = owner != null ? NocturneAccess.SafeName(owner) : null;
        NocturnePlugin.Logger?.LogInfo("[Despawn] blocked net=" + netId + " owner=" + (owner != null ? owner.Id : -1));
        NocturneSecurityNotify.Once("despawnlocal", NotifyGap, who != null ? "Отбит деспавн объекта игрока " + who : "Отбит чужой деспавн", who != null ? "Dropped a despawn of " + who + "'s object" : "Dropped a foreign despawn");
        Punish(net, owner);
        return false;
    }

    internal static bool PassServer(InnerNetServer.Player client, MessageReader reader)
    {
        if (reader == null || !On)
            return true;

        byte tag = reader.Tag;
        if (tag != Tags.GameData && tag != Tags.GameDataTo)
            return true;

        InnerNetClient net = AmongUsClient.Instance;
        if (net == null)
            return true;

        int senderId = client != null ? client.Id : -1;
        if (!HostilePacket(net, reader, true, tag == Tags.GameDataTo, senderId, out uint netId))
            return true;

        NocturnePlugin.Logger?.LogInfo("[Despawn] blocked tag=" + tag + " net=" + netId + " from #" + senderId);
        string who = SenderName(client);
        NocturneSecurityNotify.Once("despawnhost", NotifyGap, "Отбит деспавн от " + who, "Dropped a despawn from " + who);
        Punish(net, NocturneAccess.FindClient(net, senderId));
        return false;
    }

    private static bool HostilePacket(InnerNetClient net, MessageReader reader, bool serverHeader, bool targeted, int senderId, out uint hostileId)
    {
        hostileId = 0;
        int pos = reader.Position;

        if (serverHeader)
        {
            if (reader.Length - reader.Position < 4)
            {
                reader.Position = pos;
                return false;
            }

            reader.Position += 4;

            if (targeted && !ReadPacked(reader, out _))
            {
                reader.Position = pos;
                return false;
            }
        }

        bool hostile = false;
        while (reader.Length - reader.Position >= 3)
        {
            int len = reader.ReadByte() | (reader.ReadByte() << 8);
            byte tag = reader.ReadByte();

            if (len > reader.Length - reader.Position)
                break;

            if (tag == (byte)GameDataTypes.DespawnFlag)
            {
                int at = reader.Position;
                bool ok = ReadPacked(reader, out uint netId);
                reader.Position = at;
                if (ok && Hostile(net, netId, senderId))
                {
                    hostileId = netId;
                    hostile = true;
                    break;
                }
            }

            reader.Position += len;
        }

        reader.Position = pos;
        return hostile;
    }

    private static bool Hostile(InnerNetClient net, uint netId, int senderId)
    {
        InnerNetObject target = net.FindObjectByNetId<InnerNetObject>(netId);
        if (target == null)
            return false;
        if (target.TryCast<NetworkedPlayerInfo>() != null)
            return false;
        if (target.TryCast<LobbyBehaviour>() != null)
            return false;
        if (target.OwnerId < 0)
            return false;
        if (LobbyBehaviour.Instance == null)
            return true;
        if (senderId >= 0)
            return target.OwnerId != senderId;
        return target.OwnerId == net.ClientId;
    }

    private static string SenderName(InnerNetServer.Player client)
    {
        if (client == null)
            return "?";
        if (!string.IsNullOrWhiteSpace(client.PlayerName))
            return client.PlayerName.Trim();
        return "#" + client.Id;
    }

    private static void Punish(InnerNetClient net, ClientData owner)
    {
        string action = NocturneConfig.BlockDespawnAction.Value;
        if (owner == null || owner.Id == net.ClientId)
            return;
        if (string.Equals(action, "Null", StringComparison.OrdinalIgnoreCase))
            return;
        if (NocturneAccess.IsWhite(owner) || NocturneAccess.OnCooldown(owner.Id))
            return;

        if (net.GameId != punishRoom)
        {
            punishRoom = net.GameId;
            Punished.Clear();
        }

        float now = Time.unscaledTime;
        if (Punished.TryGetValue(owner.Id, out float at) && now - at < RepeatWindow)
            return;

        if (Punished.Count >= PunishSlots)
            Punished.Clear();

        Punished[owner.Id] = now;

        string who = NocturneAccess.SafeName(owner);
        NocturneAccess.Act(net, owner.Id, action, who, NocturneText.T("деспавн чужого объекта", "despawning a foreign object"));
        NocturneEventLog.Add(NocturneText.T("Деспавн: ", "Despawn: ") + who + " · " + action.ToLowerInvariant(), NocturneNotifyKind.Warning, NocturneEventCat.Other);
        NocturnePlugin.Logger?.LogInfo("[Despawn] " + who + " · " + action);
    }

    private static bool ReadPacked(MessageReader reader, out uint value)
    {
        value = 0;
        for (int shift = 0; shift < 35; shift += 7)
        {
            if (reader.Length - reader.Position < 1)
                return false;

            byte b = reader.ReadByte();
            value |= (uint)(b & 0x7F) << shift;

            if ((b & 0x80) == 0)
                return true;
        }

        return false;
    }
}

[HarmonyPatch(typeof(InnerNetClient), "HandleGameData")]
internal static class DespawnGuardBatchPatch
{
    public static bool Prefix([HarmonyArgument(0)] MessageReader reader)
    {
        return DespawnGuard.PassBatch(reader);
    }
}

[HarmonyPatch(typeof(InnerNetServer), "HandleMessage")]
internal static class DespawnGuardServerPatch
{
    public static bool Prefix([HarmonyArgument(0)] InnerNetServer.Player client, [HarmonyArgument(1)] MessageReader reader)
    {
        return DespawnGuard.PassServer(client, reader);
    }
}
