using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using BepInEx.Configuration;
using Il2CppInterop.Runtime.Attributes;
using InnerNet;
using UnityEngine;

namespace Nocturne;

public sealed partial class NocturneMenu
{
    private bool SmallButton(Rect r, string label, Color col, bool primary = false)
    {
        if (Cull(r.m_YMin, r.m_Height))
            return false;
        if (NocturneStyle.Lite)
        {
            Color bg = GUI.backgroundColor;
            GUI.backgroundColor = Ui.Mix(Ui.White, col, 0.6f);
            bool cl = GUI.Button(r, label);
            GUI.backgroundColor = bg;
            return cl;
        }
        int id = RectId(r);
        Pressed(r, id);

        if (NocturneStyle.Painting)
        {
            bool hover = Ui.In(r, M);
            float k = PressK(id);
            bool scaled = k < 1f;
            Matrix4x4 m = default;
            if (scaled)
            {
                m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(Ui.V(k, k), Ui.Mid(r));
            }
            int rad = Ui.Min(12, Ui.RoundToInt(r.m_Height * 0.5f));
            if (primary)
            {
                Skin.Grad(r, rad, hover ? 1f : 0.9f);
                Tc(_smallBtn, Rgb(26, 11, 20));
            }
            else
            {
                Skin.Plate(r, Ui.Min(9, rad), col, hover);
                Tc(_smallBtn, Ui.Mix(col, Ui.White, 0.9f));
            }
            Lab(r, label, _smallBtn);
            if (scaled)
                GUI.matrix = m;
        }

        return Btn(r);
    }

    private int Stepper(Rect r, string key, int value, int min, int max, int step, string suffix)
    {
        value = Ui.Clamp(value, min, max);
        var lb = Ui.R(r.m_XMin, r.m_YMin + (r.m_Height - 20f) / 2f, 20f, 20f);
        var rb = Ui.R(Ui.Right(r) - 20f, r.m_YMin + (r.m_Height - 20f) / 2f, 20f, 20f);
        if (ArrowButton(lb, "◂"))
            value = Ui.Clamp(value - step, min, max);
        if (ArrowButton(rb, "▸"))
            value = Ui.Clamp(value + step, min, max);
        Lab(Ui.R(Ui.Right(lb), r.m_YMin, rb.m_XMin - Ui.Right(lb), r.m_Height), Suf(key, value, suffix), _valueC);
        return Ui.Clamp(value, min, max);
    }

    [HideFromIl2Cpp]
    private string[] PinnedSubs()
    {
        if (!string.IsNullOrEmpty(_search) || _tab == FavTab)
            return null;

        bool ru = NocturneText.IsRussian;
        switch (_tab)
        {
            case 0:
                return ru ? HomeSubsRu : HomeSubsEn;
            case 1:
                return ru ? QolSubsRu : QolSubsEn;
            case 2:
                return ru ? LobbySubsRu : LobbySubsEn;
            case 3:
                return ru ? VisualSubsRu : VisualSubsEn;
            case 4:
                return ru ? PlayersSubsRu : PlayersSubsEn;
            case 5:
                return ru ? CheatSubsRu : CheatSubsEn;
            case 6:
                return ru ? GuardSubsRu : GuardSubsEn;
            case 8:
                if (!NocturneLobbySettings.Ready())
                    return null;
                return NocturneLobbySettings.IsHideAndSeek
                    ? (ru ? HostHideAndSeekSubsRu : HostHideAndSeekSubsEn)
                    : (ru ? HostSubsRu : HostSubsEn);
            case SettingsTab:
                return ru ? SettingsSubsRu : SettingsSubsEn;
        }
        return null;
    }

    [HideFromIl2Cpp]
    private int SubBar(float x, ref float y, float w, string[] ru, string[] en)
        => SubBar(x, ref y, w, NocturneText.IsRussian ? ru : en);

    [HideFromIl2Cpp]
    private int SubBar(float x, ref float y, float w, string[] names)
    {
        int cur = Ui.Clamp(_subTab[_tab], 0, names.Length - 1);
        _subTab[_tab] = cur;

        if (_subPinned)
            return cur;

        if (NocturneStyle.Lite)
        {
            float segW = w / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                Color bg = GUI.backgroundColor;
                if (cur == i)
                    GUI.backgroundColor = Ui.C(0.5f, 0.5f, 0.5f, 1f);
                if (GUI.Button(Ui.R(x + i * segW, y, segW - 2f, 26f), names[i]) && cur != i)
                {
                    _subTab[_tab] = i;
                    _scroll = 0f;
                    _scrollPending = 0f;
                }
                GUI.backgroundColor = bg;
            }
            y += 32f;
            return cur;
        }

