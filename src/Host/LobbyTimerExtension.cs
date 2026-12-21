using HarmonyLib;
using Hazel;
using InnerNet;
using UnityEngine;

namespace Nocturne;

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.HandleRpc))]
internal static class LobbyTimerExtension
{
    private static LobbyBehaviour _lobby;
    private static int _gameId;
    private static float _deadline = -1f;
    private static int _offerId = -1;
    private static int _offerSeconds;

    internal static bool TryRemaining(out int remaining)
    {
        remaining = 0;
        if (_lobby == null || _lobby != LobbyBehaviour.Instance || AmongUsClient.Instance == null ||
            _gameId != AmongUsClient.Instance.GameId || _deadline < 0f) return false;
        remaining = Mathf.Max(0, Mathf.CeilToInt(_deadline - Time.realtimeSinceStartup));
        return true;
    }

    private static void Prefix(LobbyBehaviour __instance, byte __0, MessageReader __1)
    {
        var net = AmongUsClient.Instance;
        if (net == null || net.NetworkMode != NetworkModes.OnlineGame ||
            __instance != LobbyBehaviour.Instance || __1 == null) return;
        if (__0 != (byte)RpcCalls.LobbyTimeExpiring && __0 != (byte)RpcCalls.ExtendLobbyTimer) return;

        if (_lobby != __instance || _gameId != net.GameId)
        {
            _lobby = __instance;
            _gameId = net.GameId;
            _deadline = -1f;
            _offerId = -1;
            _offerSeconds = 0;
        }

        int position = __1.Position;
        bool hasOffer = ReadTimer(__0, __1, out int hostId, out int extensionId);
        __1.Position = position;

        if (!hasOffer || !net.AmHost || hostId != net.ClientId || !NocturneConfig.ExtendLobbyTimer.Value) return;
        if (__instance.currentExtensionId == extensionId) return;
        __instance.currentExtensionId = extensionId;
        __instance.RpcExtendLobbyTimer();
    }

    private static bool ReadTimer(byte rpc, MessageReader reader, out int hostId, out int extensionId)
    {
        hostId = extensionId = -1;
        if (!TryReadPackedInt(reader, out int value) || reader.Position >= reader.Length) return false;

        bool flag = reader.ReadBoolean();
        if (rpc == (byte)RpcCalls.ExtendLobbyTimer)
        {
            if (flag && reader.Position == reader.Length && value == _offerId && _offerSeconds > 0)
            {
                _deadline += _offerSeconds;
                _offerSeconds = 0;
            }
            return false;
        }

        if (value < 0) return false;
        if (!flag)
        {
            if (reader.Position == reader.Length)
                _deadline = Time.realtimeSinceStartup + value;
            return false;
        }

        if (!TryReadPackedInt(reader, out hostId) || !TryReadPackedInt(reader, out extensionId) ||
            !TryReadPackedInt(reader, out int seconds) || extensionId < 0 || seconds <= 0 ||
            reader.Position != reader.Length) return false;

        _deadline = Time.realtimeSinceStartup + value;
        _offerId = extensionId;
        _offerSeconds = seconds;
        return true;
    }

    private static bool TryReadPackedInt(MessageReader reader, out int value)
    {
        value = 0;
        for (int shift = 0; shift <= 28 && reader.Position < reader.Length; shift += 7)
        {
            byte b = reader.ReadByte();
            if (shift == 28 && b > 0x0f) return false;
            value |= (b & 0x7f) << shift;
            if (b < 0x80) return true;
        }
        return false;
    }
}
