using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace Nocturne;

public sealed class NocturneReplay : MonoBehaviour
{
    internal enum Rt
    {
        Kill, Vent, Report, Shift, Protect, Sabotage, Meeting
    }

    private struct Ev
    {
        public float T; public byte Type; public byte Pid; public Vector2 A; public Vector2 B;
    }
    private struct Pt
    {
        public Vector2 P; public float T;
    }

    private const int MaxEv = 500;
    private const int MaxPts = 600;

    private static readonly List<Ev> _events = new List<Ev>(MaxEv);
    private static readonly Dictionary<byte, List<Pt>> _paths = new Dictionary<byte, List<Pt>>();
    private static readonly Dictionary<byte, int> _color = new Dictionary<byte, int>();
    private static int _key = int.MinValue;
    private static float _tMin, _tMax;
    private static bool _hasT;

    private float _poll;
    private bool _keyPrev;
    private bool _hadShip;
    private bool _wasMeeting;

    private Rect _win = Ui.R(70f, 120f, 560f, 440f);
    private bool _drag;
    private Vector2 _grab;
    private bool _built;
    private float _a;
    private float _scrub = 1f;
    private bool _live = true;
    private bool _playing;
    private byte _focus = 255;
    private GUIStyle _title, _sub, _chip, _muted, _brand, _ver, _filt, _empty, _hint;
    private Texture2D _mapTex;
    private GUIStyle _mapStyle;
    private Color32[] _mapPx;
    private Color32[] _mapBase;
    private int _baseKey = int.MinValue;
    private int _mapKey = int.MinValue;
    private float _mapAt;
    private Texture2D _dotTex;
    private GUIStyle _dotStyle;
    private Texture2D _tickTex;
    private GUIStyle _tickStyle;
    private Color32[] _tickPx;
    private int _tickKey = int.MinValue;
    private static readonly Color Ink = Ui.C(0.10f, 0.045f, 0.08f, 1f);
    private const int MapPx = 512;
    private int _mapW = 512, _mapH = 512;
    private const int TickPx = 512;

    private static RadarGeo _geo;
    private static float _geoAt;
    private static readonly List<float> _xs = new List<float>(64);
    private static Vector2 _min, _max;
    private static int _bmap = -999;
    private static readonly List<(Vector2 mn, Vector2 mx)> _rooms = new List<(Vector2 mn, Vector2 mx)>();
    private static readonly NocturneIcon[] FilterIcons = { NocturneIcon.Crew, NocturneIcon.Door, NocturneIcon.Bell, NocturneIcon.Tune, NocturneIcon.Shield, NocturneIcon.Bolt, NocturneIcon.Crown, NocturneIcon.Radar };

    internal static bool Open => NocturneConfig.ReplayView.Value;
    private static int Mask => NocturneConfig.ReplayFilterMask.Value;

    internal static void Rec(Rt type, byte pid, Vector2 a, Vector2 b)
    {
        float t = Time.time;
        Stamp(t);
        while (_events.Count >= MaxEv)
            _events.RemoveAt(0);
        _events.Add(new Ev { T = t, Type = (byte)type, Pid = pid, A = a, B = b });
    }

    private static void Stamp(float t)
    {
        if (!_hasT)
        {
            _tMin = t;
            _hasT = true;
        }
        _tMax = t;
    }

    public void Update()
    {
        KeyToggle();
        Playback();

        float now = Time.realtimeSinceStartup;
        if (now < _poll) return;
        _poll = now + 0.1f;
        {
            ShipStatus s = ShipStatus.Instance;
            PlayerControl me = PlayerControl.LocalPlayer;
            if (s == null || me == null)
            {
                _hadShip = false;
                _wasMeeting = false;
                return;
            }
            if (!_hadShip)
            {
                Clear();
                _hadShip = true;
            }
            int key = AmongUsClient.Instance != null ? AmongUsClient.Instance.GameId : 0;
            if (key != _key)
            {
                Clear();
                _key = key;
            }

            if (MeetingHud.Instance != null || ExileController.Instance != null)
            {
                _wasMeeting = true;
                return;
            }
            if (_wasMeeting)
            {
                _wasMeeting = false;
                if (NocturneConfig.ReplayClearAfterMeeting.Value)
                    Clear();
                else
                    ClearPaths();
            }

            float t = Time.time;
            int total = PlayerControl.AllPlayerControls.Count;

            for (int i = 0; i < total; i++)
            {
                PlayerControl pc = PlayerControl.AllPlayerControls[i];

                if (pc == null || pc.Data == null || pc.Data.IsDead)
                    continue;
                byte id = pc.PlayerId;
                Vector2 p = pc.GetTruePosition();
                if (!_paths.TryGetValue(id, out var list))
                {
                    list = new List<Pt>(64);
                    _paths[id] = list;
                }
                if (list.Count == 0 || (list[list.Count - 1].P - p).sqrMagnitude > 0.02f)
                {
                    Stamp(t);
                    list.Add(new Pt { P = p, T = t });
                    if (list.Count > MaxPts)
                        list.RemoveAt(0);
                }
                if (list.Count > 0 && (list[list.Count - 1].P - p).sqrMagnitude <= 0.02f)
                {
                    Pt last = list[list.Count - 1];
                    if (list.Count > 1 && (list[list.Count - 2].P - last.P).sqrMagnitude < 0.0001f)
                        list[list.Count - 1] = new Pt { P = last.P, T = t };
                    else if (t - last.T >= 0.2f)
                    {
                        list.Add(new Pt { P = last.P, T = t });
                        if (list.Count > MaxPts)
                            list.RemoveAt(0);
                    }
                }
                _color[id] = pc.Data.DefaultOutfit != null ? pc.Data.DefaultOutfit.ColorId : 0;
            }
        }
    }

