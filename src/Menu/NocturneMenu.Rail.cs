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
    [HideFromIl2Cpp]
    private int[] RailOrder()
    {
        if (_railOrder != null)
            return _railOrder;

        var list = new List<int>(Tabs.Length + 2);
        for (int g = 0; g < RailGroups.Length; g++)
            list.AddRange(RailGroups[g]);
        list.Add(Tabs.Length + 1);
        list.Add(Tabs.Length);
        _railOrder = list.ToArray();
        return _railOrder;
    }

    private void DrawRail(Rect area)
    {
        Event e = NocturneStyle.Ev;
        if (e != null && NocturneStyle.Is(EventType.ScrollWheel) && Ui.In(area, NocturneStyle.Mouse))
        {
            int[] order = RailOrder();
            int at = System.Array.IndexOf(order, _tab);
            if (at >= 0)
                SetTab(order[Ui.Clamp(at + (e.delta.y > 0f ? 1 : -1), 0, order.Length - 1)]);
            e.Use();
        }

        bool paint = NocturneStyle.Painting;
        _railIdx = 0;
        if (paint)
            DrawRailPill(area);

        float y = area.m_YMin + 2f;
        for (int g = 0; g < RailGroups.Length; g++)
        {
            if (paint)
                RailGroupLabel(area, y, Up(GroupName(g)));
            y += 18f;
            for (int k = 0; k < RailGroups[g].Length; k++)
                RailItem(area, ref y, RailGroups[g][k]);
            y += 6f;
        }

        if (paint)
            RailGroupLabel(area, y, Up(NocturneText.T("Мод", "Mod")));
        y += 18f;
        RailItem(area, ref y, Tabs.Length + 1);
        RailItem(area, ref y, Tabs.Length);
    }

    private void RailGroupLabel(Rect area, float y, string text)
    {
        float e = Ent(0.10f + _railIdx * 0.026f, 0.28f);
        _railIdx++;
        Color keep = Dim(e);
        Lab(Ui.R(Ui.Round(area.m_XMin + 12f - 14f * (1f - e)), y, area.m_Width - 16f, 16f), text, _railGroup);
        NocturneStyle.Restore(keep);
    }

    private void RailItem(Rect area, ref float y, int i)
    {
        NocturnePalette p = NocturneStyle.Current;
        var r = Ui.R(area.m_XMin + 6f, y, area.m_Width - 12f, 31f);
        y += 33f;

        bool hover = Ui.In(r, M);
        float e = Ent(0.10f + _railIdx * 0.026f, 0.28f);
        _railIdx++;

        if (NocturneStyle.Painting)
        {
            var rv = Ui.R(Ui.Round(r.m_XMin - 14f * (1f - e)), r.m_YMin, r.m_Width, r.m_Height);
            Color keep = Dim(e);
            float act = Ui.Clamp01(1f - Ui.Abs(r.m_YMin - area.m_YMin - _railSelOff) / 33f);
            if (hover && act < 1f)
                NocturneStyle.FillRounded(rv, Pane.A(Ui.White, 0.06f * (1f - act)), 15);

            NocturneIcon icon = i < Tabs.Length ? Tabs[i].Icon : (i == Tabs.Length ? NocturneIcon.Gear : NocturneIcon.Star);
            Color ic = Ui.Mix(hover ? Pane.A(p.Text, 0.95f) : Pane.A(p.Text, 0.62f), p.Accent, act);
            NocturneIcons.Draw(icon, Ui.R(rv.m_XMin + 10f, rv.m_YMin + 7f, 18f, 18f), ic);

            string nm = i < Tabs.Length
                ? Tabs[i].Name
                : (i == Tabs.Length ? NocturneText.T("Настройки", "Settings") : NocturneText.T("Избранное", "Favorites"));
            bool on = act > 0.5f;
            Tc(on ? _railOn : _railLabel, on ? p.Text : (hover ? Pane.A(p.Text, 0.92f) : Pane.A(p.Text, 0.66f)));
            Lab(Ui.R(rv.m_XMin + 36f, rv.m_YMin, rv.m_Width - 44f, rv.m_Height), nm, on ? _railOn : _railLabel);
            NocturneStyle.Restore(keep);
        }

        if (Btn(r))
            SetTab(i);
    }

    private void DrawRailPill(Rect area)
    {
        float target = RailOffset(_tab);
        if (target < 0f)
            return;

        if (_railSelOff < 0f)
            _railSelOff = target;
        else
        {
            _railSelOff = Ui.Lerp(_railSelOff, target, 1f - Ui.Exp(-18f * NocturneStyle.Dt));
            if (Ui.Abs(_railSelOff - target) < 0.4f)
                _railSelOff = target;
        }

        Color keep = Dim(Ent(0.22f, 0.3f));
        Skin.Lit(Ui.R(area.m_XMin + 6f, area.m_YMin + _railSelOff, area.m_Width - 12f, 31f), 15);
        NocturneStyle.Restore(keep);
    }

    private static float RailOffset(int tab)
    {
        float y = 2f;
        for (int g = 0; g < RailGroups.Length; g++)
        {
            y += 18f;
            for (int k = 0; k < RailGroups[g].Length; k++)
            {
                if (RailGroups[g][k] == tab)
                    return y;
                y += 33f;
            }
            y += 6f;
        }

        y += 18f;
        if (tab == Tabs.Length + 1)
            return y;
        y += 33f;
        return tab == Tabs.Length ? y : -1f;
    }

    private int ColsFor(float w)
    {
        int forced = NocturneConfig.MenuColumns != null ? NocturneConfig.MenuColumns.Value : 0;
        if (forced > 0)
            return Ui.Clamp(forced, 1, 3);
        return Ui.Clamp(Ui.FloorToInt((w + LayGap) / (LayMinCol + LayGap)), 1, 3);
    }

    private void LayBegin(float x, float y, float w, int cols)
    {
        _layCols = Ui.Clamp(cols, 1, 3);
        _layX = x;
        _layW = w;
        for (int i = 0; i < _layY.Length; i++)
            _layY[i] = y;

        bool tight = _layCols > 1 && LayColW() < 300f;
        int mode = tight ? 1 : 0;
        if (_rowLabel != null && mode != _fontMode)
        {
            _fontMode = mode;
            _rowLabel.fontSize = tight ? 13 : 15;
            _muted.fontSize = tight ? 11 : 13;
            _mutedClip.fontSize = _muted.fontSize;
            _value.fontSize = tight ? 12 : 13;
            _valueClip.fontSize = _value.fontSize;
            _valueC.fontSize = _value.fontSize;
        }
    }

    private float LayBottom()
    {
        float b = _layY[0];
        for (int i = 1; i < _layCols; i++)
            if (_layY[i] > b)
                b = _layY[i];
        return b;
    }

    private int LayPick()
    {
        int best = 0;
        for (int i = 1; i < _layCols; i++)
            if (_layY[i] < _layY[best] - 0.5f)
                best = i;
        return best;
    }

    private int LaySuspend(ref float y)
    {
        if (_layCols <= 1)
            return 1;

        int cols = _layCols;
        y = LayBottom();
        _layCols = 1;
        return cols;
    }

    private void LayResume(int cols, float y)
    {
        if (cols <= 1)
            return;

        _layCols = cols;
        for (int i = 0; i < _layCols; i++)
            _layY[i] = y;
    }

    private void Sub(float x, ref float y, float w, string title)
    {
        if (Cull(y, 26f))
        {
            y += 26f;
            return;
        }
        NocturneStyle.Fill(Ui.R(x, y + 21f, w, 1f), Pane.A(Ui.White, 0.06f));
        if (!NocturneStyle.Lite)
            Skin.Grad(Ui.R(x + 2f, y + 8f, 10f, 4f), 2);
        Lab(Ui.R(x + 18f, y - 1f, w - 20f, 22f), Up(title), _cardTitle);
        y += 26f;
    }

    [HideFromIl2Cpp]
    private void DrawTabStrip(Rect area)
    {
        NocturnePalette p = NocturneStyle.Current;
        int total = Tabs.Length + 2;
        float step = area.m_Width / total;
        float cell = step - 2f;

        if (NocturneStyle.Painting)
        {
            float target = step * _tab + 1f;
            if (_tabSelOff < 0f)
                _tabSelOff = target;
            else
            {
                _tabSelOff = Ui.Lerp(_tabSelOff, target, 1f - Ui.Exp(-18f * NocturneStyle.Dt));
                if (Ui.Abs(_tabSelOff - target) < 0.4f)
                    _tabSelOff = target;
            }

            float ph = area.m_Height - 4f;
            int rad = Ui.Clamp(Ui.RoundToInt(Ui.Min(cell, ph) * 0.42f), 8, 15);
            NocturneStyle.FillRounded(area, Pane.A(Ui.White, 0.05f), 10);
            Color keep = Dim(Ent(0.22f, 0.3f));
            Skin.Lit(Ui.R(Ui.Round(area.m_XMin + _tabSelOff), area.m_YMin + 2f, cell, ph), rad);
            NocturneStyle.Restore(keep);
        }

        for (int i = 0; i < total; i++)
        {
            var r = Ui.R(area.m_XMin + step * i + 1f, area.m_YMin + 2f, cell, area.m_Height - 4f);
            bool on = i == _tab;
            bool hover = Ui.In(r, M);

            if (NocturneStyle.Painting)
            {
                if (!on && hover)
                    NocturneStyle.FillRounded(r, Pane.A(Ui.White, 0.07f), 8);

                NocturneIcon icon = i < Tabs.Length ? Tabs[i].Icon : (i == Tabs.Length ? NocturneIcon.Gear : NocturneIcon.Star);
                Color ic = on ? p.Accent : (hover ? Pane.A(p.Text, 0.92f) : Pane.A(p.Text, 0.58f));
                Vector2 mid = Ui.Mid(r);
                NocturneIcons.Draw(icon, Ui.R(mid.x - 9f, mid.y - 9f, 18f, 18f), ic);
            }

            if (Btn(r))
                SetTab(i);
        }
    }
}
