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
    private void DrawWindow()
    {
        if (NocturneStyle.Is(EventType.MouseDown))
        {
            _slider = 0;
            _sliderEntry = null;
        }

        NocturnePalette p = NocturneStyle.Current;
        NocturneStyle.Lite = NocturneConfig.LiteMenu != null && NocturneConfig.LiteMenu.Value;
        bool lite = NocturneStyle.Lite;
        if (lite || _compact)
        {
            GUI.skin.button.fontSize = 12;
            GUI.skin.toggle.fontSize = GUI.skin.label.fontSize = 13;
        }
        float w = _window.m_Width;
        float h = _window.m_Height;
        float op = NocturneConfig.MenuOpacity != null ? Ui.Clamp(NocturneConfig.MenuOpacity.Value, 0.45f, 1f) : 1f;
        NocturneStyle.Tint = Ui.C(1f, 1f, 1f, _fade * op);
        Skin.Begin(lite);

        Matrix4x4 keepM = GUI.matrix;
        if (_bgScale != 1f)
            GUIUtility.ScaleAroundPivot(Ui.V(_bgScale, _bgScale), Ui.V(w * 0.5f, h * 0.5f));
        if (lite || _compact)
            NocturneStyle.FillRounded(Ui.R(0f, 0f, w, h), lite ? Rgb(20, 21, 25) : Rgb(27, 28, 32), 16);
        else
        {
            NocturneStyle.Flush();
            GUI.Box(Ui.R(0f, 0f, w, h), NocturneStyle.Blank, _gradient);
        }
        NocturneMenuBg.Draw(Ui.R(0f, 0f, w, h));
        Color edge = Pane.A(Ui.White, lite ? 0.20f : 0.14f);
        if (_flare > 0.01f && !lite)
            edge = Ui.Mix(edge, Pane.A(p.Accent, 0.9f), _flare);
        NocturneStyle.StrokeRounded(Ui.R(0f, 0f, w, h), edge, 16, 1);
        GUI.matrix = keepM;

        DrawHeader(w, p);

        Rect area;
        if (_compact)
        {
            float top = CompactHeaderH + 6f;
            DrawTabStrip(Ui.R(8f, top, w - 16f, CompactTabsH));
            area = Ui.R(12f, top + CompactTabsH + 8f, w - 24f, h - (top + CompactTabsH + 8f) - FooterH);
        }
        else if (lite)
        {
            const float sideW = 150f;
            float colTop = HeaderH + 8f;
            DrawSearchBar(Ui.R(sideW + 8f, colTop, w - sideW - 8f - 16f, 26f));
            NocturneStyle.Fill(Ui.R(sideW, colTop, 1f, h - colTop - FooterH), Pane.A(Ui.White, 0.12f));

            float ty = colTop;
            int nn = Tabs.Length + 2;
            for (int i = 0; i < nn; i++)
            {
                string nm = i < Tabs.Length ? Tabs[i].Name : (i == Tabs.Length ? NocturneText.T("Настройки", "Settings") : NocturneText.T("Избранное", "Favorites"));
                Color bg = GUI.backgroundColor;
                if (_tab == i)
                    GUI.backgroundColor = Ui.C(0.5f, 0.5f, 0.5f, 1f);
                if (GUI.Button(Ui.R(8f, ty, sideW - 12f, 28f), "    " + nm) && _tab != i)
                {
                    _tab = i;
                    _scroll = 0f;
                    _scrollPending = 0f;
                }
                NocturneIcon icon = i < Tabs.Length ? Tabs[i].Icon : (i == Tabs.Length ? NocturneIcon.Gear : NocturneIcon.Star);
                NocturneIcons.Draw(icon, Ui.R(16f, ty + 6f, 16f, 16f), _tab == i ? p.Accent : p.Text);
                GUI.backgroundColor = bg;
                ty += 30f;
            }
            area = Ui.R(sideW + 8f, colTop + 32f, w - sideW - 8f - 16f, h - (colTop + 32f) - FooterH);
        }
        else
        {
            const float railW = 150f;
            float colTop = HeaderH + 8f;
            float railBottom = h - FooterH;

            Color keepS = Dim(Ent(0.06f, 0.3f));
            DrawSearchBar(Ui.R(8f, colTop, railW - 16f, 26f));
            NocturneStyle.Restore(keepS);
            DrawRail(Ui.R(0f, colTop + 34f, railW, railBottom - colTop - 34f));
            if (!NocturneMenuBg.Active)
                NocturneStyle.Fill(Ui.R(railW, HeaderH, 1f, h - HeaderH - 3f), Pane.A(Ui.White, 0.08f));

            float cxL = railW + 12f;
            if (NocturneStyle.Painting)
            {
                bool finding = !string.IsNullOrEmpty(_search);
                string secName = finding ? NocturneText.T("Поиск", "Search")
                    : _tab == FavTab ? NocturneText.T("Избранное", "Favorites")
                    : _tab < Tabs.Length ? Tabs[_tab].Name
                    : NocturneText.T("Настройки", "Settings");
                string blurb = finding ? NocturneText.T("Совпадения по всем разделам", "Matches across all sections") : TabBlurb(_tab);
                if (!string.Equals(secName, _titleNow))
                {
                    _titleOld = _titleNow;
                    _blurbOld = _blurbNow;
                    _titleNow = secName;
                    _blurbNow = blurb;
                    _titleAt = _titleOld != null ? NocturneStyle.Now : -10f;
                }

                float sw = Ui.Clamp01((NocturneStyle.Now - _titleAt) / 0.26f);
                float si = 1f - sw;
                float se2 = 1f - si * si * si;
                float ent = Ent(0.16f, 0.32f);
                float oy = Ui.Round((1f - ent) * 8f);
                Tc(_secTitle, p.Text);
                Tc(_subTitle, Pane.A(p.Text, 0.6f));
                Color keepT;
                if (sw < 1f && _titleOld != null)
                {
                    keepT = Dim((1f - se2) * ent);
                    Lab(Ui.R(cxL + 2f, colTop - 6f - Ui.Round(7f * se2) + oy, w - cxL - 52f, 30f), _titleOld, _secTitle);
                    Lab(Ui.R(cxL + 2f, colTop + 20f - Ui.Round(5f * se2) + oy, w - cxL - 52f, 18f), _blurbOld, _subTitle);
                    NocturneStyle.Restore(keepT);
                }
                keepT = Dim(se2 * ent);
                Lab(Ui.R(cxL + 2f, colTop - 6f + Ui.Round(7f * (1f - se2)) + oy, w - cxL - 52f, 30f), secName, _secTitle);
                Lab(Ui.R(cxL + 2f, colTop + 20f + Ui.Round(5f * (1f - se2)) + oy, w - cxL - 52f, 18f), blurb, _subTitle);
                NocturneStyle.Restore(keepT);
            }
            keepS = Dim(Ent(0.2f, 0.3f));
            DrawCollapseAll(Ui.R(w - 36f, colTop - 1f, 26f, 22f));
            NocturneStyle.Restore(keepS);
            area = Ui.R(cxL, colTop + 42f, w - cxL - 16f, h - colTop - 42f - FooterH);
        }
        if (NocturneStyle.Painting)
        {
            if (_scroll != _scrollSeen)
                _scrollGoal = _scroll;
            _scrollGoal = Ui.Clamp(_scrollGoal + _wheel, 0f, _maxScroll);
            _wheel = 0f;
            if (_scrollPending != 0f)
            {
                _scroll = Ui.Clamp(_scroll + _scrollPending, 0f, _maxScroll);
                _scrollGoal = _scroll;
                _scrollPending = 0f;
            }
            else if (_scroll != _scrollGoal)
            {
                _scroll = Ui.Lerp(_scroll, _scrollGoal, 1f - Ui.Exp(-18f * NocturneStyle.Dt));
                if (Ui.Abs(_scroll - _scrollGoal) < 0.4f)
                    _scroll = _scrollGoal;
            }
            _scroll = Ui.Clamp(_scroll, 0f, _maxScroll);
            _scrollSeen = _scroll;
        }
        Event se = NocturneStyle.Ev;
        Rect wheelHit = _compact ? Ui.R(0f, 0f, w, h) : area;
        if (se != null && NocturneStyle.Is(EventType.ScrollWheel) && Ui.In(wheelHit, NocturneStyle.Mouse))
        {
            _wheel += se.delta.y * 24f;
            se.Use();
        }

        if (se != null)
        {
            if (NocturneStyle.Is(EventType.MouseDown))
            {
                _scrollGrab = Ui.In(area, NocturneStyle.Mouse);
                _scrollLastY = NocturneStyle.Mouse.y;
                _scrollMoved = false;
            }
            else if (NocturneStyle.Is(EventType.MouseDrag) && _scrollGrab && _slider == 0 && _sliderEntry == null)
            {
                float dy = NocturneStyle.Mouse.y - _scrollLastY;
                _scrollLastY = NocturneStyle.Mouse.y;
                if (!_scrollMoved && Ui.Abs(dy) > 6f)
                    _scrollMoved = true;
                if (_scrollMoved)
                {
                    _scrollPending -= dy;
                    se.Use();
                }
            }
            else if (NocturneStyle.Is(EventType.MouseUp))
            {
                if (_scrollGrab && _scrollMoved)
                    se.Use();
                _scrollGrab = false;
                _scrollMoved = false;
            }
        }

        _subPinned = false;
        string[] pinned = PinnedSubs();
        if (pinned != null)
        {
            float py = area.m_YMin + 2f;
            Color keepB = Dim(Ent(0.18f, 0.32f));
            SubBar(area.m_XMin + 4f, ref py, area.m_Width - 20f, pinned);
            NocturneStyle.Restore(keepB);
            float barH = py - area.m_YMin;
            area = Ui.R(area.m_XMin, area.m_YMin + barH, area.m_Width, area.m_Height - barH);
            _subPinned = true;
        }

        _cascade = CascadeOff;
        if (_tabAnimAt >= 0f)
        {
            float age = NocturneStyle.Now - _tabAnimAt - _tabLag;
            if (age >= CascadeLen || NocturneStyle.Lite)
                _tabAnimAt = -1f;
            else
                _cascade = age;
        }

        Color cPrev = NocturneStyle.Tint;
        _baseTint = cPrev;
        _cardIdx = 0;
        GUI.BeginGroup(area);
        NocturneStyle.Sync();
        _inScroll = true;
        NocturneStyle.ClipH = area.m_Height;
        _areaX = area.m_XMin;
        _areaY = area.m_YMin;
        float x = 4f;
        float cx = x;
        float cw = area.m_Width - 20f;
        float startY = 6f - _scroll;
        float cy = startY;
        _viewH = area.m_Height;
        var localArea = Ui.R(0f, 0f, area.m_Width, area.m_Height);
        _cardGrp = -1;
        LayBegin(cx, cy, cw, string.IsNullOrEmpty(_search) && _tab != FavTab ? ColsFor(cw) : 1);
        if (!string.IsNullOrEmpty(_search))
            DrawSearch(cx, ref cy, cw);
        else if (_tab == FavTab)
            DrawFavorites(cx, ref cy, cw);
        else
            switch (_tab)
            {
                case 0:
                    DrawHome(cx, ref cy, cw);
                    break;
                case 1:
                    DrawQoL(cx, ref cy, cw);
                    break;
                case 2:
                    DrawLobbyTab(cx, ref cy, cw);
                    break;
                case 3:
                    DrawVisual(cx, ref cy, cw);
                    break;
                case 4:
                    DrawPlayers(cx, ref cy, cw);
                    break;
                case 5:
                    {
                        DrawCheats(cx, ref cy, cw);
                    }                    break;
                case 6:
                    DrawGuard(cx, ref cy, cw);
                    break;
                case 7:
                    DrawNet(cx, ref cy, cw);
                    break;
                case 8:
                    DrawHostTab(cx, ref cy, cw);
                    break;
                case SettingsTab:
                    DrawSettings(cx, ref cy, cw);
                    break;
                default:
                    DrawEmpty(localArea, NocturneIcon.Star, NocturneText.T("Раздел в разработке", "Section in progress"));
                    break;
            }
        if (_layCols > 1)
            cy = LayBottom();
        _layCols = 1;

        _inScroll = false;
        NocturneStyle.ClipH = -1f;
        GUI.EndGroup();
        NocturneStyle.Sync();
        NocturneStyle.Tint = cPrev;

        float contentH = cy - startY;
        float maxScroll = Ui.Max(0f, contentH - (area.m_Height - 12f));
        _maxScroll = maxScroll;

        if (maxScroll > 1f)
        {
            float trackH = area.m_Height - 8f;
            float thumbH = Ui.Max(28f, trackH * (area.m_Height / Ui.Max(contentH, 1f)));
            float thumbY = area.m_YMin + 4f + (trackH - thumbH) * (_scroll / maxScroll);
            NocturneStyle.FillRounded(Ui.R(Ui.Right(area) - 5f, area.m_YMin + 4f, 3f, trackH), Pane.A(Ui.White, 0.05f), 1);
            NocturneStyle.FillRounded(Ui.R(Ui.Right(area) - 5f, thumbY, 3f, thumbH), Pane.A(p.Accent, 0.55f), 1);
        }

        Skin.Grip(w, h, Pane.A(p.Muted, 0.5f));
    }

    private Rect Card(float x, ref float y, float w, string title, float bodyH, bool wide = false, int count = -1)
    {
        NocturnePalette p = NocturneStyle.Current;
        const float head = 28f;
        _curCard = CardKey(title);

        if (string.IsNullOrEmpty(_search) && _tab != FavTab)
            NocturneSearchIndex.Note(_tab, _cardGrp, title);

        if (_cardGrp >= 0 && _cardGrp != _subTab[_tab])
            return Ui.R(-20000f, -20000f, w - 20f, bodyH);

        int col = 0;
        if (_layCols > 1)
        {
            if (wide)
            {
                y = LayBottom();
                x = _layX;
                w = _layW;
            }
            else
            {
                col = LayPick();
                y = _layY[col];
                w = LayColW();
                x = _layX + col * (w + LayGap);
            }
        }

        if (_pendJumpTab == _tab && _pendJumpTitle == title)
        {
            _scroll = Ui.Clamp((y + _scroll) - 6f, 0f, _maxScroll);
            _flashKey = _curCard;
            _flashUntil = NocturneStyle.Now + 1.6f;
            _pendJumpTab = -1;
            _pendJumpTitle = null;
        }

        _knownCards.Add(title);
        _cardCollapsed.TryGetValue(title, out bool collapsed);
        float shownBody = collapsed ? 0f : bodyH;
        float rise = 0f;
        if (_cascade > CascadeOff)
        {
            float e = SmoothSat((_cascade - Ui.Min(_cardIdx, 6) * 0.035f) / 0.24f);
            rise = Ui.Round((1f - e) * 12f);
            NocturneStyle.Tint = Ui.C(_baseTint.r, _baseTint.g, _baseTint.b, _baseTint.a * e);
            _cardIdx++;
        }
        var card = Ui.R(x, y + rise, w, head + shownBody + 6f);

        Event ce = NocturneStyle.Ev;
        var headRect = Ui.R(card.m_XMin, card.m_YMin, card.m_Width, head);
        if (ce != null && NocturneStyle.Is(EventType.MouseDown) && ce.button == 0 && Ui.In(headRect, NocturneStyle.Mouse))
        {
            collapsed = !collapsed;
            _cardCollapsed[title] = collapsed;
            ce.Use();
        }
        else if (ce != null && NocturneStyle.Is(EventType.MouseDown) && ce.button == 1 && Ui.In(headRect, NocturneStyle.Mouse))
        {
            FavCard(CardKey(title));
            ce.Use();
        }

        if (!Cull(y, card.m_Height))
        {
            bool hover = Ui.In(headRect, M);
            if (hover)
                NocturneStyle.FillRounded(headRect, Pane.A(Ui.White, 0.05f), 8);
            if (NocturneStyle.Lite)
                NocturneStyle.Fill(Ui.R(card.m_XMin + 4f, card.m_YMin + head - 1f, card.m_Width - 8f, 1f), Pane.A(Ui.White, 0.07f));
            else
                Skin.Grad(Ui.R(card.m_XMin + 6f, card.m_YMin + head / 2f - 2f, 14f, 4f), 2);
            Lab(Ui.R(card.m_XMin + (NocturneStyle.Lite ? 16f : 26f), card.m_YMin, card.m_Width - 54f, head), count >= 0 ? CountTitle(title, count) : Up(title), _cardTitle);
            Lab(Ui.R(Ui.Right(card) - 22f, card.m_YMin, 18f, head), collapsed ? "▸" : "▾", _centerMuted);
            if (_flashKey != null && _curCard == _flashKey)
            {
                float now = NocturneStyle.Now;
                if (now < _flashUntil)
                    NocturneStyle.StrokeRounded(card, Pane.A(p.Accent, 0.7f * Ui.Clamp01((_flashUntil - now) / 1.6f)), 10, 2);
                else
                    _flashKey = null;
            }
        }

        y += card.m_Height + 8f;
        if (_layCols > 1)
        {
            if (wide)
                for (int i = 0; i < _layCols; i++)
                    _layY[i] = y;
            else
                _layY[col] = y;
        }

        return collapsed
            ? Ui.R(-20000f, -20000f, card.m_Width - 20f, bodyH)
            : Ui.R(card.m_XMin + 10f, card.m_YMin + head + 2f, card.m_Width - 20f, bodyH);
    }

    private void Build()
    {
        int ti = NocturneConfig.ThemeIndex.Value;
        if (_built && ti == _themeBuilt)
            return;
        _built = true;
        _themeBuilt = ti;
        NocturnePalette p = NocturneStyle.Current;

        _invisible = new GUIStyle();
        _tcs.Clear();
        _fontMode = 0;
        if (_gradient != null && _gradient.normal.background != null)
            UnityEngine.Object.Destroy(_gradient.normal.background);

        _gradient = NocturneStyle.BuildGradient((int)FullH, Rgb(31, 32, 36), Rgb(16, 17, 20), 16);

        _brand = Label(p.Text, 19, FontStyle.Bold, TextAnchor.MiddleLeft);
        _verPill = Label(p.Accent, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
        _secTitle = Label(p.Text, 22, FontStyle.Bold, TextAnchor.MiddleLeft);
        _secTitle.wordWrap = false;
        _secTitle.clipping = TextClipping.Clip;
        _subTitle = Label(Pane.A(p.Text, 0.6f), 12, FontStyle.Normal, TextAnchor.MiddleLeft);
        _subTitle.wordWrap = false;
        _subTitle.clipping = TextClipping.Clip;
        _railGroup = Label(Pane.A(p.Text, 0.5f), 11, FontStyle.Bold, TextAnchor.MiddleLeft);
        _railLabel = Label(p.Text, 15, FontStyle.Normal, TextAnchor.MiddleLeft);
        _railOn = Label(p.Text, 15, FontStyle.Bold, TextAnchor.MiddleLeft);
        _favStar = Label(p.Accent, 11, FontStyle.Bold, TextAnchor.MiddleCenter);
        _cardTitle = Label(Pane.A(p.Text, 0.82f), 11, FontStyle.Bold, TextAnchor.MiddleLeft);
        _rowLabel = Label(p.Text, 15, FontStyle.Normal, TextAnchor.MiddleLeft);
        _rowLabel.wordWrap = false;
        _rowLabel.clipping = TextClipping.Clip;
        _wrapLabel = Label(p.Text, 15, FontStyle.Normal, TextAnchor.MiddleLeft);
        _wrapLabel.wordWrap = true;
        _value = Label(p.Accent, 13, FontStyle.Bold, TextAnchor.MiddleRight);
        _value.wordWrap = false;
        _value.clipping = TextClipping.Clip;
        _valueC = Label(p.Accent, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
        _valueC.wordWrap = false;
        _valueC.clipping = TextClipping.Clip;
        _valueClip = Label(p.Accent, 13, FontStyle.Bold, TextAnchor.MiddleLeft);
        _valueClip.wordWrap = false;
        _valueClip.clipping = TextClipping.Clip;
        _muted = Label(p.Muted, 13, FontStyle.Normal, TextAnchor.MiddleLeft);
        _mutedClip = Label(p.Muted, 13, FontStyle.Normal, TextAnchor.MiddleLeft);
        _mutedClip.wordWrap = false;
        _mutedClip.clipping = TextClipping.Clip;
        _searchHint = Label(p.Muted, 13, FontStyle.Normal, TextAnchor.MiddleLeft);
        _searchHint.wordWrap = false;
        _searchHint.clipping = TextClipping.Clip;
        _searchText = Label(p.Text, 15, FontStyle.Normal, TextAnchor.MiddleLeft);
        _searchText.wordWrap = false;
        _searchText.clipping = TextClipping.Clip;
        _btnLabel = Label(p.Accent, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
        _centerMuted = Label(Pane.A(p.Muted, 0.8f), 14, FontStyle.Normal, TextAnchor.MiddleCenter);
        _arrow = Label(p.Accent, 15, FontStyle.Bold, TextAnchor.MiddleCenter);
        _smallBtn = Label(Ui.White, 11, FontStyle.Bold, TextAnchor.MiddleCenter);
        _cardVal = Label(p.Accent, 12, FontStyle.Bold, TextAnchor.MiddleRight);
        _cardVal.wordWrap = false;
        _cardVal.clipping = TextClipping.Clip;
        _cardValClip = Label(p.Accent, 12, FontStyle.Bold, TextAnchor.MiddleLeft);
        _cardValClip.wordWrap = false;
        _cardValClip.clipping = TextClipping.Clip;
        _tabOn = Label(Rgb(26, 11, 20), 10, FontStyle.Bold, TextAnchor.MiddleCenter);
        _tabOn.wordWrap = false;
        _tabOff = Label(p.Muted, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
        _tabOff.wordWrap = false;
        _rowName = Label(p.Text, 14, FontStyle.Normal, TextAnchor.MiddleLeft);
        _rowName.wordWrap = false;
        _rowName.clipping = TextClipping.Clip;
        _rowSel = Label(Ui.White, 14, FontStyle.Bold, TextAnchor.MiddleLeft);
        _rowSel.wordWrap = false;
        _rowSel.clipping = TextClipping.Clip;
        _rowInfo = Label(p.Muted, 13, FontStyle.Normal, TextAnchor.MiddleLeft);
        _rowInfo.wordWrap = false;
        _rowInfo.clipping = TextClipping.Clip;
        _keyBadge = Label(p.Text, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
        _star = Label(p.Accent, 17, FontStyle.Normal, TextAnchor.MiddleCenter);

        _flat.Clear();
        _flat.Add(_verPill);
        _flat.Add(_btnLabel);
        _flat.Add(_centerMuted);
        _flat.Add(_arrow);
        _flat.Add(_smallBtn);
        _flat.Add(_searchHint);
        _flat.Add(_searchText);
        _flat.Add(_valueC);
        _flat.Add(_tabOn);
        _flat.Add(_tabOff);
        _flat.Add(_keyBadge);
    }
}
