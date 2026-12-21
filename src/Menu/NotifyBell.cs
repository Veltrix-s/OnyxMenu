using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nocturne;

internal static class NotifyBell
{
    private static readonly PaneScroll Scroll = new PaneScroll();
    private static readonly GUIContent BadgeText = new GUIContent();
    private static readonly GUIContent FlashBox = new GUIContent();

    private static GUIStyle _clock;
    private static GUIStyle _head;
    private static GUIStyle _title;
    private static GUIStyle _detail;
    private static GUIStyle _badge;
    private static GUIStyle _chip;
    private static GUIStyle _empty;
    private static GUIStyle _hint;

    private static float _sc = -1f;
    private static float _open;
    private static float _press = -1f;
    private static float _pulse;
    private static float _flashAt = -99f;
    private static string _flash;
    private static string _count;
    private static int _countVer = -1;
    private static int _seenUnread = -1;
    private static string _badgeCache;
    private static float _flashW = -1f;
    private static float _textW = -1f;
    private static float _titleW;
    private static float _detailW;

    internal static void Draw()
    {
        bool lobby = LobbyBehaviour.Instance != null;
        bool match = !lobby && ShipStatus.Instance != null && PlayerControl.LocalPlayer != null;
        bool busy = MeetingHud.Instance != null || ExileController.Instance != null || IntroCutscene.Instance != null || Patches.EndScreen.Live != null;
        bool live = NocturneConfig.BellButton.Value && (lobby || match) && !busy && !NocturneMenu.Opened && !NocturneMenu.Rebinding;
        if (!live)
        {
            if (NotifyLog.Open)
            {
                NotifyLog.Open = false;
                _open = 0f;
            }

            return;
        }

        float rs = Ui.Clamp(Screen.height / 1080f, 0.85f, 2.2f);
        float sc = rs * Ui.Clamp(NocturneConfig.HudScale.Value, 0.6f, 2f);
        if (Ui.Abs(sc - _sc) > 0.004f)
            Restyle(sc);

        float sh = Screen.height;
        float margin = 16f * rs;
        float size = 60f * sc;
        Rect bell = Ui.R(margin, sh - margin - size, size, size);

        bool want = NotifyLog.Open;
        if (NocturneStyle.Painting)
            _open = Ui.MoveTowards(_open, want ? 1f : 0f, NocturneStyle.Dt * (want ? 10f : 13f));
        else if (!want)
            _open = 0f;

        if (NocturneStyle.Painting)
        {
            _pulse = Ui.Max(0f, _pulse - NocturneStyle.Dt * 2.6f);
            int unread = NotifyLog.Unread;
            if (_seenUnread < 0)
                _seenUnread = unread;
            else if (unread > _seenUnread)
            {
                _seenUnread = unread;
                _pulse = 1f;
            }
            else
                _seenUnread = unread;
        }

        Event e = Event.current;
        if (_open > 0.001f)
            Panel(bell, rs, sc, e);

        Button(bell, sc);
    }

    private static void Button(Rect r, float sc)
    {
        NocturnePalette p = NocturneStyle.Current;
        bool hot = Ui.In(r, NocturneStyle.Mouse);
        float press = 0f;
        if (_press >= 0f)
        {
            press = 1f - Ui.Clamp01((Time.unscaledTime - _press) / 0.18f);
            if (press <= 0f)
                _press = -1f;
        }

        Patches.MouseShield.Cover(r);

        int radius = (int)(15f * sc + 0.5f);
        int unread = NotifyLog.Unread;
        bool on = NotifyLog.Open;

        NocturneStyle.FillRounded(Ui.R(r.m_XMin + 2f, r.m_YMin + 3f, r.m_Width, r.m_Height), Ui.C(0f, 0f, 0f, 0.30f), radius);
        if (NocturneStyle.Lite)
            NocturneStyle.Fill(r, Ui.C(0.06f, 0.06f, 0.07f, 0.94f));
        else
        {
            Skin.Glass(r, radius);
            NocturneStyle.FillRounded(Ui.R(r.m_XMin, r.m_YMin, r.m_Width, r.m_Height * 0.5f), Ui.C(1f, 1f, 1f, 0.04f), radius);
        }

        float glow = (on ? 0.20f : hot ? 0.13f : unread > 0 ? 0.10f + 0.06f * _pulse : 0.045f) + press * 0.16f;
        NocturneStyle.FillRounded(r, Pane.A(p.Accent, glow), radius);
        NocturneStyle.StrokeRounded(r, Pane.A(p.Accent, on || hot ? 0.55f : unread > 0 ? 0.38f : 0.22f), radius, 1);

        float icon = 44f * sc;
        float drop = press * 1.5f * sc;
        Color ink = on ? p.Accent : unread > 0 ? Ui.Mix(p.Text, p.Accent, 0.45f) : hot ? p.Text : Pane.A(p.Text, 0.86f);
        if (NocturneStyle.Lite)
        {
            float bw = 24f * sc;
            float bh = 20f * sc;
            float bx = r.m_XMin + (r.m_Width - bw) * 0.5f;
            float by = r.m_YMin + (r.m_Height - bh) * 0.5f + drop;
            NocturneStyle.FillRounded(Ui.R(bx, by, bw, bh), ink, (int)(5f * sc + 0.5f));
            NocturneStyle.FillRounded(Ui.R(bx + bw * 0.5f - 2f * sc, by + bh + 1f * sc, 4f * sc, 2f * sc), ink, 1);
        }
        else
        {
            NocturneIcons.Draw(NocturneIcon.Bell, Ui.R(r.m_XMin + (r.m_Width - icon) * 0.5f, r.m_YMin + (r.m_Height - icon) * 0.5f + drop, icon, icon), ink);
        }

        Badge(r, sc, unread);

        Click(r);
    }