        NocturnePalette p = NocturneStyle.Current;
        int cols = names.Length <= 5 ? names.Length : 4;
        int rows = Ui.CeilToInt(names.Length / (float)cols);
        float rowH = 26f;
        bool paint = NocturneStyle.Painting;

        float pillX = 0f, pillY = 0f;
        if (paint)
        {
            for (int rr = 0; rr < rows; rr++)
            {
                var bar = Ui.R(x, y + rr * (rowH + 4f), w, rowH);
                if (!Cull(bar.m_YMin, bar.m_Height))
                    Skin.Glass(bar, 13);
            }

            int cr = cur / cols;
            int cc = cur - cr * cols;
            float segW = w / Ui.Min(cols, names.Length - cr * cols);
            var tgt = Ui.R(x + cc * segW + 3f, y + cr * (rowH + 4f) + 3f, segW - 6f, rowH - 6f);
            Rect pill = _subPill[_tab];
            if (pill.m_Width <= 0f || _inScroll || _resize != 0)
                pill = tgt;
            else
            {
                float k = 1f - Ui.Exp(-16f * NocturneStyle.Dt);
                pill = Ui.R(Ui.Lerp(pill.m_XMin, tgt.m_XMin, k), Ui.Lerp(pill.m_YMin, tgt.m_YMin, k),
                    Ui.Lerp(pill.m_Width, tgt.m_Width, k), Ui.Lerp(pill.m_Height, tgt.m_Height, k));
                if (Ui.Abs(pill.m_XMin - tgt.m_XMin) + Ui.Abs(pill.m_YMin - tgt.m_YMin) + Ui.Abs(pill.m_Width - tgt.m_Width) < 0.4f)
                    pill = tgt;
            }
            _subPill[_tab] = pill;
            if (!Cull(tgt.m_YMin, tgt.m_Height))
                Skin.Grad(pill, 10);
            pillX = pill.m_XMin + pill.m_Width * 0.5f;
            pillY = pill.m_YMin + pill.m_Height * 0.5f;
        }

