using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nocturne;

public sealed class NocturneGuiHost : MonoBehaviour
{
    private Action[] _draw;
    private int[] _errs;
    private float _bindNext;

    private const float WarmDelay = 3f;
    private const float WarmGap = 0.05f;
    private const float SlowFrame = 0.033f;
    private const float StopWaiting = 10f;

    private float _warmAt = -1f;
    private float _warmNext;
    private bool _warmed;

    private void Awake() => useGUILayout = false;

    private void Update()
    {
        if (_warmed) return;
        if (_warmAt < 0f)
        {
            _warmAt = Time.unscaledTime + WarmDelay;
            return;
        }

        float now = Time.unscaledTime;
        if (now < _warmAt || now < _warmNext)
            return;
        if (Time.unscaledDeltaTime > SlowFrame && now < _warmAt + StopWaiting)
            return;

        _warmNext = now + WarmGap;

        if (NocturneIcons.WarmStep()) return;
        if (NocturneStyle.WarmStep())
            return;
        if (NocturneMenuBg.WarmStep()) return;

        _warmed = true;
    }

    private void Bind()
    {
        if (_draw != null && Time.unscaledTime < _bindNext) return;

        var menu = GetComponent<NocturneMenu>();
        var tracers = GetComponent<NocturneTracers>();
        var over = GetComponent<NocturneOverheadChat>();
        var radar = GetComponent<NocturneRadar>();
        var radial = GetComponent<NocturneRadial>();
        var log = GetComponent<NocturneEventLog>();
        var replay = GetComponent<NocturneReplay>();
        var chat = GetComponent<NocturneChatWindow>();
        var btn = GetComponent<NocturneMenuButton>();

        bool complete = menu != null && tracers != null && over != null && radar != null
            && radial != null && log != null && replay != null && chat != null && btn != null;
        _bindNext = complete ? float.PositiveInfinity : Time.unscaledTime + 2f;

        var order = new List<Action>(16);
        order.Add(ActiveHud.Drag);
        order.Add(RangeRings.Draw);
        if (menu != null)
            order.Add(menu.DrawGui);
        if (tracers != null) order.Add(tracers.DrawGui);
        order.Add(ViperTimers.Draw);
        order.Add(ActiveHud.Draw);
        if (over != null)
            order.Add(over.DrawGui);
        if (radar != null) order.Add(radar.DrawGui);
        if (radial != null)
            order.Add(radial.DrawGui);
        if (log != null) order.Add(log.DrawGui);
        if (replay != null) order.Add(replay.DrawGui);
        if (chat != null)
            order.Add(chat.DrawGui);
        order.Add(NocturneToast.Draw);
        order.Add(NotifyBell.Draw);
        if (btn != null) order.Add(btn.DrawGui);
        order.Add(CompatAlert.Draw);

        Action[] next = order.ToArray();
        int[] errors = new int[next.Length];
        if (_draw != null)
        {
            for (int i = 0; i < next.Length; i++)
            {
                for (int j = 0; j < _draw.Length; j++)
                {
                    if (next[i] == _draw[j])
                    {
                        errors[i] = _errs[j];
                        break;
                    }
                }
            }
        }
        _draw = next;
        _errs = errors;
    }

    public void OnGUI()
    {
        if (NocturneGate.Tripped) return;
        Bind();
        if (_draw == null) return;

        Event ev = Event.current;
        if (ev != null)
        {
            EventType et = ev.type;
            if (et != EventType.Repaint && et != EventType.MouseDown && et != EventType.MouseUp
                && et != EventType.MouseDrag && et != EventType.ScrollWheel && et != EventType.KeyDown)
                return;
        }

        NocturneStyle.BeginPass();

        Matrix4x4 m = GUI.matrix;
        Color c = NocturneStyle.Tint;

        for (int i = 0; i < _draw.Length; i++)
        {
            try
            {
                _draw[i]();
            }
            catch (Exception e)
            {
                if (e.GetType().FullName == "UnityEngine.ExitGUIException")
                    throw;
                int count = _errs[i];
                if (count < int.MaxValue)
                    count = ++_errs[i];
                if ((count & (count - 1)) == 0)
                    NocturnePlugin.Logger.LogWarning($"[GUI] {_draw[i].Method.DeclaringType?.Name}.{_draw[i].Method.Name} failed ({count}): {e}");
            }
            finally
            {
                GUI.matrix = m;
                NocturneStyle.Lazy = false;
                NocturneStyle.ClipH = -1f;
                NocturneStyle.Flush();
                NocturneStyle.Restore(c);
                NocturneStyle.ResetMouse();
            }
        }
    }
}