    private static void Click(Rect r)
    {
        Event e = Event.current;
        if (e == null || e.type != EventType.MouseDown || e.button != 0)
            return;
        if (!Ui.In(r, e.mousePosition))
            return;

        e.Use();
        Toggle();
    }

    private static void Badge(Rect bell, float sc, int unread)
    {
        if (unread <= 0)
            return;

        string text = unread > 99 ? "99+" : unread.ToString();
        if (!string.Equals(text, _badgeCache))
        {
            _badgeCache = text;
            BadgeText.text = text;
        }

        float d = (text.Length > 2 ? 24f : 19f) * sc * (1f + 0.12f * _pulse);
        Rect r = Ui.R(Ui.Right(bell) - d * 0.72f, bell.m_YMin - d * 0.26f, d, d);
        int radius = (int)(d * 0.5f + 0.5f);
        NocturneStyle.FillRounded(Ui.R(r.m_XMin - 1f, r.m_YMin - 1f, r.m_Width + 2f, r.m_Height + 2f), Ui.C(0f, 0f, 0f, 0.45f), radius + 1);
        NocturneStyle.FillRounded(r, Ui.C(0.95f, 0.42f, 0.40f, 0.96f), radius);
        _badge.normal.textColor = Ui.White;
        GUI.Label(r, BadgeText, _badge);
    }

    private static void Toggle()
    {
        _press = Time.unscaledTime;
        NotifyLog.Open = !NotifyLog.Open;
        if (!NotifyLog.Open)
            return;

        NotifyLog.Read();
        Scroll.Stick = true;
    }

