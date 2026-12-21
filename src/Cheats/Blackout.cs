using AmongUs.GameOptions;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace Nocturne;

public sealed class Blackout : MonoBehaviour
{
    private static int _room;
    private static bool _armed;

    internal static bool Armed => _armed;

    internal static string Toggle()
    {
        if (_armed)
        {
            _armed = false;
            return NocturneText.T("Blackout отменён.", "Blackout cancelled.");
        }

        AmongUsClient net = AmongUsClient.Instance;
        if (net == null || net.AmHost || LobbyBehaviour.Instance == null || PlayerControl.LocalPlayer == null)
            return NocturneText.T("Нужно лобби.", "Requires a lobby.");

        _room = net.GameId;
        _armed = true;
        return NocturneText.T("Blackout ожидает начала матча.", "Blackout armed for game start.");
    }

    public void Update()
    {
        if (!_armed) return;

        AmongUsClient net = AmongUsClient.Instance;
        if (net == null || net.AmHost || net.GameId != _room || !Utils.InRoom)
            _armed = false;
    }

    public void OnDestroy() => _armed = false;

    internal static void StartGame()
    {
        if (!_armed) return;
        _armed = false;

        AmongUsClient net = AmongUsClient.Instance;
        PlayerControl me = PlayerControl.LocalPlayer;
        if (net == null || net.AmHost || net.GameId != _room || net.HostId < 0 || me == null || me.Data == null || me.MyPhysics == null || me.NetTransform == null)
            return;

        if (!RpcBatch.To(net.HostId).DespawnRemote(me.MyPhysics).DespawnRemote(me.NetTransform).Send())
            return;

        me.StartCoroutine(me.CoSetRole(RoleTypes.Crewmate, false));
        me.Data.SetTasks(new Il2CppStructArray<byte>(0));
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.CoStartGame))]
internal static class BlackoutStartPatch
{
    private static void Prefix() => Blackout.StartGame();
}