    private void Playback()
    {
        if (!_playing)
            return;
        if (!Open || !_hasT || _tMax <= _tMin)
        {
            _playing = false;
            return;
        }
        float total = _tMax - _tMin;
        _scrub = Ui.Clamp01(_scrub + Time.unscaledDeltaTime / Ui.Max(0.5f, total));
        _live = false;
        if (_scrub >= 1f)
        {
            _scrub = 1f;
            _playing = false;
            _live = true;
        }
    }

    private void KeyToggle()
    {
        if (NocturneConfig.ReplayKey.Value == KeyCode.None)
        {
            _keyPrev = false;
            return;
        }
        bool down = NocturneKeys.Held(NocturneConfig.ReplayKey);
        if (down && !_keyPrev && !NocturneMenu.Typing)
            NocturneConfig.ReplayView.Value = !NocturneConfig.ReplayView.Value;
        _keyPrev = down;
    }

    private static void Clear()
    {
        _events.Clear();
        _paths.Clear();
        _color.Clear();
        _hasT = false;
        _tMin = _tMax = 0f;
    }

    private static void ClearPaths()
    {
        _paths.Clear();
        _color.Clear();
    }

    internal void DrawGui()
    {
        if (!Open)
            _playing = false;
        if (NocturneStyle.Painting)
            _a = Ui.MoveTowards(_a, Open ? 1f : 0f, NocturneStyle.Dt * (Open ? 7f : 10f));
        if (_a <= 0f && !Open)
            return;
        Build();

        float sc = Ui.Clamp(Screen.height / 1080f, 1f, 2.4f);
        Matrix4x4 mtx = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(Ui.V3(sc, sc, 1f));
        try
        {
            float sw = Screen.width / sc, sh = Screen.height / sc;
            Event e = Event.current;
            NocturneStyle.ClampWindow(ref _win, sw, sh, 480f, 340f);

            float k = _a * _a * (3f - 2f * _a);
            Rect win = Ui.R(_win.m_XMin, _win.m_YMin + Ui.Round((1f - k) * 10f), _win.m_Width, _win.m_Height);
            Patches.MouseShield.Cover(win);
            NocturneStyle.Tint = Ui.C(1f, 1f, 1f, k);

            NocturnePalette p = NocturneStyle.Current;
            float w = win.m_Width, h = win.m_Height;
            float x0 = win.m_XMin, y0 = win.m_YMin;

            Skin.Drop(win, 0.38f);
            Skin.Frame(win, 16);

            float viewT = _hasT ? (_live ? _tMax : Ui.Lerp(_tMin, _tMax, _scrub)) : 0f;
            int mask = Mask;

            Pane.Tile(Ui.R(x0 + 14f, y0 + 9f, 26f, 26f), NocturneIcon.List);
            _title.normal.textColor = p.Text;
            GUI.Label(Ui.R(x0 + 50f, y0 + 6f, 126f, 32f), NocturneText.T("Разбор матча", "Match review"), _title);
            Pane.Counter(Ui.R(Ui.Right(win) - Pane.ToolsW - 76f, y0 + 12f, 76f, 20f),
                _live ? "LIVE" : (Fmt(viewT - _tMin) + " / " + Fmt(Ui.Max(0f, _tMax - _tMin))), _chip);

            Rect foc = Ui.R(Ui.Right(win) - Pane.ToolsW - 76f - 124f, y0 + 12f, 120f, 20f);
            Skin.Glass(foc, 10);
            if (_focus != 255)
                NocturneStyle.StrokeRounded(foc, Pane.A(p.Accent, 0.7f), 10, 1);
            _chip.normal.textColor = _focus == 255 ? Pane.A(p.Muted, 0.95f) : p.Accent;
            GUI.Label(foc, _focus == 255 ? NocturneText.T("Игрок: все", "Player: all") : Trunc(NameById(_focus), 13), _chip);
            if (GUI.Button(foc, NocturneStyle.Blank, GUIStyle.none))
                CycleFocus();

            int tool = Pane.Tools(win, y0 + 8f);
            if (tool == 1)
                CopyLog();
            else if (tool == 2)
                Clear();
            else if (tool == 3)
            {
                _playing = false;
                NocturneConfig.ReplayView.Value = false;
                return;
            }
            Skin.Hair(x0 + 4f, y0 + Pane.HeadH, w - 8f);

            string[] cru = { "Килл", "Вент", "Реп", "Обор", "Щит", "Сабо", "Собр", "Пути" };
            string[] cen = { "Kill", "Vent", "Rep", "Shift", "GA", "Sabo", "Meet", "Paths" };
            float gap = 4f;
            float fw = (w - 24f - gap * 7f) / 8f;
            float fy = y0 + 52f;
            for (int i = 0; i < cru.Length; i++)
            {
                Rect item = Ui.R(x0 + 12f + i * (fw + gap), fy, fw, 32f);
                bool on = (mask & (1 << i)) != 0;
                if (on || Hover(item))
                    Skin.Lit(item, 15);
                else
                    Skin.Glass(item, 15);
                NocturneIcons.Draw(FilterIcons[i], Ui.R(item.m_XMin + 8f, item.m_YMin + 9f, 14f, 14f), on ? p.Accent : Pane.A(p.Muted, 0.85f));
                _filt.normal.textColor = on ? p.Text : Pane.A(p.Text, 0.82f);
                GUI.Label(Ui.R(item.m_XMin + 24f, item.m_YMin, item.m_Width - 27f, item.m_Height), NocturneText.T(cru[i], cen[i]), _filt);
                if (GUI.Button(item, NocturneStyle.Blank, GUIStyle.none))
                    NocturneConfig.ReplayFilterMask.Value = mask ^ (1 << i);
            }

            Rect body = Ui.R(x0 + 10f, y0 + 88f, w - 20f, h - 138f);
            if (ShipStatus.Instance != null && PlayerControl.LocalPlayer != null)
                Bounds();
            bool haveMap = _hasT && _min.x <= _max.x;
            if (!haveMap)
                Pane.Empty(body, NocturneIcon.Radar, NocturneText.T("Нет данных", "No data yet"),
                    NocturneText.T("Сыграй раунд, чтобы увидеть разбор.", "Play a round to see the review."), _empty, _hint);
            else if ((e == null || NocturneStyle.Painting) && body.m_Width > 8f && body.m_Height > 8f)
            {
                Color gprev = GUI.color;
                GUI.color = Ui.C(1f, 1f, 1f, k);
                GUI.BeginGroup(body);
                DrawMap(Ui.R(4f, 4f, body.m_Width - 8f, body.m_Height - 8f), sc, mask, viewT, _focus);
                DrawDots(body, viewT, _focus);
                GUI.EndGroup();
                GUI.color = gprev;
            }

            Rect playBtn = Ui.R(x0 + 12f, y0 + h - 44f, 32f, 32f);
            Rect slider = Ui.R(x0 + 52f, y0 + h - 44f, w - 64f, 32f);

            if (e != null && (NocturneStyle.Is(EventType.MouseDown) || NocturneStyle.Is(EventType.MouseDrag)) && e.button == 0 && Ui.In(slider, e.mousePosition))
            {
                _scrub = Ui.Clamp01((e.mousePosition.x - slider.m_XMin - 7f) / (slider.m_Width - 14f));
                _live = _scrub >= 0.985f;
                if (_live)
                    _playing = false;
                e.Use();
            }

            Skin.Orb(playBtn);
            if (Hover(playBtn))
                NocturneStyle.FillRounded(playBtn, Ui.C(1f, 1f, 1f, 0.16f), 15);
            NocturneIcons.Draw(_playing ? NocturneIcon.Pause : NocturneIcon.Play, Ui.R(playBtn.m_XMin + 8f, playBtn.m_YMin + 8f, 16f, 16f), Ink);
            if (e != null && NocturneStyle.Is(EventType.MouseDown) && e.button == 0 && Ui.In(playBtn, e.mousePosition))
            {
                if (_live || _scrub >= 0.999f)
                {
                    _scrub = 0f;
                    _playing = true;
                    _live = false;
                }
                else
                    _playing = !_playing;
                e.Use();
            }

            Skin.Glass(slider, 15);
            DrawSlider(slider, sc, mask, p, viewT);

            Pane.Drag(ref _win, ref _drag, ref _grab, e, Ui.R(x0, y0, w - Pane.ToolsW, Pane.HeadH));
        }
        finally { GUI.matrix = mtx; }
    }