    private static void Panel(Rect bell, float rs, float sc, Event e)
    {
        float k = _open * _open * (3f - 2f * _open);
        float sw = Screen.width;
        float margin = 16f * rs;
        float top = bell.m_YMin - 7f * sc;
        float w = Ui.Min(432f * sc, Ui.Max(220f, sw - margin * 2f));
        float h = Ui.Min(438f * sc, Ui.Max(180f * sc, top - margin));

        Rect win = Ui.R(margin, Ui.Max(margin, top - h + Ui.Round((1f - k) * 12f)), w, h);
        Patches.MouseShield.Cover(win);
        NocturneStyle.Tint = Ui.C(1f, 1f, 1f, k);

        NocturnePalette p = NocturneStyle.Current;
        float x0 = win.m_XMin;
        float y0 = win.m_YMin;

        Skin.Drop(win, 0.38f);
        Skin.Frame(win, 16);

        Pane.Tile(Ui.R(x0 + 13f, y0 + 9f, 26f, 26f), NocturneIcon.Bell);
        _head.normal.textColor = p.Text;
        GUI.Label(Ui.R(x0 + 47f, y0 + 5f, Ui.Max(40f, w - 190f), 34f), NocturneText.T("Уведомления", "Notifications"), _head);

        if (_countVer != NotifyLog.Version)
        {
            _countVer = NotifyLog.Version;
            _count = NotifyLog.Count.ToString();
        }

        bool flash = Time.unscaledTime - _flashAt < 1.2f && _flash != null;
        float chipW = Ui.Min(flash ? Ui.Max(54f, _flashW) : 54f, w - Pane.ToolsW - 44f);
        Rect chip = Ui.R(x0 + w - Pane.ToolsW - 2f - chipW, y0 + 12f, chipW, 20f);
        if (flash)
        {
            Skin.Glass(chip, 10);
            _chip.normal.textColor = Ui.C(0.60f, 0.86f, 0.66f, 0.98f);
            GUI.Label(chip, _flash, _chip);
        }
        else
        {
            Pane.Counter(chip, _count, _chip);
        }

        int tool = Pane.Tools(win, y0 + 8f);
        if (tool == 1)
        {
            GUIUtility.systemCopyBuffer = NotifyLog.CopyText();
            Flash(NocturneText.T("Скопировано", "Copied"));
        }
        else if (tool == 2)
        {
            NotifyLog.Clear();
        }
        else if (tool == 3)
        {
            NotifyLog.Open = false;
            NocturneStyle.Tint = Ui.White;
            return;
        }

        Skin.Hair(x0 + 4f, y0 + Pane.HeadH, w - 8f);

        Rect body = Ui.R(x0 + 8f, y0 + Pane.HeadH + 3f, w - 16f, Ui.Max(40f, h - Pane.HeadH - 11f));
        List<NotifyItem> items = NotifyLog.All;
        int total = items.Count;
        if (total == 0)
        {
            Pane.Empty(body, NocturneIcon.Bell, NocturneText.T("Пока пусто", "Nothing yet"),
                NocturneText.T("Все всплывающие уведомления мода собираются здесь.", "Every mod notification is collected here."), _empty, _hint);
        }
        else
        {
            float rw = body.m_Width - 18f;
            Layout(rw, sc);

            float content = 6f;
            for (int i = 0; i < total; i++)
            {
                NotifyItem it = items[i];
                Measure(it, sc);
                it.Ofs = content;
                content += it.H;
            }

            Scroll.Step(body, content, e);

            if (NocturneStyle.Painting || NocturneStyle.Is(EventType.MouseDown))
            {
                GUI.BeginGroup(body);
                Event ge = Event.current;
                int start = total;
                for (int i = 0; i < total; i++)
                {
                    if (items[i].Ofs + items[i].H > Scroll.Pos)
                    {
                        start = i;
                        break;
                    }
                }

                for (int i = start; i < total; i++)
                {
                    NotifyItem it = items[i];
                    float y = it.Ofs - Scroll.Pos;
                    if (y > body.m_Height)
                        break;
                    Row(it, y, rw, sc, ge);
                }

                GUI.EndGroup();
            }

            Scroll.Bar(body, content, e);
        }

        NocturneStyle.Tint = Ui.White;
    }

    private static void Layout(float w, float sc)
    {
        _textW = w;
        float tx = 6f + 26f * sc + 9f * sc;
        float right = w - 24f;
        _titleW = Ui.Max(24f, right - 52f * sc - tx - 4f);
        _detailW = Ui.Max(24f, right - tx);
    }

    private static void Measure(NotifyItem it, float sc)
    {
        if (it.MeasCount == it.Count && Ui.Abs(it.MeasSc - sc) < 0.002f && Ui.Abs(it.MeasW - _textW) < 0.5f)
            return;

        it.MeasW = _textW;
        it.MeasSc = sc;
        it.MeasCount = it.Count;
        float titleW = _titleW - (it.Count > 1 ? 32f * sc : 0f);
        it.TW = _title.CalcHeight(it.Head, titleW) + 1f;
        it.DW = string.IsNullOrEmpty(it.Detail) ? 0f : _detail.CalcHeight(it.Body, _detailW) + 1f;
        it.H = Ui.Max(34f * sc, 10f * sc + it.TW + (it.DW > 0f ? 2f * sc + it.DW : 0f));
    }

