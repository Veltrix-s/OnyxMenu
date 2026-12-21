using Hazel;
using InnerNet;
using UnityEngine;

namespace Nocturne;

public sealed class DragPlayer : MonoBehaviour
{
    private const float Interval = 0.2f;
    private const byte SnapCall = 21;

    private static PlayerControl _target;
    private static int _ownerId;
    private static InnerNetClient.GameStates _phase;
    private static float _nextSend;

    internal static bool IsTarget(byte id) => _target != null && _target.PlayerId == id;

    internal static string Toggle(PlayerControl target)
    {
        if (_target != null && target == _target)
        {
            Stop();
            return NocturneText.T("Игрок отпущен.", "Player released.");
        }

        AmongUsClient net = AmongUsClient.Instance;
        PlayerControl me = PlayerControl.LocalPlayer;
        if (!NocturneConfig.ModProtocol.Value || net == null || !net.AmHost)
            return NocturneText.T("Нужен хост и «Мод протокол +25».", "Requires host and Mod Protocol +25.");
        if (!Utils.InRoom || MeetingHud.Instance != null || me == null || me.Data == null || me.Data.IsDead || target == null || target == me || target.Data == null || target.Data.Disconnected || target.Data.IsDead || target.NetTransform == null)
            return NocturneText.T("Игрок сейчас недоступен.", "Player is unavailable.");

        _target = target;
        _ownerId = target.OwnerId;
        _phase = net.GameState;
        _nextSend = 0f;
        return NocturneText.T("Перетаскивание включено. Нажми ещё раз, чтобы отпустить.", "Dragging enabled. Press again to release.");
    }

    private static void Stop()
    {
        _target = null;
        _nextSend = 0f;
    }

    public void OnDestroy() => Stop();

    public void FixedUpdate()
    {
        if (_target == null) return;

        AmongUsClient net = AmongUsClient.Instance;
        PlayerControl me = PlayerControl.LocalPlayer;
        if (!NocturneConfig.ModProtocol.Value || net == null || !net.AmHost || !Utils.InRoom || net.GameState != _phase || MeetingHud.Instance != null || me == null || me.Data == null || me.Data.Disconnected || me.Data.IsDead || _target.Data == null || _target.Data.Disconnected || _target.Data.IsDead || _target.OwnerId != _ownerId || Utils.ById(_target.PlayerId) != _target)
        {
            Stop();
            return;
        }

        if (me.inVent || me.onLadder || me.inMovingPlat || _target.inVent || _target.onLadder || _target.inMovingPlat)
            return;
        if (Time.unscaledTime < _nextSend) return;
        _nextSend = Time.unscaledTime + Interval;

        CustomNetworkTransform transform = _target.NetTransform;
        if (transform == null)
        {
            Stop();
            return;
        }

        Vector2 position = me.GetTruePosition();
        ushort sequence = (ushort)(transform.lastSequenceId + 5);
        transform.SnapTo(position, sequence);
        MessageWriter writer = net.StartRpcImmediately(transform.NetId, SnapCall, SendOption.Reliable, -1);
        NetHelpers.WriteVector2(position, writer);
        writer.Write(sequence);
        net.FinishRpcImmediately(writer);
    }
}
