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
    private void RecentLoad()
    {
        if (_recentLoaded)
            return;
        _recentLoaded = true;

        string csv = NocturneConfig.RecentFeatures != null ? NocturneConfig.RecentFeatures.Value : "";
        if (string.IsNullOrEmpty(csv))
            return;

        foreach (string raw in csv.Split(';'))
        {
            string k = raw.Trim();
            if (k.Length > 0 && !_recent.Contains(k))
                _recent.Add(k);
        }
    }

    private void RecentTouch(string key)
    {
        if (string.IsNullOrEmpty(key))
            return;

        RecentLoad();
        _recent.Remove(key);
        _recent.Insert(0, key);
        while (_recent.Count > RecentMax)
            _recent.RemoveAt(_recent.Count - 1);

        if (NocturneConfig.RecentFeatures != null)
            NocturneConfig.RecentFeatures.Value = string.Join(";", _recent.ToArray());
    }

    private static void FavToggle(string key)
    {
        bool on = NocturneFavs.Toggle(key);
        NocturneToast.Push(NocturneText.T("Избранное", "Favorites"),
            on ? NocturneText.T("В избранном и в радиале", "Added to favorites and radial") : NocturneText.T("Убрано из избранного", "Removed from favorites"),
            1.6f, on ? NocturneNotifyKind.Success : NocturneNotifyKind.Info);
    }

    private void FavLang()
    {
        bool ru = NocturneText.IsRussian;
        if (ru == _favRu)
            return;

        _favRu = ru;
        _favReg.Clear();
        _favHydrated = false;
        _searchDone = null;
    }

    private void FavHydrate()
    {
        FavLang();
        int revision = NocturneSearchIndex.Revision;
        if (_favHydrated && _favRevision == revision)
            return;
        _favHydrated = true;
        _favRevision = revision;

        foreach (SearchFeat f in NocturneSearchIndex.Feats)
        {
            if (_favReg.ContainsKey(f.Key))
                continue;
            FavItem it = FavBuild(f);
            if (it != null)
                _favReg[f.Key] = it;
        }
    }

    [HideFromIl2Cpp]
    private FavItem FavBuild(SearchFeat f)
    {
        int cut = f.Key.IndexOf('/');
        if (cut <= 0)
            return null;

        string sec = f.Key.Substring(0, cut);
        string key = f.Key.Substring(cut + 1);
        var it = new FavItem
        {
            Kind = (FavKind)f.Kind,
            Label = f.Label,
            Min = f.Min,
            Max = f.Max,
            Fmt = f.Fmt,
            Vals = f.Vals,
            Disp = f.Disp,
        };
        switch (it.Kind)
        {
            case FavKind.Bool:
                it.B = NocturneConfig.Find<bool>(sec, key);
                break;
            case FavKind.Float:
                it.F = NocturneConfig.Find<float>(sec, key);
                break;
            case FavKind.Int:
                it.I = NocturneConfig.Find<int>(sec, key);
                break;
            case FavKind.Cycle:
                if (f.Vals != null && f.Disp != null && f.Vals.Length == f.Disp.Length)
                    it.S = NocturneConfig.Find<string>(sec, key);
                break;
            case FavKind.Key:
                it.K = NocturneConfig.Find<KeyCode>(sec, key);
                break;
        }

        bool found = it.B != null || it.F != null || it.I != null || it.S != null || it.K != null;
        return found ? it : null;
    }

    private void FavSync()
    {
        FavLang();
        foreach (KeyValuePair<string, FavItem> kv in _favReg)
        {
            FavItem it = kv.Value;
            if (!it.Live)
                continue;

            it.Live = false;
            NocturneSearchIndex.NoteFeat(kv.Key, (int)it.Kind, it.Label, it.Min, it.Max, it.Fmt, it.Vals, it.Disp);
        }
    }

    private static string FavKey(ConfigEntryBase e)
    {
        if (e == null)
            return null;
        if (_favKeys.TryGetValue(e, out string k))
            return k;

        k = e.Definition.Section + "/" + e.Definition.Key;
        _favKeys[e] = k;
        return k;
    }

    [HideFromIl2Cpp]
    private FavItem FavReg(string key, FavKind kind)
    {
        if (key == null)
            return null;
        if (!_favReg.TryGetValue(key, out FavItem it))
        {
            it = new FavItem();
            _favReg[key] = it;
        }
        it.Kind = kind;
        it.Live = true;
        if (_curCard != null && !ReferenceEquals(it.LastCard, _curCard))
        {
            it.LastCard = _curCard;
            it.Cards.Add(_curCard);
        }
        return it;
    }

    private void FavCard(string cardKey)
    {
        if (string.IsNullOrEmpty(cardKey))
            return;
        FavLoad();
        var keys = new List<string>();
        foreach (var kv in _favReg)
            if (kv.Value.Cards.Contains(cardKey))
                keys.Add(kv.Key);
        if (keys.Count == 0)
            return;

        bool allFav = true;
        for (int i = 0; i < keys.Count; i++)
            if (!_favSet.Contains(keys[i]))
            {
                allFav = false;
                break;
            }
        if (allFav)
        {
            for (int i = 0; i < keys.Count; i++)
                if (_favSet.Remove(keys[i]))
                    _favOrder.Remove(keys[i]);
            NocturneToast.Push(NocturneText.T("Избранное", "Favorites"), NocturneText.T("Карточка убрана", "Card removed"), 1.8f, NocturneNotifyKind.Info);
        }
        else
        {
            for (int i = 0; i < keys.Count; i++)
                if (_favSet.Add(keys[i]))
                    _favOrder.Add(keys[i]);
            NocturneToast.Push(NocturneText.T("Избранное", "Favorites"), NocturneText.T("Карточка в избранном", "Card added"), 1.8f, NocturneNotifyKind.Success);
        }
        FavSave();
    }

    private void FavRow(Rect r, string key)
    {
        if (key == null)
            return;
        FavLoad();
        Event e = NocturneStyle.Ev;
        Vector2 mouse = NocturneStyle.Mouse;
        var star = Ui.R(r.m_XMin - 8f, r.m_YMin, 20f, r.m_Height);
        if (e != null && NocturneStyle.Is(EventType.MouseDown)
            && ((e.button == 0 && Ui.In(star, mouse)) || (e.button == 1 && Ui.In(r, mouse))))
        {
            e.Use();
            FavToggle(key);
        }
        if (NocturneStyle.Lite)
            return;
        if (_favSet.Contains(key))
            Lab(star, "★", _favStar);
        else if (Ui.In(r, mouse) || Ui.In(star, mouse))
        {
            Tc(_star, Pane.A(NocturneStyle.Current.Muted, 0.6f));
            Lab(star, "☆", _star);
        }
    }

    private void DrawRecent(float x, ref float y, float w)
    {
        RecentLoad();
        if (_recent.Count == 0)
            return;

        int shown = 0;
        for (int i = 0; i < _recent.Count; i++)
        {
            string key = _recent[i];
            if (_favSet.Contains(key) || !_favReg.TryGetValue(key, out FavItem it) || it.Label == null)
                continue;

            if (shown == 0)
                Sub(x, ref y, w, NocturneText.T("Недавние", "Recent"));
            shown++;
            FeatureRow(x, ref y, w, it);
        }
    }

    private void DrawFavorites(float x, ref float y, float w)
    {
        FavLoad();
        FavHydrate();
        Lab(Ui.R(x + 2f, y, w - 4f, 22f),
            NocturneText.T("★ слева от строки или ПКМ — добавить/убрать. Включаемые функции попадают в радиал.", "★ left of a row or right-click adds/removes. Toggles also show in the radial."), _muted);
        y += 28f;

        if (_favOrder.Count == 0)
        {
            Lab(Ui.R(x + 2f, y, w - 4f, 24f), NocturneText.T("Пусто.", "Empty."), _muted);
            y += 26f;
            DrawRecent(x, ref y, w);
            return;
        }

        int missing = 0;
        for (int i = 0; i < _favOrder.Count; i++)
        {
            if (!_favReg.TryGetValue(_favOrder[i], out FavItem it))
            {
                missing++;
                continue;
            }
            switch (it.Kind)
            {
                case FavKind.Bool:
                    Toggle(x, ref y, w, it.Label, it.B);
                    break;
                case FavKind.Float:
                    Slider(x, ref y, w, it.Label, it.F, it.Min, it.Max, it.Fmt);
                    break;
                case FavKind.Int:
                    SliderInt(x, ref y, w, it.Label, it.I, (int)it.Min, (int)it.Max);
                    break;
                case FavKind.Cycle:
                    ActionCycle(x, ref y, w, it.Label, it.S, it.Vals, it.Disp);
                    break;
                case FavKind.Key:
                    KeyRow(x, ref y, w, it.Label, it.K);
                    break;
            }
        }
        if (missing > 0)
        {
            if (_favMissing.Stale(missing))
                _favMissing.Text = NocturneText.T($"Ещё {missing} — откройте их разделы, чтобы подгрузить.", $"{missing} more: open their tabs to load.");
            Lab(Ui.R(x + 2f, y, w - 4f, 22f), _favMissing.Text, _muted);
            y += 24f;
        }

        DrawRecent(x, ref y, w);
    }

    private string CardKey(string title)
    {
        if (_cardKeyTab != _tab)
        {
            _cardKeyTab = _tab;
            _cardKeys.Clear();
        }
        if (!_cardKeys.TryGetValue(title, out string k))
        {
            k = _tab + "/" + title;
            _cardKeys[title] = k;
        }
        return k;
    }

    private void DrawSearchBar(Rect r)
    {
        string prev = _search;
        _search = CustomText(r, _search ?? "", "nocturneSearch", 24, _searchText, 30f);
        if (_search != prev)
        {
            _scroll = 0f;
            _scrollPending = 0f;
        }
        NocturneIcons.Draw(NocturneIcon.Search, Ui.R(r.m_XMin + 10f, r.m_YMin + (r.m_Height - 14f) * 0.5f, 14f, 14f), Pane.A(NocturneStyle.Current.Text, 0.55f));
        if (string.IsNullOrEmpty(_search) && _textFocus != "nocturneSearch")
            Lab(Ui.R(r.m_XMin + 30f, r.m_YMin, r.m_Width - 38f, r.m_Height), NocturneText.T("Поиск фич…", "Search features…"), _searchHint);
        if (!string.IsNullOrEmpty(_search))
        {
            var clr = Ui.R(Ui.Right(r) - 24f, r.m_YMin, 22f, r.m_Height);
            if (Btn(clr))
            {
                _search = "";
                _textFocus = null;
            }
            Lab(clr, "×", _star);
        }
    }

    private void DrawCollapseAll(Rect r)
    {
        if (_knownCards.Count == 0)
            return;
        float cnow = NocturneStyle.Now;
        if (cnow - _collapseAt > 0.25f)
        {
            _collapseAt = cnow;
            int col = 0;
            foreach (string t in _knownCards)
                if (_cardCollapsed.TryGetValue(t, out bool c) && c)
                    col++;
            _collapseMost = col * 2 >= _knownCards.Count;
        }
        bool mostCollapsed = _collapseMost;

        bool clicked;
        if (NocturneStyle.Lite)
            clicked = GUI.Button(r, mostCollapsed ? "+" : "−");
        else
            clicked = WindowButton(r, mostCollapsed ? NocturneIcon.Expand : NocturneIcon.Collapse, NocturneStyle.Current);
        if (clicked)
        {
            bool target = !mostCollapsed;
            foreach (string t in _knownCards)
                _cardCollapsed[t] = target;
            _collapseAt = -9f;
        }
    }

    private void DrawSearch(float x, ref float y, float w)
    {
        FavHydrate();
        int revision = NocturneSearchIndex.Revision;
        if (_search != _searchDone || _searchRevision != revision)
        {
            _searchDone = _search;
            _searchRevision = revision;
            string q = _search.Trim().ToLowerInvariant();
            _searchHits.Clear();
            foreach (QuickItem it in NocturneQuick.Items)
                if (it.Ru.ToLowerInvariant().Contains(q) || it.En.ToLowerInvariant().Contains(q))
                    _searchHits.Add(it);
            _searchCards.Clear();
            NocturneSearchIndex.Collect(q, _searchCards);

            _searchFeat.Clear();
            foreach (KeyValuePair<string, FavItem> kv in _favReg)
            {
                FavItem f = kv.Value;
                if (f.Label != null && f.Label.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    _searchFeat.Add(f);
            }
            _searchFeat.Sort((a, b2) => string.CompareOrdinal(a.Label, b2.Label));
        }

        int n = _searchHits.Count;
        int m = _searchCards.Count;
        int k = _searchFeat.Count;

        float featuresHeight = k > 0 ? 6f : 30f;
        for (int i = 0; i < k; i++)
            featuresHeight += FeatureHeight(_searchFeat[i]);

        Rect bf = Card(x, ref y, w, NocturneText.T("Все фичи", "All features"), featuresHeight, false, k);
        if (!Hid(bf))
        {
            float byf = bf.m_YMin;
            if (k == 0)
                Lab(Ui.R(bf.m_XMin + 2f, byf, bf.m_Width - 2f, 24f),
                    NocturneText.T("Ничего не найдено.", "Nothing found."), _muted);
            else
                for (int i = 0; i < k; i++)
                    FeatureRow(bf.m_XMin, ref byf, bf.m_Width, _searchFeat[i]);
        }

        Rect b = Card(x, ref y, w, NocturneText.T("Быстрые", "Quick"), n > 0 ? n * RowH + 6f : 30f, false, n);
        if (!Hid(b))
        {
            float by = b.m_YMin;
            if (n == 0)
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Ничего не найдено.", "Nothing found."), _muted);
            else
                for (int i = 0; i < n; i++)
                    QuickRow(b.m_XMin, ref by, b.m_Width, _searchHits[i]);
        }

        Rect b2 = Card(x, ref y, w, NocturneText.T("Разделы", "Sections"), m > 0 ? m * RowH + 6f : 30f, false, m);
        if (!Hid(b2))
        {
            float by2 = b2.m_YMin;
            if (m == 0)
                Lab(Ui.R(b2.m_XMin + 2f, by2, b2.m_Width - 2f, 24f), NocturneText.T("Ничего не найдено.", "Nothing found."), _muted);
            else
                for (int i = 0; i < m; i++)
                    SearchCardRow(b2.m_XMin, ref by2, b2.m_Width, _searchCards[i]);
        }
    }

    [HideFromIl2Cpp]
    private static float FeatureHeight(FavItem it)
    {
        return (it.Kind == FavKind.Float && it.F != null) || (it.Kind == FavKind.Int && it.I != null)
            ? SliderHeight
            : RowH;
    }

    [HideFromIl2Cpp]
    private void FeatureRow(float x, ref float y, float w, FavItem it)
    {
        switch (it.Kind)
        {
            case FavKind.Bool:
                Toggle(x, ref y, w, it.Label, it.B);
                break;
            case FavKind.Float:
                Slider(x, ref y, w, it.Label, it.F, it.Min, it.Max, it.Fmt);
                break;
            case FavKind.Int:
                SliderInt(x, ref y, w, it.Label, it.I, (int)it.Min, (int)it.Max);
                break;
            case FavKind.Cycle:
                ActionCycle(x, ref y, w, it.Label, it.S, it.Vals, it.Disp);
                break;
            case FavKind.Key:
                KeyRow(x, ref y, w, it.Label, it.K);
                break;
            default:
                y += RowH;
                break;
        }
    }

    [HideFromIl2Cpp]
    private void SearchCardRow(float x, ref float y, float w, SearchCard c)
    {
        if (Cull(y, RowH))
        {
            y += RowH;
            return;
        }
        var r = Ui.R(x, y, w, RowH - 2f);
        HoverFill(r);
        Lab(Ui.R(r.m_XMin + 10f, r.m_YMin, r.m_Width - 190f, r.m_Height), c.Title, _rowName);
        Lab(Ui.R(Ui.Right(r) - 178f, r.m_YMin, 82f, r.m_Height), TabName(c.Tab), _muted);
        if (SmallButton(Ui.R(Ui.Right(r) - 92f, r.m_YMin + 3f, 88f, 24f), NocturneText.T("ПЕРЕЙТИ", "GO"), NocturneStyle.Current.Accent))
            JumpTo(c);
        y += RowH;
    }

    private static string TabName(int tab)
    {
        if (tab == FavTab)
            return NocturneText.T("Избранное", "Favorites");
        if (tab >= 0 && tab < Tabs.Length)
            return Tabs[tab].Name;
        return NocturneText.T("Настройки", "Settings");
    }

    [HideFromIl2Cpp]
    private void JumpTo(SearchCard c)
    {
        _search = "";
        _searchDone = _search;
        _textFocus = null;
        _searchHits.Clear();
        _searchCards.Clear();
        _searchFeat.Clear();
        if (_tab != c.Tab)
        {
            _tabAnimAt = Time.unscaledTime;
            _tabLag = 0f;
            _tab = c.Tab;
        }
        if (c.Grp >= 0 && c.Tab >= 0 && c.Tab < _subTab.Length)
            _subTab[c.Tab] = c.Grp;
        _scroll = 0f;
        _scrollPending = 0f;
        _pendJumpTab = c.Tab;
        _pendJumpTitle = c.Title;
    }

    [HideFromIl2Cpp]
    private void QuickRow(float x, ref float y, float w, QuickItem it)
    {
        if (Cull(y, RowH))
        {
            y += RowH;
            return;
        }
        var r = Ui.R(x, y, w, RowH - 2f);
        HoverFill(r);
        string fk = it.Key;
        bool fav = NocturneFavs.Contains(fk);
        var star = Ui.R(r.m_XMin + 6f, r.m_YMin, 26f, r.m_Height);
        if (Btn(star))
        {
            FavItem fit = FavReg(fk, FavKind.Bool);
            fit.Label = it.Label;
            fit.B = it.Cfg;
            FavToggle(fk);
        }
        if (NocturneStyle.Painting)
        {
            Tc(_star, fav ? NocturneStyle.Current.Accent : Pane.A(NocturneStyle.Current.Muted, 0.7f));
            Lab(star, fav ? "★" : "☆", _star);
            Lab(Ui.R(r.m_XMin + 36f, r.m_YMin, r.m_Width - 92f, r.m_Height), it.Label, _rowLabel);
        }
        var pill = Ui.R(Ui.Right(r) - 50f, r.m_YMin + (r.m_Height - 24f) / 2f, 46f, 24f);
        if (Btn(pill))
            it.Cfg.Value = !it.Cfg.Value;
        DrawPill(pill, it.Cfg.Value, it.Cfg);
        y += RowH;
    }

    [HideFromIl2Cpp]
    private bool CycleRow(float x, ref float y, float w, string label, string valueText)
    {
        if (Cull(y, RowH))
        {
            y += RowH;
            return false;
        }
        if (NocturneStyle.Lite)
        {
            bool lc = GUI.Button(Ui.R(x + 4f, y, w - 8f, RowH - 4f), label + ":  " + valueText);
            y += RowH;
            return lc;
        }
        var r = Ui.R(x, y, w, RowH - 4f);
        HoverFill(r);
        bool clicked = Btn(r);
        if (NocturneStyle.Painting)
        {
            Lab(Ui.R(r.m_XMin + 12f, r.m_YMin, r.m_Width * 0.45f, r.m_Height), label, _rowLabel);
            ValueChip(Ui.Right(r) - 24f, r.m_YMin + 4f, 22f, valueText, 150f);
            Lab(Ui.R(Ui.Right(r) - 22f, r.m_YMin, 18f, r.m_Height), "▸", _centerMuted);
        }
        y += RowH;
        Skin.Hair(x, y - 2f, w);
        return clicked;
    }
}
