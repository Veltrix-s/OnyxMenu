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
    private string Up(string s)
    {
        if (string.IsNullOrEmpty(s))
            return s;
        if (!_upperCache.TryGetValue(s, out string u))
        {
            u = s.ToUpperInvariant();
            _upperCache[s] = u;
        }
        return u;
    }

    private string CountTitle(string title, int n)
    {
        string up = Up(title);
        if (!_countText.TryGetValue(title, out CountText ct))
        {
            ct = new CountText();
            _countText[title] = ct;
        }
        if (ct.N != n || !ReferenceEquals(ct.Base, up))
        {
            ct.N = n;
            ct.Base = up;
            ct.Text = up + " (" + n + ")";
        }
        return ct.Text;
    }

    [HideFromIl2Cpp]
    private string Num(object key, float v, string fmt)
    {
        if (_numVal.TryGetValue(key, out float had) && Ui.Abs(had - v) < 0.0005f
            && _numStr.TryGetValue(key, out string cached) && cached != null)
            return cached;

        string s = fmt == null ? v.ToString() : v.ToString(fmt);
        _numVal[key] = v;
        _numStr[key] = s;
        return s;
    }

    [HideFromIl2Cpp]
    private string NumInt(object key, int v)
    {
        if (_numVal.TryGetValue(key, out float had) && (int)had == v
            && _numStr.TryGetValue(key, out string cached) && cached != null)
            return cached;

        string s = v.ToString();
        _numVal[key] = v;
        _numStr[key] = s;
        return s;
    }

    [HideFromIl2Cpp]
    private string Suf(object key, int v, string suffix)
    {
        if (_numVal.TryGetValue(key, out float had) && (int)had == v
            && _numStr.TryGetValue(key, out string cached) && cached != null)
            return cached;

        string s = v.ToString() + suffix;
        _numVal[key] = v;
        _numStr[key] = s;
        return s;
    }

    [HideFromIl2Cpp]
    private string Suf(object key, float v, string fmt, string suffix)
    {
        if (_numVal.TryGetValue(key, out float had) && Ui.Abs(had - v) < 0.0005f
            && _numStr.TryGetValue(key, out string cached) && cached != null)
            return cached;

        string s = (fmt == null ? v.ToString() : v.ToString(fmt)) + suffix;
        _numVal[key] = v;
        _numStr[key] = s;
        return s;
    }

    private static void OpenLink(string url)
    {
        GUIUtility.systemCopyBuffer = url;
        try
        {
            Application.OpenURL(url);
        }
finally{}        NocturneToast.Push(NocturneText.T("Ссылка", "Link"), NocturneText.T("Открыта в браузере · скопирована", "Opened in browser · copied"), 2.5f, NocturneNotifyKind.Info);
    }

    [HideFromIl2Cpp]
    private Lc Cached(string text)
    {
        if (_labC.TryGetValue(text, out Lc lc))
            return lc;
        if (_labC.Count >= 480)
        {
            Dictionary<string, Lc> t = _labOld;
            _labOld = _labC;
            _labC = t;
            _labC.Clear();
        }
        if (!_labOld.TryGetValue(text, out lc))
        {
            lc = new Lc { Text = text, C = new GUIContent(text), Tag = text.IndexOf("<color=#", StringComparison.Ordinal) >= 0 };
            if (lc.Tag)
                lc.Plain = new GUIContent(StripColor(text));
        }
        _labC[text] = lc;
        return lc;
    }

    private static string StripColor(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        int i = 0;
        while (i < s.Length)
        {
            if (s[i] == '<')
            {
                if (string.CompareOrdinal(s, i, "</color>", 0, 8) == 0)
                {
                    i += 8;
                    continue;
                }
                if (string.CompareOrdinal(s, i, "<color=", 0, 7) == 0)
                {
                    int end = s.IndexOf('>', i);
                    if (end > 0)
                    {
                        i = end + 1;
                        continue;
                    }
                }
            }
            sb.Append(s[i]);
            i++;
        }
        return sb.ToString();
    }

    private static string WithAlpha(string s, float a)
    {
        string hex = ((int)(Ui.Clamp01(a) * 255f + 0.5f)).ToString("X2");
        var sb = new System.Text.StringBuilder(s.Length + 16);
        int i = 0;
        while (i < s.Length)
        {
            if (s[i] == '<' && string.CompareOrdinal(s, i, "<color=#", 0, 8) == 0 && s.IndexOf('>', i) == i + 14)
            {
                sb.Append(s, i, 14).Append(hex).Append('>');
                i += 15;
                continue;
            }
            sb.Append(s[i]);
            i++;
        }
        return sb.ToString();
    }

    private void Tc(GUIStyle st, Color c)
    {
        if (_tcs.TryGetValue(st, out Color had) && Ui.Same(had, c))
            return;
        _tcs[st] = c;
        st.normal.textColor = c;
    }

    private string NameOf(PlayerControl pc, int tag = 0)
    {
        float now = NocturneStyle.Now;
        if (now - _namesAt > 0.5f)
        {
            _namesAt = now;
            _names.Clear();
            _dotIds.Clear();
        }
        int key = pc.PlayerId | (tag << 8);
        if (!_names.TryGetValue(key, out string n))
        {
            n = pc.Data != null ? pc.Data.PlayerName : "?";
            if (tag == TagHost)
                n += "  [H]";
            else if (tag == TagDead && pc.Data != null && pc.Data.IsDead)
                n += "  <size=80%>†</size>";
            else if (tag == TagMe)
                n += "   <color=#8A94AC><size=11>" + NocturneText.T("это ты", "you") + "</size></color>";
            _names[key] = n;
        }
        return n;
    }

    [HideFromIl2Cpp]
    private bool RowLine(object key, int part, out string line)
    {
        float now = NocturneStyle.Now;
        if (now - _rowLinesAt > 0.5f)
        {
            _rowLinesAt = now;
            _rowLines.Clear();
        }
        return _rowLines.TryGetValue((key, part), out line);
    }

    private string ClientLine(ClientData c)
    {
        float now = NocturneStyle.Now;
        if (now - _linesAt > 0.5f)
        {
            _linesAt = now;
            _lines.Clear();
        }
        if (!_lines.TryGetValue(c.Id, out string s))
        {
            int nk = NocturneNameHistory.KnownNickCount(c.Character);
            string note = nk > 1 ? "  " + NocturneText.T($"·{nk} ников", $"·{nk} nicks") : string.Empty;
            s = $"<b>{NocturneAccess.SafeName(c)}</b>   <color=#8A94AC><size=11>{ClientInfo(c)}{note}</size></color>";
            _lines[c.Id] = s;
        }
        return s;
    }

    private void Lab(Rect r, string text, GUIStyle st)
    {
        if (!NocturneStyle.Painting)
            return;
        if (NocturneStyle.Off(r) || NocturneStyle.Tint.a < 0.004f)
            return;

        text ??= string.Empty;
        bool hint = st == _muted && (r.m_Height <= 26f || _compact);
        bool val = st == _value;
        bool card = st == _cardVal;
        if ((st == _rowLabel || hint || val || card) && r.m_Width > 24f && !string.IsNullOrEmpty(text))
        {
            GUIStyle use = hint ? _mutedClip : val ? _valueClip : card ? _cardValClip : st;
            float tw = LabWidth(text, use, hint ? 1 : val ? 2 : card ? 3 : 0);
            if (tw > r.m_Width)
            {
                float over = tw - r.m_Width + 4f;
                float slide = Ui.Clamp(Ui.PingPong(NocturneStyle.Now * 26f, over + 60f) - 30f, 0f, over);
                float slideShade = Skin.Shadow && !_flat.Contains(use) ? Shade(r) : 0f;
                if (slide <= 0f && use.clipping == TextClipping.Clip)
                {
                    Ink(r, Cached(text), use, slideShade);
                    return;
                }

                GUI.BeginGroup(r);
                Ink(Ui.R(-slide, 0f, tw + 8f, r.m_Height), Cached(text), use, slideShade);
                GUI.EndGroup();
                return;
            }
        }

        Ink(r, Cached(text), st, Skin.Shadow && !_flat.Contains(st) ? Shade(r) : 0f);
    }

    private float Shade(Rect r)
    {
        float ox = _inScroll ? _areaX : 0f;
        float oy = _inScroll ? _areaY : 0f;
        float w = _window.m_Width;
        float h = _window.m_Height;
        float cy = oy + r.m_YMin + r.m_Height * 0.5f;
        float l = NocturneMenuBg.Under(ox + r.m_XMin + r.m_Width * 0.5f, cy, w, h);

        if (l >= 0.36f)
            return 1f;

        if (r.m_Width >= 96f)
        {
            l = Ui.Max(l, NocturneMenuBg.Under(ox + r.m_XMin + 10f, cy, w, h));
            l = Ui.Max(l, NocturneMenuBg.Under(ox + r.m_XMin + r.m_Width - 10f, cy, w, h));
        }
        float t = Ui.Clamp01((l - 0.10f) / 0.26f);
        return t * t * (3f - 2f * t);
    }

    private static void Ink(Rect r, Lc lc, GUIStyle st, float shade)
    {
        Color prev = NocturneStyle.Tint;
        GUIContent c = lc.C;
        if (lc.Tag)
        {
            int lv = Ui.RoundToInt(prev.a * 8f);
            if (lv <= 0)
                return;
            if (lv < 8)
                c = lc.Fade[lv] ??= new GUIContent(WithAlpha(lc.Text, lv / 8f));
        }

        bool shaded = shade > 0.15f;
        if (shaded)
        {
            NocturneStyle.Use(Ui.C(0f, 0f, 0f, prev.a * 0.6f * shade));
            GUI.Label(Ui.R(r.m_XMin, r.m_YMin + 1f, r.m_Width, r.m_Height), lc.Tag ? lc.Plain : lc.C, st);
            NocturneStyle.Done(prev);
        }
        NocturneStyle.Flush();
        GUI.Label(r, c, st);
    }

    private float LabWidth(string text, GUIStyle st, int kind)
    {
        Dictionary<string, float> cache = kind == 1 ? _hintW : kind == 2 ? _valW : kind == 3 ? _cardW : _labW;
        if (_labFont != _fontMode)
        {
            _labFont = _fontMode;
            _labW.Clear();
            _hintW.Clear();
            _valW.Clear();
            _cardW.Clear();
        }
        if (cache.Count > 512)
            cache.Clear();
        if (!cache.TryGetValue(text, out float w))
        {
            w = st.CalcSize(Cached(text).C).x;
            cache[text] = w;
        }
        return w;
    }

    private void RefreshAccentStyles(Color a)
    {
        if (_verPill == null || Ui.Same(a, _accentApplied))
            return;
        _accentApplied = a;
        Tc(_verPill, a);
        Tc(_favStar, a);
        Tc(_value, a);
        Tc(_valueC, a);
        Tc(_valueClip, a);
        Tc(_btnLabel, a);
        Tc(_arrow, a);
        Tc(_star, a);
    }

    private static GUIStyle Label(Color color, int size, FontStyle style, TextAnchor anchor)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = style,
            alignment = anchor,
            richText = true
        };
        s.normal.textColor = color;
        s.padding = NocturneStyle.Offset(0, 0, 0, 0);
        return s;
    }
}
