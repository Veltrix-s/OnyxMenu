using System.Collections.Generic;
using HarmonyLib;
using Hazel;
using InnerNet;
using UnityEngine;

namespace Nocturne;

internal static class CloneDrive
{
    private static PlayerControl _clone;
    private static PlayerControl _player;
    private static Vector2 _savedPos;
    private static bool _savedMoveable;
    private static bool _savedTransformEnabled;
    private static readonly List<Vector2> Samples = new List<Vector2>();
    private static Vector2 _lastPos;
    private static float _nextSend;
    private static bool _moving;

    internal static bool Active => _player != null;

    internal static string Toggle(PlayerControl clone)
    {
        if (Active)
        {
            Release();
            return NocturneText.T("Управление возвращено.", "Control restored.");
        }
        var net = AmongUsClient.Instance;
        var me = PlayerControl.LocalPlayer;
        if (net == null || !net.AmHost || (net.GameState != InnerNetClient.GameStates.Joined && net.GameState != InnerNetClient.GameStates.Started) || me == null || me.NetTransform == null)
            return NocturneText.T("Нужен хост в лобби или матче.", "Host in lobby or match required.");
        if (clone == null || clone.MyPhysics == null || clone.NetTransform == null)
            return NocturneText.T("Сначала создай сетевого клона.", "Spawn a networked clone first.");

        _player = me;
        _clone = clone;
        _savedPos = me.transform.position;
        _savedMoveable = me.moveable;
        _savedTransformEnabled = me.NetTransform.enabled;
        me.moveable = false;
        if (me.MyPhysics != null) me.MyPhysics.SetNormalizedVelocity(Vector2.zero);
        var nt = me.NetTransform;
        nt.SetPaused(true);
        nt.sendQueue.Clear();
        nt.ClearDirtyBits();
        nt.enabled = false;
        Vector2 away = new Vector2(0f, NetHelpers.YRange != null ? NetHelpers.YRange.min : -40f);
        Place(me, away);
        Snap(me, away);

        clone.SetKinematic(false);
        if (clone.Collider != null) clone.Collider.enabled = true;
        clone.MyPhysics.enabled = true;
        clone.MyPhysics.SetBodyType(PlayerBodyTypes.Normal);
        clone.MyPhysics.EnableInterpolation();
        clone.NetTransform.enabled = false;
        clone.NetTransform.ClearPositionQueues();
        clone.moveable = false;
        Samples.Clear();
        _lastPos = clone.transform.position;
        _nextSend = 0f;
        _moving = false;
        Follow(clone);
        return NocturneText.T("Управление клоном: WASD или стрелки.", "Drive clone with WASD or arrows.");
    }

    internal static void Release()
    {
        PlayerControl clone = _clone;
        PlayerControl me = _player;
        _clone = null;
        _player = null;
        if (clone != null)
        {
            if (clone.MyPhysics != null) clone.MyPhysics.SetNormalizedVelocity(Vector2.zero);
            Samples.Add(clone.transform.position);
            Send(clone, Samples, SendOption.Reliable);
            if (clone.MyPhysics != null) clone.MyPhysics.enabled = false;
            if (clone.Collider != null) clone.Collider.enabled = false;
            if (clone.NetTransform != null) clone.NetTransform.enabled = false;
            clone.SetKinematic(true);
            NocturneTwins.UpdatePosition(clone);
        }
        Samples.Clear();
        if (me == null) return;
        Place(me, _savedPos);
        if (me.NetTransform != null)
        {
            me.NetTransform.ClearPositionQueues();
            me.NetTransform.sendQueue.Clear();
            me.NetTransform.ClearDirtyBits();
            Snap(me, _savedPos);
            me.NetTransform.SetPaused(false);
            me.NetTransform.enabled = _savedTransformEnabled;
        }
        me.moveable = _savedMoveable;
        Follow(me);
    }

    private static void Place(PlayerControl pc, Vector2 pos)
    {
        pc.transform.position = new Vector3(pos.x, pos.y, pc.transform.position.z);
        if (pc.NetTransform == null) return;
        if (pc.NetTransform.body != null)
        {
            pc.NetTransform.body.velocity = Vector2.zero;
            pc.NetTransform.body.position = pos;
        }
        pc.NetTransform.lastPosition = pos;
        pc.NetTransform.lastPosSent = pos;
    }

    private static void Snap(PlayerControl pc, Vector2 pos)
    {
        Samples.Clear();
        for (int i = 0; i < 12; i++) Samples.Add(pos);
        Send(pc, Samples, SendOption.Reliable);
        Samples.Clear();
    }

    private static void Send(PlayerControl pc, List<Vector2> samples, SendOption option)
    {
        var net = AmongUsClient.Instance;
        if (net == null || pc == null || pc.NetTransform == null || samples.Count == 0) return;
        var nt = pc.NetTransform;
        ushort first = (ushort)(nt.lastSequenceId + 1);
        nt.lastSequenceId = (ushort)(first + samples.Count - 1);
        MessageWriter w = MessageWriter.Get(option);
        w.StartMessage(5);
        w.Write(net.GameId);
        w.StartMessage(1);
        w.WritePacked(nt.NetId);
        w.Write(first);
        w.WritePacked(samples.Count);
        for (int i = 0; i < samples.Count; i++) NetHelpers.WriteVector2(samples[i], w);
        w.EndMessage();
        w.EndMessage();
        net.SendOrDisconnect(w);
        w.Recycle();
    }

    private static void Follow(MonoBehaviour target)
    {
        if (target == null || Camera.main == null) return;
        FollowerCamera cam = Camera.main.GetComponent<FollowerCamera>();
        if (cam == null) return;
        cam.SetTarget(target);
        cam.SnapToTarget();
    }

    [HarmonyPatch(typeof(PlayerPhysics), "FixedUpdate")]
    private static class PhysicsPatch
    {
        private static void Prefix(PlayerPhysics __instance)
        {
            if (_player == null) return;
            var net = AmongUsClient.Instance;
            if (_clone == null || net == null || !net.AmHost || (net.GameState != InnerNetClient.GameStates.Joined && net.GameState != InnerNetClient.GameStates.Started) || PlayerControl.LocalPlayer != _player)
            {
                Release();
                return;
            }
            if (__instance != _clone.MyPhysics) return;
            Vector2 pos = _clone.transform.position;
            if ((pos - _lastPos).sqrMagnitude > 0.0001f)
            {
                Samples.Add(pos);
                _lastPos = pos;
            }
            Vector2 dir = Vector2.zero;
            if (!NocturneMenu.Opened && !(DestroyableSingleton<HudManager>.InstanceExists && DestroyableSingleton<HudManager>.Instance.Chat != null && DestroyableSingleton<HudManager>.Instance.Chat.IsOpenOrOpening))
            {
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dir.x++;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) dir.x--;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dir.y++;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dir.y--;
                if (dir.sqrMagnitude > 1f) dir = dir.normalized;
            }
            __instance.SetNormalizedVelocity(dir);
            bool moving = dir.sqrMagnitude > 0.001f;
            if (Samples.Count >= 3 || (Samples.Count > 0 && (Time.unscaledTime >= _nextSend || (!moving && _moving))))
            {
                Send(_clone, Samples, !moving && _moving ? SendOption.Reliable : SendOption.None);
                Samples.Clear();
                _nextSend = Time.unscaledTime + 0.06f;
            }
            _moving = moving;
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    private static class StartPatch
    {
        private static void Prefix() => Release();
    }

    [HarmonyPatch(typeof(GameData), "OnDisconnected")]
    private static class DisconnectPatch
    {
        private static void Prefix() => Release();
    }
}