    private void DrawDots(Rect body, float viewT, byte focus)
    {
        if (!_hasT)
            return;
        float bw = body.m_Width - 8f;
        float bh = body.m_Height - 8f;
        if (bw <= 1f || bh <= 1f)
            return;
        float spanX = Ui.Max(0.01f, _max.x - _min.x);
        float spanY = Ui.Max(0.01f, _max.y - _min.y);
        EnsureDot();
        foreach (var kv in _paths)
        {
            if (focus != 255 && kv.Key != focus)
                continue;
            if (!PosAt(kv.Value, viewT, out Vector2 pos))
                continue;
            if (_live && ShipStatus.Instance != null && MeetingHud.Instance == null && ExileController.Instance == null)
            {
                int total = PlayerControl.AllPlayerControls.Count;
                for (int i = 0; i < total; i++)
                {
                    PlayerControl pc = PlayerControl.AllPlayerControls[i];
                    if (pc != null && pc.PlayerId == kv.Key && pc.Data != null && !pc.Data.IsDead)
                    {
                        pos = pc.GetTruePosition();
                        break;
                    }
                }
            }
            Color col = PlayerColor(_color.TryGetValue(kv.Key, out int cid) ? cid : 0);
            float px = 4f + (pos.x - _min.x) / spanX * bw;
            float py = 4f + bh - (pos.y - _min.y) / spanY * bh;
            BlitDot(px, py, 9.2f, Ui.C(0.03f, 0.035f, 0.05f, 0.8f));
            BlitDot(px, py, 6.8f, col);
        }
    }