    private static void Row(NotifyItem it, float y, float w, float sc, Event ge)
    {
        NocturnePalette p = NocturneStyle.Current;
        Color tone = Tone(it.Kind, p);
        Rect r = Ui.R(2f, y, w, it.H - 4f);
        bool hot = ge != null && Ui.In(r, ge.mousePosition);
        float top = y + 3f * sc;

        if (hot)
        {
            NocturneStyle.FillRounded(r, Ui.C(1f, 1f, 1f, 0.055f), 10);
            NocturneIcons.Draw(NocturneIcon.Copy, Ui.R(Ui.Right(r) - 18f, top, 11f, 11f), Pane.A(p.Muted, 0.85f));
            if (NocturneStyle.Is(EventType.MouseDown) && ge.button == 0)
            {
                GUIUtility.systemCopyBuffer = Line(it);
                Flash(NocturneText.T("Скопировано", "Copied"));
                ge.Use();
            }
        }

        float tile = 26f * sc;
        Rect box = Ui.R(6f, top, tile, tile);
        int radius = (int)(8f * sc + 0.5f);
        NocturneStyle.FillRounded(box, Pane.A(tone, 0.14f), radius);
        NocturneStyle.StrokeRounded(box, Pane.A(tone, 0.30f), radius, 1);
        float inner = tile * 0.54f;
        NocturneIcons.Draw(Icon(it.Kind), Ui.R(box.m_XMin + (tile - inner) * 0.5f, box.m_YMin + (tile - inner) * 0.5f, inner, inner), Pane.A(tone, 0.96f));

        float tx = Ui.Right(box) + 9f * sc;
        float clockW = 52f * sc;
        float right = Ui.Right(r) - 24f;
        _clock.normal.textColor = Pane.A(p.Muted, 0.72f);
        GUI.Label(Ui.R(right - clockW, top, clockW, 16f * sc), it.Clock, _clock);

        float titleW = _titleW - (it.Count > 1 ? 32f * sc : 0f);
        _title.normal.textColor = Ui.Mix(p.Text, tone, it.Kind == NocturneNotifyKind.Info ? 0f : 0.10f);
        GUI.Label(Ui.R(tx, top, titleW, it.TW), it.Head, _title);

        if (it.Count > 1)
        {
            Rect pill = Ui.R(tx + _titleW - 30f * sc, top + 2f * sc, 30f * sc, 15f * sc);
            NocturneStyle.FillRounded(pill, Ui.C(1f, 1f, 1f, 0.09f), (int)(7f * sc + 0.5f));
            _badge.normal.textColor = Pane.A(p.Text, 0.9f);
            GUI.Label(pill, it.Pill, _badge);
        }

        if (it.DW > 0f)
        {
            _detail.normal.textColor = Pane.A(p.Muted, 0.86f);
            GUI.Label(Ui.R(tx, top + it.TW + 2f * sc, _detailW, it.DW), it.Body, _detail);
        }
    }
    private static string Line(NotifyItem it)
    {
        string s = "[" + it.Clock + "] " + it.Title;
        if (!string.IsNullOrEmpty(it.Detail))
            s += " — " + it.Detail;
        if (it.Count > 1)
            s += " ×" + it.Count;
        return s;
    }

    private static void Flash(string text)
    {
        _flash = text;
        _flashAt = Time.unscaledTime;
        FlashBox.text = text;
        _flashW = _chip != null ? _chip.CalcSize(FlashBox).x + 20f : 54f;
    }

    private static Color Tone(NocturneNotifyKind kind, NocturnePalette p)
    {
        switch (kind)
        {
            case NocturneNotifyKind.Success:
                return Ui.C(0.52f, 0.82f, 0.62f, 1f);
            case NocturneNotifyKind.Warning:
                return Ui.C(0.95f, 0.78f, 0.42f, 1f);
            case NocturneNotifyKind.Danger:
                return Ui.C(0.96f, 0.52f, 0.50f, 1f);
            default:
                return p.Accent;
        }
    }

    private static NocturneIcon Icon(NocturneNotifyKind kind)
    {
        switch (kind)
        {
            case NocturneNotifyKind.Success:
                return NocturneIcon.Check;
            case NocturneNotifyKind.Warning:
                return NocturneIcon.Warn;
            case NocturneNotifyKind.Danger:
                return NocturneIcon.Error;
            default:
                return NocturneIcon.Info;
        }
    }

    private static void Restyle(float sc)
    {
        _sc = sc;
        _clock = Pane.Label((int)(11f * sc + 0.5f), FontStyle.Normal, TextAnchor.MiddleRight);
        _head = Pane.Label((int)(15f * sc + 0.5f), FontStyle.Bold, TextAnchor.MiddleLeft);
        _title = Pane.Label((int)(13f * sc + 0.5f), FontStyle.Bold, TextAnchor.UpperLeft, true);
        _detail = Pane.Label((int)(11.5f * sc + 0.5f), FontStyle.Normal, TextAnchor.UpperLeft, true);
        _badge = Pane.Label((int)(10f * sc + 0.5f), FontStyle.Bold, TextAnchor.MiddleCenter);
        _chip = Pane.Label((int)(11f * sc + 0.5f), FontStyle.Bold, TextAnchor.MiddleCenter);
        _empty = Pane.Label((int)(14f * sc + 0.5f), FontStyle.Bold, TextAnchor.MiddleCenter);
        _hint = Pane.Label((int)(11.5f * sc + 0.5f), FontStyle.Normal, TextAnchor.UpperCenter, true);
        _countVer = -1;
        _flash = null;
        _flashW = -1f;
        _textW = -1f;
    }
}