        for (int rr = 0; rr < rows; rr++)
        {
            int from = rr * cols;
            int cnt = Ui.Min(cols, names.Length - from);
            var bar = Ui.R(x, y + rr * (rowH + 4f), w, rowH);
            if (Cull(bar.m_YMin, bar.m_Height))
                continue;
            float segW = bar.m_Width / cnt;

            for (int c = 0; c < cnt; c++)
            {
                int i = from + c;
                var seg = Ui.R(bar.m_XMin + c * segW, bar.m_YMin, segW, bar.m_Height);
                bool on = cur == i;
                if (paint)
                {
                    Tc(_smallBtn, Ui.In(seg, Ui.V(pillX, pillY)) ? Rgb(26, 11, 20) : Pane.A(p.Text, 0.72f));
                    Lab(seg, names[i], _smallBtn);
                }
                if (Btn(seg) && !on)
                {
                    _subTab[_tab] = i;
                    _scroll = 0f;
                    _scrollPending = 0f;
                    _tabAnimAt = Time.unscaledTime;
                    _tabLag = 0f;
                }
            }
        }
        y += rows * (rowH + 4f) + 6f;
        return cur;
    }

    [HideFromIl2Cpp]
    private bool ActionRow(Rect body, NocturneIcon icon, string label, string btn)
    {
        var row = Ui.R(body.m_XMin, body.m_YMin, body.m_Width, 44f);
        float bw = _layCols > 1 ? 84f : 112f;
        var bt = Ui.R(Ui.Right(row) - bw, row.m_YMin + 5f, bw, 34f);

        if (NocturneStyle.Painting)
        {
            NocturnePalette p = NocturneStyle.Current;
            var sq = Ui.R(row.m_XMin, row.m_YMin + 2f, 40f, 40f);
            Skin.Glass(sq, 14);
            NocturneIcons.Draw(icon, Ui.R(sq.m_XMin + 10f, sq.m_YMin + 10f, 20f, 20f), p.Accent);
            Lab(Ui.R(Ui.Right(sq) + 14f, row.m_YMin, row.m_Width - (bw + 58f), 44f), label, _rowLabel);

            Skin.Glass(bt, 17);
            if (Ui.In(bt, M))
                NocturneStyle.FillRounded(bt, Pane.A(p.Accent, 0.26f), 17);
            Lab(bt, btn, _btnLabel);
        }
        Skin.Hair(row.m_XMin, row.m_YMin + 45f, row.m_Width);

        return Btn(bt);
    }

    private void ValueChip(float right, float y, float h, string text, float maxW = 150f)
    {
        if (!NocturneStyle.Painting)
            return;

        text ??= string.Empty;
        float need = NocturneStyle.Lite ? float.MaxValue : LabWidth(text, _valueClip, 2) + 18f;
        if (need > maxW)
        {
            Lab(Ui.R(right - maxW, y, maxW, h), text, _value);
            return;
        }

        float cw = Ui.Max(34f, need);
        var r = Ui.R(right - cw, y, cw, h);
        Skin.Glass(r, Ui.RoundToInt(h * 0.5f));
        Lab(r, text, _valueC);
    }

    private void InfoRow(float x, ref float y, float w, string label, string value)
    {
        Lab(Ui.R(x + 2f, y, w * 0.38f, 28f), label, _muted);
        ValueChip(x + w - 2f, y + 3f, 22f, value, w * 0.62f - 4f);
        y += 30f;
        Skin.Hair(x, y - 1f, w);
    }

    [HideFromIl2Cpp]
    private void Toggle(float x, ref float y, float w, string label, ConfigEntry<bool> entry)
    {
        if (entry == null)
        {
            y += RowH;
            return;
        }
        string fk = FavKey(entry);
        var it = FavReg(fk, FavKind.Bool);
        if (it != null)
        {
            it.Label = label;
            it.B = entry;
        }
        if (Cull(y, RowH))
        {
            y += RowH;
            return;
        }
        FavRow(Ui.R(x, y, w, RowH - 4f), fk);
        if (NocturneStyle.Lite)
        {
            bool nv = GUI.Toggle(Ui.R(x + 4f, y, w - 8f, RowH - 4f), entry.Value, label);
            if (nv != entry.Value)
                entry.Value = nv;
            y += RowH;
            return;
        }
        var r = Ui.R(x, y, w, RowH - 4f);
        HoverFill(r);
        if (Btn(r))
        {
            entry.Value = !entry.Value;
            RecentTouch(fk);
        }

        Lab(Ui.R(r.m_XMin + 10f, r.m_YMin, r.m_Width - RowPad, r.m_Height), label, _rowLabel);
        DrawPill(Ui.R(Ui.Right(r) - 50f, r.m_YMin + (r.m_Height - 24f) / 2f, 46f, 24f), entry.Value, entry);
        y += RowH;
        Skin.Hair(x, y - 2f, w);
    }

    [HideFromIl2Cpp]
    private void Slider(float x, ref float y, float w, string label, ConfigEntry<float> entry, float min, float max, string fmt)
    {
        if (entry == null)
        {
            y += RowH;
            return;
        }
        string fk = FavKey(entry);
        var fit = FavReg(fk, FavKind.Float);
        if (fit != null)
        {
            fit.Label = label;
            fit.F = entry;
            fit.Min = min;
            fit.Max = max;
            fit.Fmt = fmt;
        }
        if (Cull(y, SliderHeight))
        {
            y += SliderHeight;
            return;
        }
        FavRow(Ui.R(x, y, w, 46f), fk);
        if (NocturneStyle.Lite)
        {
            Lab(Ui.R(x + 6f, y, w - RowPad + 4f, 20f), label, _rowLabel);
            Lab(Ui.R(x + w - 60f, y, 56f, 20f), Num(entry, entry.Value, fmt), _value);
            y += 22f;
            entry.Value = GUI.HorizontalSlider(Ui.R(x + 6f, y + 3f, w - 12f, 16f), entry.Value, min, max);
            y += 24f;
            return;
        }
        Lab(Ui.R(x + 10f, y, w - RowPad, 22f), label, _rowLabel);
        ValueChip(x + w - 4f, y + 1f, 20f, Num(entry, entry.Value, fmt));
        y += 26f;

        var track = Ui.R(x + 10f, y + 2f, w - 20f, 8f);
        Event e = NocturneStyle.Ev;
        var hit = Ui.R(track.m_XMin - 8f, track.m_YMin - 10f, track.m_Width + 16f, 28f);
        if (e != null && NocturneStyle.Is(EventType.MouseDown) && Ui.In(hit, NocturneStyle.Mouse))
        {
            _slider = 0;
            _sliderEntry = entry;
            e.Use();
        }
        if (ReferenceEquals(_sliderEntry, entry) && e != null)
        {
            if (NocturneStyle.Is(EventType.MouseDrag) || NocturneStyle.Is(EventType.MouseDown))
            {
                entry.Value = Ui.Lerp(min, max, Ui.Clamp01((NocturneStyle.Mouse.x - track.m_XMin) / track.m_Width));
                e.Use();
            }
            else if (NocturneStyle.Is(EventType.MouseUp))
            {
                _sliderEntry = null;
                e.Use();
            }
        }

        float t = Ui.InverseLerp(min, max, entry.Value);
        DrawTrack(track, t, ReferenceEquals(_sliderEntry, entry) || Ui.In(hit, M));
        y += 24f;
        Skin.Hair(x, y - 2f, w);
    }

    [HideFromIl2Cpp]
    private void SliderInt(float x, ref float y, float w, string label, ConfigEntry<int> entry, int min, int max)
    {
        if (entry == null)
        {
            y += RowH;
            return;
        }
        string fk = FavKey(entry);
        var iit = FavReg(fk, FavKind.Int);
        if (iit != null)
        {
            iit.Label = label;
            iit.I = entry;
            iit.Min = min;
            iit.Max = max;
        }
        if (Cull(y, SliderHeight))
        {
            y += SliderHeight;
            return;
        }
        FavRow(Ui.R(x, y, w, 46f), fk);
        if (NocturneStyle.Lite)
        {
            Lab(Ui.R(x + 6f, y, w - RowPad + 4f, 20f), label, _rowLabel);
            Lab(Ui.R(x + w - 60f, y, 56f, 20f), NumInt(entry, entry.Value), _value);
            y += 22f;
            entry.Value = Ui.RoundToInt(GUI.HorizontalSlider(Ui.R(x + 6f, y + 3f, w - 12f, 16f), entry.Value, min, max));
            y += 24f;
            return;
        }
        Lab(Ui.R(x + 10f, y, w - RowPad, 22f), label, _rowLabel);
        ValueChip(x + w - 4f, y + 1f, 20f, NumInt(entry, entry.Value));
        y += 26f;

        const float arrowW = 24f;
        var leftBtn = Ui.R(x + 8f, y - 3f, arrowW, 20f);
        var rightBtn = Ui.R(x + w - arrowW - 8f, y - 3f, arrowW, 20f);
        if (ArrowButton(leftBtn, "◂"))
            entry.Value = Ui.Clamp(entry.Value - 1, min, max);
        if (ArrowButton(rightBtn, "▸"))
            entry.Value = Ui.Clamp(entry.Value + 1, min, max);

        var track = Ui.R(Ui.Right(leftBtn) + 8f, y + 2f, rightBtn.m_XMin - Ui.Right(leftBtn) - 16f, 8f);
        Event e = NocturneStyle.Ev;
        var hit = Ui.R(track.m_XMin, track.m_YMin - 10f, track.m_Width, 28f);
        if (e != null && NocturneStyle.Is(EventType.MouseDown) && Ui.In(hit, NocturneStyle.Mouse))
        {
            _slider = 0;
            _sliderEntry = entry;
            e.Use();
        }
        if (ReferenceEquals(_sliderEntry, entry) && e != null)
        {
            if (NocturneStyle.Is(EventType.MouseDrag) || NocturneStyle.Is(EventType.MouseDown))
            {
                entry.Value = Ui.Clamp(Ui.RoundToInt(Ui.Lerp(min, max, Ui.Clamp01((NocturneStyle.Mouse.x - track.m_XMin) / track.m_Width))), min, max);
                e.Use();
            }
            else if (NocturneStyle.Is(EventType.MouseUp))
            {
                _sliderEntry = null;
                e.Use();
            }
        }

        float t = Ui.InverseLerp(min, max, entry.Value);
        DrawTrack(track, t, ReferenceEquals(_sliderEntry, entry) || Ui.In(hit, M));
        y += 24f;
        Skin.Hair(x, y - 2f, w);
    }

    private int SliderIntVal(float x, ref float y, float w, string label, int value, int min, int max, string suffix, int key = 0)
    {
        value = Ui.Clamp(value, min, max);
        if (Cull(y, 50f))
        {
            y += 50f;
            return value;
        }
        Lab(Ui.R(x + 10f, y, w - RowPad, 22f), label, _rowLabel);
        ValueChip(x + w - 4f, y + 1f, 20f, Suf(label, value, suffix));
        y += 26f;

        const float arrowW = 24f;
        var leftBtn = Ui.R(x + 8f, y - 3f, arrowW, 20f);
        var rightBtn = Ui.R(x + w - arrowW - 8f, y - 3f, arrowW, 20f);
        if (ArrowButton(leftBtn, "◂"))
            value = Ui.Clamp(value - 1, min, max);
        if (ArrowButton(rightBtn, "▸"))
            value = Ui.Clamp(value + 1, min, max);

        var track = Ui.R(Ui.Right(leftBtn) + 8f, y + 2f, rightBtn.m_XMin - Ui.Right(leftBtn) - 16f, 8f);
        int id = key != 0 ? key : label.GetHashCode();
        Event e = NocturneStyle.Ev;
        var hit = Ui.R(track.m_XMin, track.m_YMin - 10f, track.m_Width, 28f);
        if (e != null && NocturneStyle.Is(EventType.MouseDown) && Ui.In(hit, NocturneStyle.Mouse))
        {
            _sliderEntry = null;
            _slider = id;
            e.Use();
        }
        if (_slider == id && e != null)
        {
            if (NocturneStyle.Is(EventType.MouseDrag) || NocturneStyle.Is(EventType.MouseDown))
            {
                value = Ui.Clamp(Ui.RoundToInt(Ui.Lerp(min, max, Ui.Clamp01((NocturneStyle.Mouse.x - track.m_XMin) / track.m_Width))), min, max);
                e.Use();
            }
            else if (NocturneStyle.Is(EventType.MouseUp))
            {
                _slider = 0;
                e.Use();
            }
        }

        float t = Ui.InverseLerp(min, max, value);
        DrawTrack(track, t, _slider == id || Ui.In(hit, M));
        y += 24f;
        Skin.Hair(x, y - 2f, w);
        return value;
    }

    private float SliderFloatVal(float x, ref float y, float w, string label, float value, float min, float max, float step, string fmt, string suffix)
    {
        value = Ui.Clamp(value, min, max);
        if (Cull(y, 50f))
        {
            y += 50f;
            return value;
        }
        Lab(Ui.R(x + 10f, y, w - RowPad, 22f), label, _rowLabel);
        ValueChip(x + w - 4f, y + 1f, 20f, Suf(label, value, fmt, suffix));
        y += 26f;

        const float arrowW = 24f;
        var leftBtn = Ui.R(x + 8f, y - 3f, arrowW, 20f);
        var rightBtn = Ui.R(x + w - arrowW - 8f, y - 3f, arrowW, 20f);
        if (ArrowButton(leftBtn, "◂"))
            value = Ui.Clamp(value - step, min, max);
        if (ArrowButton(rightBtn, "▸"))
            value = Ui.Clamp(value + step, min, max);

        var track = Ui.R(Ui.Right(leftBtn) + 8f, y + 2f, rightBtn.m_XMin - Ui.Right(leftBtn) - 16f, 8f);
        int id = label.GetHashCode();
        Event e = NocturneStyle.Ev;
        var hit = Ui.R(track.m_XMin, track.m_YMin - 10f, track.m_Width, 28f);
        if (e != null && NocturneStyle.Is(EventType.MouseDown) && Ui.In(hit, NocturneStyle.Mouse))
        {
            _sliderEntry = null;
            _slider = id;
            e.Use();
        }
        if (_slider == id && e != null)
        {
            if (NocturneStyle.Is(EventType.MouseDrag) || NocturneStyle.Is(EventType.MouseDown))
            {
                float raw = Ui.Lerp(min, max, Ui.Clamp01((NocturneStyle.Mouse.x - track.m_XMin) / track.m_Width));
                value = Ui.Clamp(Ui.Round(raw / step) * step, min, max);
                e.Use();
            }
            else if (NocturneStyle.Is(EventType.MouseUp))
            {
                _slider = 0;
                e.Use();
            }
        }

        float t = Ui.InverseLerp(min, max, value);
        DrawTrack(track, t, _slider == id || Ui.In(hit, M));
        y += 24f;
        Skin.Hair(x, y - 2f, w);
        return value;
    }

    private bool ToggleVal(float x, ref float y, float w, string label, bool value)
    {
        if (Cull(y, RowH))
        {
            y += RowH;
            return value;
        }
        var r = Ui.R(x, y, w, RowH - 4f);
        HoverFill(r);
        bool clicked = Btn(r);
        Lab(Ui.R(r.m_XMin + 10f, r.m_YMin, r.m_Width - RowPad, r.m_Height), label, _rowLabel);
        bool next = clicked ? !value : value;
        DrawPill(Ui.R(Ui.Right(r) - 50f, r.m_YMin + (r.m_Height - 24f) / 2f, 46f, 24f), next, label);
        y += RowH;
        Skin.Hair(x, y - 2f, w);
        return next;
    }

    [HideFromIl2Cpp]
    private void FpsSlider(float x, ref float y, float w, string label, ConfigEntry<int> entry)
    {
        if (entry == null)
        {
            y += RowH;
            return;
        }
        if (Cull(y, 50f))
        {
            y += 50f;
            return;
        }
        const int min = 30, max = 300, step = 5;
        Lab(Ui.R(x + 10f, y, w - RowPad, 22f), label, _rowLabel);
        ValueChip(x + w - 4f, y + 1f, 20f, entry.Value >= max ? "∞" : NumInt(entry, entry.Value));
        y += 26f;

        const float arrowW = 24f;
        var leftBtn = Ui.R(x + 8f, y - 3f, arrowW, 20f);
        var rightBtn = Ui.R(x + w - arrowW - 8f, y - 3f, arrowW, 20f);
        if (ArrowButton(leftBtn, "◂"))
            entry.Value = Ui.Clamp(entry.Value - step, min, max);
        if (ArrowButton(rightBtn, "▸"))
            entry.Value = Ui.Clamp(entry.Value + step, min, max);

        var track = Ui.R(Ui.Right(leftBtn) + 8f, y + 2f, rightBtn.m_XMin - Ui.Right(leftBtn) - 16f, 8f);
        Event e = NocturneStyle.Ev;
        var hit = Ui.R(track.m_XMin, track.m_YMin - 10f, track.m_Width, 28f);
        if (e != null && NocturneStyle.Is(EventType.MouseDown) && Ui.In(hit, NocturneStyle.Mouse))
        {
            _slider = 0;
            _sliderEntry = entry;
            e.Use();
        }
        if (ReferenceEquals(_sliderEntry, entry) && e != null)
        {
            if (NocturneStyle.Is(EventType.MouseDrag) || NocturneStyle.Is(EventType.MouseDown))
            {
                int raw = Ui.RoundToInt(Ui.Lerp(min, max, Ui.Clamp01((NocturneStyle.Mouse.x - track.m_XMin) / track.m_Width)));
                entry.Value = Ui.Clamp(Ui.RoundToInt(raw / (float)step) * step, min, max);
                e.Use();
            }
            else if (NocturneStyle.Is(EventType.MouseUp))
            {
                _sliderEntry = null;
                e.Use();
            }
        }

        float t = Ui.InverseLerp(min, max, entry.Value);
        DrawTrack(track, t, ReferenceEquals(_sliderEntry, entry) || Ui.In(hit, M));
        y += 24f;
        Skin.Hair(x, y - 2f, w);
    }

    private bool ArrowButton(Rect r, string glyph)
    {
        if (NocturneStyle.Painting)
        {
            if (Ui.In(r, M))
                Skin.Lit(r, 10);
            else
                Skin.Glass(r, 10);
            Lab(r, glyph, _arrow);
        }
        return Btn(r);
    }

    private static void DrawTrack(Rect track, float t, bool hot)
    {
        if (!NocturneStyle.Painting)
            return;
        float kx = track.m_XMin + track.m_Width * t;
        float cy = track.m_YMin + track.m_Height * 0.5f;
        var bar = Ui.R(track.m_XMin, cy - 3f, track.m_Width, 6f);
        NocturneStyle.FillRounded(bar, Pane.A(Ui.White, 0.18f), 3);
        Skin.Grad(Ui.R(bar.m_XMin, bar.m_YMin, Ui.Max(6f, bar.m_Width * t), bar.m_Height), 3);
        float rad = hot ? 9f : 8f;
        if (hot)
            NocturneStyle.FillRounded(Ui.R(kx - 14f, cy - 14f, 28f, 28f), Pane.A(NocturneStyle.Current.Accent, 0.24f), 14);
        Skin.Knob(kx - rad, cy - rad, rad * 2f, 1f);
    }

    [HideFromIl2Cpp]
    private void HueRow(float x, ref float y, float w, string label, ConfigEntry<float> entry)
    {
        Lab(Ui.R(x + 12f, y, w - 24f, 20f), label, _muted);
        y += 22f;

        var track = Ui.R(x + 14f, y, w - 28f, 16f);
        NocturneStyle.DrawHueBar(track);
        NocturneStyle.StrokeRounded(track, Pane.A(Ui.Black, 0.3f), 4, 1);

        float hue = Ui.Clamp01(entry.Value);
        float kx = track.m_XMin + track.m_Width * hue;
        var knob = Ui.R(kx - 5f, track.m_YMin - 3f, 10f, track.m_Height + 6f);
        NocturneStyle.FillRounded(knob, Ui.White, 4);
        NocturneStyle.StrokeRounded(knob, Pane.A(Ui.Black, 0.5f), 4, 1);

        Event e = NocturneStyle.Ev;
        var hit = Ui.R(track.m_XMin, track.m_YMin - 8f, track.m_Width, track.m_Height + 16f);
        if (e != null && (NocturneStyle.Is(EventType.MouseDown) || (NocturneStyle.Is(EventType.MouseDrag) && _hueDrag)) && Ui.In(hit, NocturneStyle.Mouse))
        {
            if (NocturneStyle.Is(EventType.MouseDown))
                _hueDrag = true;
            entry.Value = Ui.Clamp01((NocturneStyle.Mouse.x - track.m_XMin) / track.m_Width);
            e.Use();
        }
        if (e != null && NocturneStyle.Is(EventType.MouseUp))
            _hueDrag = false;

        y += 22f;
    }

    private void Chip(float x, float y, Color c)
    {
        var r = Ui.R(x, y + 5f, 50f, RowH - 14f);
        NocturneStyle.FillRounded(r, c, 6);
        NocturneStyle.StrokeRounded(r, Pane.A(Ui.Black, 0.3f), 6, 1);
    }

    private void ColorChips(float x, ref float y, float w, string label, Color first, Color second)
    {
        if (!Cull(y, RowH))
        {
            Lab(Ui.R(x + 10f, y, w - 130f, RowH - 4f), label, _rowLabel);
            Chip(x + w - 114f, y, first);
            Chip(x + w - 58f, y, second);
        }
        y += RowH;
    }

    private void ColorChips(float x, ref float y, float w, string label, Color first, Color second, Color third)
    {
        if (!Cull(y, RowH))
        {
            Lab(Ui.R(x + 10f, y, w - 190f, RowH - 4f), label, _rowLabel);
            Chip(x + w - 172f, y, first);
            Chip(x + w - 114f, y, second);
            Chip(x + w - 56f, y, third);
        }
        y += RowH;
    }

    private void ThemeSwatches(float x, float y, float w)
    {
        int n = NocturneStyle.ThemeCount;
        int cols = ThemeCols(w);
        int cur = NocturneConfig.ThemeIndex.Value;
        for (int i = 0; i < n; i++)
        {
            var r = Ui.R(x + (i % cols) * (SwW + SwGap), y + (i / cols) * (SwH + SwGap), SwW, SwH);
            NocturneStyle.FillRounded(r, NocturneStyle.ThemeAt(i).Accent, 6);
            NocturneStyle.StrokeRounded(r, i == cur ? Ui.White : Pane.A(Ui.Black, 0.30f), 6, i == cur ? 2 : 1);
            if (Btn(r))
                NocturneConfig.ThemeIndex.Value = i;
        }
    }

    [HideFromIl2Cpp]
    private void DrawPill(Rect track, bool on, object key)
    {
        if (!NocturneStyle.Painting)
            return;

        NocturnePalette p = NocturneStyle.Current;
        float target = on ? 1f : 0f;

        float a = target;
        if (key != null)
        {
            bool known = _pillAnim.TryGetValue(key, out a);
            if (!known)
            {
                a = target;
                _pillAnim[key] = a;
                _pillVel[key] = 0f;
            }
            else
            {
                float v;
                _pillVel.TryGetValue(key, out v);
                if (Ui.Abs(a - target) > 0.0004f || Ui.Abs(v) > 0.0004f)
                {
                    float dt = NocturneStyle.Dt;
                    v += (-300f * (a - target) - 24f * v) * dt;
                    a += v * dt;
                    if (Ui.Abs(a - target) < 0.0004f && Ui.Abs(v) < 0.0004f)
                    {
                        a = target;
                        v = 0f;
                    }
                    _pillAnim[key] = a;
                    _pillVel[key] = v;
                }
            }
        }
        float e = Ui.Clamp01(a);
        float kpos = Ui.Clamp(a, -0.12f, 1.12f);
        int r = Ui.RoundToInt(track.m_Height / 2f);

        if (e > 0.01f && Ui.In(track, M))
            NocturneStyle.FillRounded(Ui.R(track.m_XMin - 2f, track.m_YMin - 2f, track.m_Width + 4f, track.m_Height + 4f), Pane.A(p.Accent, 0.30f * e), r + 2);

        if (a == target && Skin.Switch(track, on))
            return;

        if (e < 0.99f)
            Skin.Glass(track, r);
        if (e > 0.01f)
            Skin.Grad(track, r, e);

        float knob = track.m_Height - 6f;
        float kx = Ui.Lerp(track.m_XMin + 3f, Ui.Right(track) - knob - 3f, kpos);
        Skin.Knob(kx, track.m_YMin + 3f, knob, 0.8f + 0.2f * e);
    }

    private void HoverFill(Rect r)
    {
        if (!NocturneStyle.Painting)
            return;

        bool hot = Ui.In(r, NocturneStyle.Mouse);
        int id = RectId(Ui.R(r.m_XMin, r.m_YMin + _scroll, r.m_Width, r.m_Height));
        _hov.TryGetValue(id, out float a);
        float goal = hot ? 1f : 0f;
        if (a != goal)
        {
            a = Ui.MoveTowards(a, goal, NocturneStyle.Dt * (hot ? 10f : 5f));
            if (a <= 0f)
                _hov.Remove(id);
            else
            {
                if (_hov.Count > 256 && !_hov.ContainsKey(id))
                    _hov.Clear();
                _hov[id] = a;
            }
        }
        if (a > 0.01f)
            NocturneStyle.FillRounded(r, Pane.A(Ui.White, 0.07f * a), 10);
    }

    private string CustomText(Rect r, string text, string key, int max = 24, GUIStyle st = null, float pad = 10f, bool keepEndVisible = false)
    {
        bool focused = _textFocus == key;
        if (NocturneStyle.Painting)
        {
            int rad = Ui.Min(13, Ui.RoundToInt(r.m_Height * 0.5f));
            Skin.Glass(r, rad);
            if (focused)
                NocturneStyle.StrokeRounded(r, Pane.A(NocturneStyle.Current.Accent, 0.85f), rad, 1);
        }

        Event e = NocturneStyle.Ev;
        if (e != null && NocturneStyle.Is(EventType.MouseDown))
            _textFocus = Ui.In(r, NocturneStyle.Mouse) ? key : (_textFocus == key ? null : _textFocus);

        if (focused && e != null && NocturneStyle.Is(EventType.KeyDown))
        {
            bool mod = e.control || e.command;
            if (mod && (e.keyCode == KeyCode.V || e.keyCode == KeyCode.C || e.keyCode == KeyCode.X))
            {
                if (e.keyCode == KeyCode.V)
                {
                    string clip = GUIUtility.systemCopyBuffer ?? string.Empty;
                    for (int i = 0; i < clip.Length && text.Length < max; i++)
                    {
                        char ch = clip[i];
                        if (!char.IsControl(ch))
                            text += ch;
                    }
                }
                else
                {
                    GUIUtility.systemCopyBuffer = text;
                    if (e.keyCode == KeyCode.X)
                        text = string.Empty;
                }
                e.Use();
            }
            else if (e.keyCode == KeyCode.Backspace)
            {
                if (text.Length > 0)
                    text = text.Substring(0, text.Length - 1);
                e.Use();
            }
            else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
            {
                _textFocus = null;
                e.Use();
            }
            else if (e.character != '\0' && !char.IsControl(e.character) && text.Length < max)
            {
                text += e.character;
                e.Use();
            }
        }

        if (NocturneStyle.Painting)
        {
            bool caret = focused && NocturneStyle.Now % 1f < 0.5f;
            Rect textRect = Ui.R(r.m_XMin + pad, r.m_YMin, r.m_Width - pad - 8f, r.m_Height);
            GUIStyle textStyle = st != null ? st : _rowLabel;
            if (keepEndVisible && focused)
            {
                string shown = caret ? text + "|" : text;
                float width = textStyle.CalcSize(new GUIContent(shown)).x;
                GUI.BeginGroup(textRect);
                GUI.Label(Ui.R(-Ui.Max(0f, width - textRect.m_Width), 0f, Ui.Max(width, textRect.m_Width), textRect.m_Height), shown, textStyle);
                GUI.EndGroup();
            }
            else
                Lab(textRect, caret ? text + "|" : text, textStyle);
        }
        return text;
    }
}