    private void EnsureDot()
    {
        if (_dotTex != null)
            return;
        const int n = 64;
        var px = new Color32[n * n];
        float c = n * 0.5f;
        float r = c - 1f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - c;
                float dy = y + 0.5f - c;
                float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        _dotTex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        _dotTex.SetPixels32(px);
        _dotTex.Apply(false);
        _dotStyle = new GUIStyle();
        _dotStyle.normal.background = _dotTex;
    }

    private void BlitDot(float x, float y, float d, Color c)
    {
        Color prev = NocturneStyle.Tint;
        if (c.a * prev.a < 0.004f)
            return;
        NocturneStyle.Use(Ui.C(c.r, c.g, c.b, c.a * prev.a));
        GUI.Box(Ui.R(x - d * 0.5f, y - d * 0.5f, d, d), NocturneStyle.Blank, _dotStyle);
        NocturneStyle.Done(prev);
    }

    private void CopyLog()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("Nocturne · Match review\n");
        for (int i = 0; i < _events.Count; i++)
        {
            Ev ev = _events[i];
            if (ev.Type > (byte)Rt.Protect)
                continue;
            sb.Append(Fmt(ev.T - _tMin)).Append(' ').Append(EvLetter(ev.Type));
            if (ev.Pid != 255)
                sb.Append(' ').Append(NameById(ev.Pid));
            sb.Append('\n');
        }
        GUIUtility.systemCopyBuffer = sb.ToString();
        NocturneToast.Push(NocturneText.T("Скопировано", "Copied"), null, 1.6f, NocturneNotifyKind.Success);
    }

    [HideFromIl2Cpp]
    private void DrawSlider(Rect s, float sc, int mask, NocturnePalette p, float viewT)
    {
        EnsureTick();
        int key = DataKey() ^ (mask * 397) ^ (_focus * 31);
        if (key != _tickKey)
        {
            RenderTicks(mask, _focus);
            _tickKey = key;
        }

        float ix = s.m_XMin + 7f, iw = s.m_Width - 14f;
        NocturneStyle.FillRounded(Ui.R(ix, s.m_YMin + 8f, iw, s.m_Height - 16f), Ui.C(1f, 1f, 1f, 0.045f), 8);
        GUI.Box(Ui.R(ix + 4f, s.m_YMin + 11f, iw - 8f, s.m_Height - 22f), NocturneStyle.Blank, _tickStyle);
        float hx = _live ? ix + iw - 4f : ix + 4f + _scrub * (iw - 8f);
        NocturneStyle.FillRounded(Ui.R(hx - 2f, s.m_YMin + 9f, 4f, s.m_Height - 18f), _live ? Ui.C(0.35f, 0.85f, 0.5f, 1f) : p.Accent, 2);
    }

    private static string Fmt(float sec)
    {
        if (sec < 0f)
            sec = 0f;
        int m = (int)(sec / 60f), ss = (int)(sec % 60f);
        return m + ":" + ss.ToString("00");
    }

    private void DrawMap(Rect r, float sc, int mask, float viewT, byte focus)
    {
        int ph = Ui.Clamp(Ui.RoundToInt(MapPx * r.m_Height / Ui.Max(1f, r.m_Width)), 96, MapPx);
        if (_mapTex == null || _mapH != ph)
        {
            if (_mapTex != null)
                UnityEngine.Object.Destroy(_mapTex);
            _mapW = MapPx;
            _mapH = ph;
            _mapTex = null;
            _mapStyle = null;
            _baseKey = int.MinValue;
            _mapKey = int.MinValue;
        }
        EnsureMap();
        float now = Time.unscaledTime;
        int key = DataKey() ^ (mask * 397) ^ (focus * 31) ^ (_live ? 0 : (int)(viewT * 20f) * 17);
        if (_mapTex == null || (key != _mapKey && (!_live || now - _mapAt >= 0.12f)))
        {
            RenderMap(mask, viewT, focus);
            _mapKey = key;
            _mapAt = now;
        }
        GUI.Box(r, NocturneStyle.Blank, _mapStyle);
    }

    private static int DataKey()
    {
        int h = _events.Count * 397 ^ _paths.Count * 31;
        foreach (var kv in _paths)
            h = h * 31 + kv.Key + kv.Value.Count * 17;
        foreach (var kv in _color)
            h = h * 31 + kv.Key * 7 + kv.Value;
        h = h * 31 + (int)(_tMin * 10f) + (int)(_tMax * 10f);
        h = h * 31 + (int)(_min.x * 10f) + (int)(_min.y * 10f) + (int)(_max.x * 10f) + (int)(_max.y * 10f);
        return h;
    }

    private void EnsureMap()
    {
        if (_mapTex != null)
            return;
        _mapPx = new Color32[_mapW * _mapH];
        _mapBase = new Color32[_mapW * _mapH];
        _mapTex = new Texture2D(_mapW, _mapH, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        _mapStyle = new GUIStyle();
        _mapStyle.normal.background = _mapTex;
    }

    private void EnsureTick()
    {
        if (_tickTex != null)
            return;
        _tickPx = new Color32[TickPx];
        _tickTex = new Texture2D(TickPx, 1, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        _tickStyle = new GUIStyle();
        _tickStyle.normal.background = _tickTex;
    }

    private void RenderTicks(int mask, byte focus)
    {
        if (_tickPx == null)
            return;
        for (int i = 0; i < _tickPx.Length; i++)
            _tickPx[i] = new Color32(0, 0, 0, 0);
        if (_hasT && _tMax > _tMin)
        {
            float span = _tMax - _tMin;
            for (int i = 0; i < _events.Count; i++)
            {
                Ev ev = _events[i];
                if ((mask & (1 << ev.Type)) == 0)
                    continue;
                if (focus != 255 && ev.Pid != 255 && ev.Pid != focus)
                    continue;
                int x = (int)((ev.T - _tMin) / span * (TickPx - 1));
                if (x < 0 || x >= TickPx)
                    continue;
                Color c = EvColor(ev.Type);
                _tickPx[x] = ToC32(c, 1f);
            }
        }
        _tickTex.SetPixels32(_tickPx);
        _tickTex.Apply(false);
    }

    private void RenderMap(int mask, float viewT, byte focus)
    {
        if (_mapPx == null || _mapBase == null)
            return;

        Vector2 Pt(Vector2 w) => new Vector2(
            (w.x - _min.x) / Ui.Max(0.01f, _max.x - _min.x) * (_mapW - 1),
            (w.y - _min.y) / Ui.Max(0.01f, _max.y - _min.y) * (_mapH - 1));

        int baseKey = BaseKey();
        if (baseKey != _baseKey)
        {
            for (int i = 0; i < _mapPx.Length; i++)
                _mapPx[i] = new Color32(0, 0, 0, 0);
            if (_geo != null && _geo.Polys.Count > 0)
            {
                for (int i = 0; i < _geo.Polys.Count; i++)
                {
                    Vector2[] src = _geo.Polys[i];
                    if (src == null || src.Length < 3)
                        continue;
                    var dst = new Vector2[src.Length];
                    for (int k = 0; k < src.Length; k++)
                        dst[k] = Pt(src[k]);
                    PolyPx(dst);
                }
                for (int i = 0; i + 1 < _geo.Roads.Count; i += 2)
                    LinePx(Pt(_geo.Roads[i]), Pt(_geo.Roads[i + 1]), new Color32(255, 255, 255, 14), 1);
            }
            else
            {
                for (int i = 0; i < _rooms.Count; i++)
                    RoomPx(Pt(_rooms[i].mn), Pt(_rooms[i].mx));
            }
            System.Array.Copy(_mapPx, _mapBase, _mapPx.Length);
            _baseKey = baseKey;
        }
        System.Array.Copy(_mapBase, _mapPx, _mapPx.Length);

        if ((mask & (1 << 7)) != 0)
        {
            foreach (var kv in _paths)
            {
                if (focus != 255 && kv.Key != focus)
                    continue;
                List<Pt> list = kv.Value;
                if (list.Count < 2)
                    continue;
                Color col = PlayerColor(_color.TryGetValue(kv.Key, out int cid) ? cid : 0);
                int last = -1;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].T > viewT)
                        break;
                    last = i;
                }
                if (last < 1)
                    continue;
                bool detail = focus != 255;
                int stride = detail ? 1 : Ui.Max(1, last / 180);
                float jumpSq = 9f * stride;
                for (int i = stride; i <= last; i += stride)
                {
                    int j = i - stride;
                    Vector2 wa = list[j].P;
                    Vector2 wb = list[i].P;
                    if ((wb - wa).sqrMagnitude > jumpSq)
                        continue;
                    float a = 0.14f + 0.55f * ((float)i / (last + 1));
                    LinePx(Pt(wa), Pt(wb), ToC32(col, a), detail ? 2 : 1);
                }
            }
        }

        for (int i = 0; i < _events.Count; i++)
        {
            Ev ev = _events[i];
            if (ev.Type > (byte)Rt.Protect)
                continue;
            if ((mask & (1 << ev.Type)) == 0 || ev.T > viewT)
                continue;
            if (focus != 255 && ev.Pid != focus)
                continue;
            Color col = EvColor(ev.Type);
            Vector2 pa = Pt(ev.A);
            if (ev.Type == (byte)Rt.Kill)
            {
                Vector2 pb = Pt(ev.B);
                if ((ev.B - ev.A).sqrMagnitude < 100f)
                    LinePx(pa, pb, ToC32(Ui.C(0.95f, 0.25f, 0.25f, 1f), 0.8f), 2);
                MarkerPx(pb, Ui.C(0.9f, 0.28f, 0.28f, 1f));
            }
            MarkerPx(pa, col);
        }


        _mapTex.SetPixels32(_mapPx);
        _mapTex.Apply(false);
    }

    private static int BaseKey()
    {
        int h = _rooms.Count * 397;
        h = h * 31 + (_geo != null ? _geo.Polys.Count * 131 + _geo.Roads.Count : 0);
        h = h * 31 + (int)(_min.x * 10f) + (int)(_min.y * 10f) + (int)(_max.x * 10f) + (int)(_max.y * 10f);
        return h;
    }
    private void MarkerPx(Vector2 c, Color col)
    {
        DotPx(c, 5.4f, new Color32(8, 9, 12, 190));
        DotPx(c, 3.6f, ToC32(col, 1f));
    }

    private void DotPx(Vector2 c, float r, Color32 col)
    {
        int x0 = Mathf.Max(0, (int)(c.x - r));
        int x1 = Mathf.Min(_mapW - 1, (int)(c.x + r));
        int y0 = Mathf.Max(0, (int)(c.y - r));
        int y1 = Mathf.Min(_mapH - 1, (int)(c.y + r));
        float r2 = r * r;
        for (int y = y0; y <= y1; y++)
        {
            float dy = y - c.y;
            for (int x = x0; x <= x1; x++)
            {
                float dx = x - c.x;
                if (dx * dx + dy * dy <= r2)
                    BlendPx(x, y, col);
            }
        }
    }

    private void LinePx(Vector2 a, Vector2 b, Color32 col, int w)
    {
        int x0 = (int)a.x, y0 = (int)a.y;
        int x1 = (int)b.x, y1 = (int)b.y;
        int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            BlendPx(x0, y0, col);
            if (w > 1)
            {
                BlendPx(x0 + 1, y0, col);
                BlendPx(x0, y0 + 1, col);
            }
            if (x0 == x1 && y0 == y1)
                break;
            int e2 = err * 2;
            if (e2 >= dy)
            {
                err += dy;
                x0 += sx;
            }
            if (e2 <= dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }

    [HideFromIl2Cpp]
    private void PolyPx(Vector2[] pts)
    {
        int n = pts.Length;
        if (n < 3)
            return;
        float ymin = float.MaxValue, ymax = float.MinValue;
        for (int i = 0; i < n; i++)
        {
            ymin = Mathf.Min(ymin, pts[i].y);
            ymax = Mathf.Max(ymax, pts[i].y);
        }
        int ya = Mathf.Clamp(Mathf.CeilToInt(ymin), 0, _mapH - 1);
        int yb = Mathf.Clamp(Mathf.FloorToInt(ymax), 0, _mapH - 1);
        for (int y = ya; y <= yb; y++)
        {
            float fy = y + 0.5f;
            _xs.Clear();
            for (int i = 0; i < n; i++)
            {
                Vector2 p = pts[i], q = pts[(i + 1) % n];
                if ((p.y <= fy) == (q.y <= fy))
                    continue;
                _xs.Add(p.x + (q.x - p.x) * (fy - p.y) / (q.y - p.y));
            }
            if (_xs.Count < 2)
                continue;
            _xs.Sort();
            for (int k = 0; k + 1 < _xs.Count; k += 2)
            {
                int xa = Mathf.Clamp(Mathf.CeilToInt(_xs[k]), 0, _mapW - 1);
                int xb = Mathf.Clamp(Mathf.FloorToInt(_xs[k + 1]), 0, _mapW - 1);
                for (int x = xa; x <= xb; x++)
                    BlendPx(x, y, new Color32(255, 255, 255, 17));
            }
        }
        for (int i = 0; i < n; i++)
            LinePx(pts[i], pts[(i + 1) % n], new Color32(255, 255, 255, 46), 1);
    }

    private void RoomPx(Vector2 a, Vector2 b)
    {
        float xa = Mathf.Min(a.x, b.x), xb = Mathf.Max(a.x, b.x);
        float ya = Mathf.Min(a.y, b.y), yb = Mathf.Max(a.y, b.y);
        float cx = (xa + xb) * 0.5f, cy = (ya + yb) * 0.5f;
        float hw = (xb - xa) * 0.5f, hh = (yb - ya) * 0.5f;
        float rad = Mathf.Min(6f, Mathf.Min(hw, hh) - 0.5f);
        if (rad < 1f)
            rad = 0f;
        int x0 = Mathf.Clamp((int)xa, 0, _mapW - 1);
        int x1 = Mathf.Clamp((int)xb, 0, _mapW - 1);
        int y0 = Mathf.Clamp((int)ya, 0, _mapH - 1);
        int y1 = Mathf.Clamp((int)yb, 0, _mapH - 1);
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - cx) - (hw - rad);
                float qy = Mathf.Abs(y + 0.5f - cy) - (hh - rad);
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float sd = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rad;
                if (sd > 0.5f)
                    continue;
                BlendPx(x, y, new Color32(255, 255, 255, sd > -0.9f ? (byte)64 : (byte)20));
            }
        }
    }

    private void BlendPx(int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= _mapW || y >= _mapH)
            return;
        float a = c.a / 255f;
        if (a <= 0f)
            return;
        int i = y * _mapW + x;
        Color32 d = _mapPx[i];
        float da = d.a / 255f;
        float oa = a + da * (1f - a);
        if (oa <= 0f)
            return;
        _mapPx[i] = new Color32(
            (byte)((c.r * a + d.r * da * (1f - a)) / oa),
            (byte)((c.g * a + d.g * da * (1f - a)) / oa),
            (byte)((c.b * a + d.b * da * (1f - a)) / oa),
            (byte)(oa * 255f + 0.5f));
    }

    private static Color32 ToC32(Color c, float alpha)
        => new Color32((byte)Mathf.Clamp(c.r * 255f, 0f, 255f), (byte)Mathf.Clamp(c.g * 255f, 0f, 255f), (byte)Mathf.Clamp(c.b * 255f, 0f, 255f), (byte)Mathf.Clamp(alpha * 255f, 0f, 255f));

    private void Marker(Vector2 c, float sc, Color col, string ch)
    {
        float s = 13f * sc;
        Dot(c, s + 4f * sc, Pane.A(Ui.Black, 0.7f));
        Dot(c, s, col);
        _chip.normal.textColor = Ui.White;
        GUI.Label(Ui.R(c.x - s / 2f, c.y - s / 2f - 1f, s, s), ch, _chip);
    }

    private static string EvLetter(byte t) => t switch
    {
        (byte)Rt.Kill => "K",
        (byte)Rt.Vent => "V",
        (byte)Rt.Report => "R",
        (byte)Rt.Shift => "S",
        (byte)Rt.Protect => "P",
        _ => "",
    };

    private static bool PosAt(List<Pt> list, float t, out Vector2 pos)
    {
        pos = default;
        int n = list.Count;
        if (n == 0)
            return false;
        if (t <= list[0].T)
        {
            pos = list[0].P;
            return true;
        }
        if (t >= list[n - 1].T)
        {
            pos = list[n - 1].P;
            return true;
        }
        for (int i = 0; i < n - 1; i++)
        {
            if (t >= list[i].T && t <= list[i + 1].T)
            {
                float span = list[i + 1].T - list[i].T;
                Vector2 a = list[i].P, b = list[i + 1].P;
                if (span <= 0.0001f || (b - a).sqrMagnitude > 9f)
                {
                    pos = a;
                    return true;
                }
                float u = (t - list[i].T) / span;
                pos = a + (b - a) * u;
                return true;
            }
        }
        pos = list[n - 1].P;
        return true;
    }

    private void CycleFocus()
    {
        var ids = new List<byte>(_paths.Keys);
        ids.Sort();
        if (ids.Count == 0)
        {
            _focus = 255;
            return;
        }
        if (_focus == 255)
        {
            _focus = ids[0];
            return;
        }
        int idx = ids.IndexOf(_focus);
        _focus = (idx < 0 || idx >= ids.Count - 1) ? (byte)255 : ids[idx + 1];
    }

    private static string NameById(byte id)
    {
        int total = PlayerControl.AllPlayerControls.Count;

        for (int i = 0; i < total; i++)
        {
            PlayerControl pc = PlayerControl.AllPlayerControls[i];

            if (pc != null && pc.PlayerId == id && pc.Data != null)
                return pc.Data.PlayerName;
        }
        return "#" + id;
    }

    private static string Trunc(string s, int n) => string.IsNullOrEmpty(s) ? "" : (s.Length > n ? s.Substring(0, n) : s);

    private static bool Bounds()
    {
        int map = NocturneNav.CurrentMapId();
        RadarGeo geo = NocturneRadar.Geometry() ? NocturneRadar._geo : null;
        bool fresh = geo != null && geo != _geo;
        if (map != _bmap || fresh)
            _geo = geo;
        if (map == _bmap && _min.x <= _max.x && !fresh && (geo != null || Time.unscaledTime < _geoAt))
            return true;
        _geoAt = Time.unscaledTime + 0.5f;

        if (_geo != null && _geo.Polys.Count > 0)
        {
            Vector2 pad = (_geo.Max - _geo.Min) * 0.03f + Ui.One2 * 0.5f;
            _min = _geo.Min - pad;
            _max = _geo.Max + pad;
            _rooms.Clear();
            _bmap = map;
            return true;
        }

        Vector2 min = Ui.V(float.MaxValue, float.MaxValue), max = Ui.V(float.MinValue, float.MinValue);
        var rooms = new List<(Vector2 mn, Vector2 mx)>();
        ShipStatus s = ShipStatus.Instance;
        if (s != null && s.AllRooms != null)
        {
            var ar = s.AllRooms;
            for (int i = 0; i < ar.Length; i++)
            {
                Collider2D c = ar[i] != null ? ar[i].roomArea : null;
                if (c == null) continue;
                Bounds b = c.bounds;
                Vector2 rmn = Ui.V(b.min.x, b.min.y), rmx = Ui.V(b.max.x, b.max.y);
                Grow(ref min, ref max, rmn);
                Grow(ref min, ref max, rmx);
                rooms.Add((rmn, rmx));
            }
        }
        if (min.x > max.x)
            return false;
        Vector2 pad2 = (max - min) * 0.03f + Ui.One2 * 0.5f;
        _min = min - pad2;
        _max = max + pad2;
        _bmap = map;
        _rooms.Clear();
        _rooms.AddRange(rooms);
        return true;
    }

    private static void Grow(ref Vector2 min, ref Vector2 max, Vector2 v)
    {
        if (v.x < min.x)
            min.x = v.x;
        if (v.y < min.y)
            min.y = v.y;
        if (v.x > max.x)
            max.x = v.x;
        if (v.y > max.y)
            max.y = v.y;
    }

    private static Vector2 Map(Vector2 w, Rect r)
    {
        float tx = (w.x - _min.x) / Ui.Max(0.01f, _max.x - _min.x);
        float ty = (w.y - _min.y) / Ui.Max(0.01f, _max.y - _min.y);
        return Ui.V(r.m_XMin + tx * r.m_Width, r.m_YMin + (1f - ty) * r.m_Height);
    }

    private static Color PlayerColor(int id)
    {
        if (Palette.PlayerColors != null && id >= 0 && id < Palette.PlayerColors.Length)
        {
            Color32 c = Palette.PlayerColors[id];
            return Ui.C(c.r / 255f, c.g / 255f, c.b / 255f, 1f);
        }
        return Ui.White;
    }

    private static Color EvColor(byte t) => t switch
    {
        (byte)Rt.Kill => Ui.C(0.95f, 0.25f, 0.25f, 1f),
        (byte)Rt.Vent => Ui.C(0.6f, 0.6f, 0.65f, 1f),
        (byte)Rt.Report => Ui.C(0.30f, 0.55f, 1f, 1f),
        (byte)Rt.Shift => Ui.C(0.75f, 0.4f, 1f, 1f),
        (byte)Rt.Protect => Ui.C(0.35f, 0.85f, 0.5f, 1f),
        (byte)Rt.Sabotage => Ui.C(1f, 0.5f, 0.12f, 1f),
        (byte)Rt.Meeting => Ui.C(1f, 0.85f, 0.25f, 1f),
        _ => Ui.White,
    };

    private static void Dot(Vector2 c, float s, Color col)
        => NocturneStyle.FillRounded(Ui.R(c.x - s / 2f, c.y - s / 2f, s, s), col, Ui.Max(1, (int)(s / 2f)));

    private static Vector2 Catmull(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    private static void Line(Vector2 a, Vector2 b, Color col, float w)
    {
        float dx = b.x - a.x, dy = b.y - a.y;
        float len = Ui.Sqrt(dx * dx + dy * dy);
        if (len < 0.5f) return;
        Matrix4x4 m = GUI.matrix;
        GUIUtility.RotateAroundPivot(Ui.Atan2(dy, dx) * Mathf.Rad2Deg, a);
        NocturneStyle.Fill(Ui.R(a.x - w * 0.5f, a.y - w * 0.5f, len + w, w), col);
        GUI.matrix = m;
    }

    private void Drag(Event e, Rect head)
    {
        if (e == null)
            return;
        if (e.type == EventType.MouseDown && e.button == 0 && Ui.In(head, e.mousePosition))
        {
            _drag = true;
            _grab = e.mousePosition - Ui.V(_win.m_XMin, _win.m_YMin);
            e.Use();
        }
        else if (_drag && e.type == EventType.MouseDrag)
        {
            _win.m_XMin = e.mousePosition.x - _grab.x;
            _win.m_YMin = e.mousePosition.y - _grab.y;
            e.Use();
        }
        else if (_drag && e.type == EventType.MouseUp)
            _drag = false;
    }

    private static bool Hover(Rect r) => Event.current != null && Ui.In(r, Event.current.mousePosition);

    private void Build()
    {
        if (_built)
            return;
        _built = true;
        _title = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = true };
        _chip = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
        _muted = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
        _sub = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleLeft };
        _brand = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = true };
        _ver = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _filt = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        _empty = Pane.Label(13, FontStyle.Bold, TextAnchor.MiddleCenter);
        _hint = Pane.Label(11, FontStyle.Normal, TextAnchor.UpperCenter, true);
    }
}
