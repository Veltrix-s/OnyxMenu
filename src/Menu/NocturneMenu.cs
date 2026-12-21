using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using BepInEx.Configuration;
using Il2CppInterop.Runtime.Attributes;
using InnerNet;
using UnityEngine;

namespace Nocturne;

public sealed partial class NocturneMenu : MonoBehaviour
{
    private const float FullH = 610f;
    private const float MinW = 720f;
    private const float HeaderH = 44f;
    private const float RowH = 34f;
    private const float FooterH = 12f;
    private const float CompactW = 400f;
    private const float CompactH = 380f;
    private const float CompactMinW = 360f;
    private const float CompactMaxW = 520f;
    private const float CompactMinH = 300f;
    private const float CompactHeaderH = 38f;
    private const float CompactTabsH = 34f;

    private static float SliderHeight => NocturneStyle.Lite ? 46f : 50f;

    private struct TabDef
    {
        public NocturneIcon Icon;
        public string Ru;
        public string En;
        public TabDef(NocturneIcon icon, string ru, string en)
        {
            Icon = icon;
            Ru = ru;
            En = en;
        }
        public string Name => NocturneText.T(Ru, En);
    }

    private static readonly TabDef[] Tabs =
    {
        new TabDef(NocturneIcon.Home, "Главная", "Home"),
        new TabDef(NocturneIcon.Sparkle, "Удобства", "QoL"),
        new TabDef(NocturneIcon.Door, "Лобби", "Lobby"),
        new TabDef(NocturneIcon.Eye, "Визуальные", "Visual"),
        new TabDef(NocturneIcon.Crew, "Игроки", "Players"),
        new TabDef(NocturneIcon.Bolt, "Читы", "Cheats"),
        new TabDef(NocturneIcon.Shield, "Защита", "Guard"),
        new TabDef(NocturneIcon.Badge, "Спуф", "Spoof"),
        new TabDef(NocturneIcon.Crown, "Хост", "Host"),
    };

    private static readonly string[] MapsShort = { "Skeld", "Mira HQ", "Polus", "Dleks", "Airship", "Fungle" };
    private static readonly string[] MapsFull = { "The Skeld", "MIRA HQ", "Polus", "dlekS", "Airship", "Fungle" };
    private static readonly string[] MapsAlt = { "The Skeld", "Mira HQ", "Polus", "dlekS", "Airship", "The Fungle" };
    private static readonly string[] BmVals = { "Disabled", "Horse", "Seeker", "Long", "LongHorse" };

    private static readonly string[] KillAnimRu = { "По умолчанию", "Удар", "Язык", "Выстрел", "Шея", "RHM", "Оборотень", "Гадюка" };
    private static readonly string[] KillAnimEn = { "Default", "Stab", "Tongue", "Shoot", "Neck", "RHM", "Werewolf", "Viper" };

    private static readonly string[] VentModesRu = { "Все", "Только мирные", "Только преды", "Никто" };
    private static readonly string[] VentModesEn = { "Everyone", "Crew only", "Impostors only", "Nobody" };

    private static readonly string[] DistsRu = { "Короткая", "Средняя", "Длинная" };
    private static readonly string[] DistsEn = { "Short", "Medium", "Long" };

    private static readonly string[] TaskBarsRu = { "Постоянно", "Только собрания", "Скрыто" };
    private static readonly string[] TaskBarsEn = { "Always", "Meetings only", "Hidden" };

    private static readonly string[] WeatherRu = { "Выкл", "Снег", "Дождь", "Листопад", "Конфетти", "Летучие мыши", "Светлячки", "Туман", "Угли", "Звездопад", "Сакура", "Пепел", "Пузыри", "Пыльца", "Гроза", "Звёздная пыль", "Неон", "Метель", "Северное сияние", "Перья", "Бабочки", "Шары", "Фейерверк" };
    private static readonly string[] WeatherEn = { "Off", "Snow", "Rain", "Leaves", "Confetti", "Bats", "Fireflies", "Fog", "Embers", "Meteors", "Sakura", "Ash", "Bubbles", "Pollen", "Storm", "Stardust", "Neon", "Blizzard", "Aurora", "Feathers", "Butterflies", "Balloons", "Fireworks" };

    private static readonly string[] OcWhereRu = { "Лобби и матч", "Только матч", "Только лобби" };
    private static readonly string[] OcWhereEn = { "Lobby and match", "Match only", "Lobby only" };

    private static readonly string[] NoModesRu = { "Радуга", "По роли", "Цвет игрока" };
    private static readonly string[] NoModesEn = { "Rainbow", "By role", "Player color" };

    private static readonly string[] BmDispRu = { "Выкл", "Лошадь", "Сикер", "Длинный", "Длинная лошадь" };
    private static readonly string[] BmDispEn = { "Off", "Horse", "Seeker", "Long", "Long horse" };

    private static readonly string[] FrameSysRu = { "Sabotage (надёжно)", "Reactor (16 или 128)", "Электрика (>5)" };
    private static readonly string[] FrameSysEn = { "Sabotage (reliable)", "Reactor (16 or 128)", "Electrical (>5)" };
    private static readonly SystemTypes[] FrameSysVals = { SystemTypes.Sabotage, SystemTypes.Reactor, SystemTypes.Electrical };

    private static readonly string[] FormNamesRu =
    {
        "Линия", "Круг", "Треугольник", "Звезда", "Сердце", "Ромб", "Спираль", "Крест", "Волна", "Дракон",
        "Персонаж", "Бесконечность", "Стрела", "Корона", "Молния", "Цветок", "Полумесяц", "Клевер", "Ёлка",
        "Квадрат", "Смайл", "Бабочка", "Солнце", "Пятиугольник", "Икс", "Сетка", "Пакман", "Атом", "Нота",
        "Знак вопроса", "Пульс"
    };

    private static readonly string[] FormNamesEn =
    {
        "Line", "Circle", "Triangle", "Star", "Heart", "Diamond", "Spiral", "Cross", "Wave", "Dragon",
        "Character", "Infinity", "Arrow", "Crown", "Lightning", "Flower", "Crescent", "Clover", "Tree",
        "Square", "Smiley", "Butterfly", "Sun", "Pentagon", "X", "Grid", "Pacman", "Atom", "Note",
        "Question", "Heartbeat"
    };

    internal static bool Opened;
    internal static bool Typing;
    internal static bool ToggleRequest;

    private bool _open;
    private bool _compact;
    private int _tab;
    private int _slider;
    private ConfigEntryBase _sliderEntry;
    private readonly HashSet<int> _roleOpen = new HashSet<int>();
    private string _presetName = "";
    private float _scroll;
    private float _scrollPending;
    private float _scrollGoal;
    private float _scrollSeen;
    private float _wheel;
    private bool _subPinned;
    private float _maxScroll;
    private float _viewH;
    private bool _scrollGrab;
    private float _scrollLastY;
    private bool _scrollMoved;
    private float _h = FullH;
    private float _fullW = 720f;
    private float _fullH = FullH;
    private int _resize;
    private Rect _window = Ui.R(300f, 110f, 720f, FullH);
    private bool _mobileCentered;

    private bool _built;
    private int _themeBuilt = -1;
    private GUIStyle _gradient;
    private GUIStyle _brand;
    private GUIStyle _verPill;
    private GUIStyle _secTitle;
    private GUIStyle _subTitle;
    private GUIStyle _railGroup;
    private GUIStyle _railLabel;
    private GUIStyle _railOn;
    private GUIStyle _favStar;
    private GUIStyle _cardTitle;
    private GUIStyle _rowLabel;
    private GUIStyle _wrapLabel;
    private GUIStyle _value;
    private GUIStyle _valueC;
    private GUIStyle _valueClip;
    private GUIStyle _muted;
    private GUIStyle _mutedClip;
    private GUIStyle _searchHint;
    private GUIStyle _searchText;
    private GUIStyle _btnLabel;
    private GUIStyle _centerMuted;
    private GUIStyle _arrow;
    private GUIStyle _smallBtn;
    private GUIStyle _cardVal;
    private GUIStyle _cardValClip;
    private GUIStyle _tabOn;
    private GUIStyle _tabOff;
    private GUIStyle _rowName;
    private GUIStyle _rowSel;
    private GUIStyle _rowInfo;
    private GUIStyle _invisible;
    private readonly HashSet<GUIStyle> _flat = new HashSet<GUIStyle>();
    private GUIStyle _keyBadge;
    private GUIStyle _star;

    private readonly List<ClientData> _guardClients = new List<ClientData>();
    private readonly List<PlayerControl> _roleClients = new List<PlayerControl>();
    private readonly List<PlayerControl> _immPlayers = new List<PlayerControl>();
    private readonly List<PlayerControl> _shieldPlayers = new List<PlayerControl>();
    private readonly List<QuickItem> _searchHits = new List<QuickItem>();
    private readonly List<SearchCard> _searchCards = new List<SearchCard>();
    private readonly List<FavItem> _searchFeat = new List<FavItem>();
    private int _pendJumpTab = -1;
    private string _pendJumpTitle;
    private string _flashKey;
    private float _flashUntil;
    private float _nextIndexFlush;
    private int _outfitPickSlot = -1;
    private string _cloneText = "";
    private string _netText = "";
    private byte _netSrc = 255;
    private readonly List<PlayerControl> _netPick = new List<PlayerControl>();
    private string _nickText = "";
    private string _srvIp;
    private string _srvPort;
    private string _platformText = "";
    private string _fcText;
    private string _lobbySearch;
    private int _mapSel;
    private string _chatSend = "";
    private string _qcChain = "";
    private bool _qcWordListOpen;
    private string[] _qcWords;
    private string _qcTemplate = "";
    private string _qcTemplateB = "";
    private bool _qcDupSelf = true;
    private int _frameSystemIdx;
    private int _frameValue;

    private static PlayerControl PlayerByIdText(string idText)
        => byte.TryParse((idText ?? "").Trim(), out byte pid) ? Utils.ById(pid) : null;

    private string _search = "";
    private string _searchDone;
    private string _textFocus;
    private bool _wasTyping;

    private bool _rebinding;
    private ConfigEntry<KeyCode> _rebindTarget;
    private int _modSeen;
    internal static bool Rebinding;

    private float _openAt = -1f;
    private float _closeAt = -1f;
    private float _fade = 1f;
    private int _press;
    private float _pressAt;

    private const float OpenK = 260f;
    private const float OpenC = 17.5f;
    private const float CloseK = 620f;
    private const float CloseC = 52.3f;
    private const float EnterLen = 1f;
    private const float ZoomLen = 0.7f;
    private const float CascadeLen = 0.5f;
    private const float CascadeOff = -100f;
    private float _tabAnimAt = -1f;
    private float _tabLag;
    private float _cascade = CascadeOff;
    private float _flare;
    private float _bgScale = 1f;
    private float _ax;
    private float _av;
    private float _enterAge = 99f;
    private int _railIdx;
    private string _titleNow, _titleOld, _blurbNow, _blurbOld;
    private float _titleAt = -10f;
    private int _cardIdx;
    private Color _baseTint;
    private readonly Rect[] _subPill = new Rect[12];
    private float _railSelOff = -1f;
    private float _tabSelOff = -1f;
    private readonly int[] _subTab = new int[12];
    private int _cardGrp = -1;
    private readonly Dictionary<object, float> _pillAnim = new Dictionary<object, float>();
    private readonly Dictionary<object, float> _pillVel = new Dictionary<object, float>();

    private static Vector2 M => NocturneStyle.Mouse;

    private static int _mobile = -1;
    private static bool Mobile
    {
        get
        {
            if (_mobile < 0)
            {
                _mobile = Application.isMobilePlatform ? 1 : 0;
            }
            return _mobile == 1;
        }
    }

    public void OnApplicationQuit() => NocturneConfig.Flush();

    public void Update()
    {
        if ((_slider != 0 || _sliderEntry != null) && !Input.GetMouseButton(0))
        {
            _slider = 0;
            _sliderEntry = null;
        }

        NocturneConfig.Tick();
        Prof.Tick();
        float t = Time.unscaledTime;
        if (t > _nextIndexFlush)
        {
            _nextIndexFlush = t + 2f;
            FavSync();
        }

        bool menuKey = NocturneKeys.Down(NocturneConfig.MenuKey);
        bool fallbackKey = Input.GetKeyDown(KeyCode.Delete) && !UiInput.Typing;
        if (!_rebinding && (menuKey || fallbackKey))
        {
            if (_open && _closeAt < 0f)
                RequestClose();
            else
                Open();
        }
        if (ToggleRequest)
        {
            ToggleRequest = false;
            if (!_rebinding)
            {
                if (_open && _closeAt < 0f)
                    RequestClose();
                else
                    Open();
            }
        }
        if (!_rebinding && _open && _closeAt < 0f && Input.GetKeyDown(KeyCode.Escape))
        {
            if (!string.IsNullOrEmpty(_search))
            {
                _search = string.Empty;
                _scroll = 0f;
                _scrollPending = 0f;
            }
            else
                RequestClose();
        }
        Opened = _open;

        bool typing = _open && _closeAt < 0f && _textFocus != null;
        Typing = typing;
        if (typing)
            SetMoveable(false);
        else if (_wasTyping)
            SetMoveable(true);
        _wasTyping = typing;
    }

    private bool _posLoaded;

    private void Open()
    {
        if (!_posLoaded)
        {
            _posLoaded = true;
            LoadWindow();
        }
        bool resume = _open;
        if (!resume)
        {
            _ax = 0f;
            _av = 0f;
        }
        _open = true;
        _openAt = resume ? -1f : Time.unscaledTime;
        _tabAnimAt = _openAt;
        _tabLag = 0.12f;
        _closeAt = -1f;
        _mobileCentered = false;
        Input.simulateMouseWithTouches = true;
    }

    private void LoadWindow()
    {
        float x = NocturneConfig.MenuX.Value;
        float y = NocturneConfig.MenuY.Value;
        float w = NocturneConfig.MenuW.Value;
        float h = NocturneConfig.MenuH.Value;
        if (x >= 0f && y >= 0f && w >= MinW && h >= FullH)
        {
            _window = Ui.R(x, y, w, h);
            _h = h;
            _fullW = w;
            _fullH = h;
        }

        if (NocturneConfig.MenuCompact != null && NocturneConfig.MenuCompact.Value)
        {
            _compact = true;
            _window.m_Width = CompactW;
            _h = CompactH;
            _window.m_Height = CompactH;
        }
    }

    private void SaveWindow()
    {
        if (Mobile)
            return;

        if (!_compact)
        {
            _fullW = _window.m_Width;
            _fullH = _h;
        }

        if (Ui.Abs(NocturneConfig.MenuX.Value - _window.m_XMin) > 0.5f)
            NocturneConfig.MenuX.Value = _window.m_XMin;
        if (Ui.Abs(NocturneConfig.MenuY.Value - _window.m_YMin) > 0.5f)
            NocturneConfig.MenuY.Value = _window.m_YMin;
        if (Ui.Abs(NocturneConfig.MenuW.Value - _fullW) > 0.5f)
            NocturneConfig.MenuW.Value = _fullW;
        if (Ui.Abs(NocturneConfig.MenuH.Value - _fullH) > 0.5f)
            NocturneConfig.MenuH.Value = _fullH;
        if (NocturneConfig.MenuCompact != null && NocturneConfig.MenuCompact.Value != _compact)
            NocturneConfig.MenuCompact.Value = _compact;
    }

    private void RequestClose()
    {
        _slider = 0;
        _sliderEntry = null;
        if (_open && _closeAt < 0f)
        {
            _closeAt = Time.unscaledTime;
            EndRebind();
        }
    }

    private void SetTab(int nt)
    {
        if (nt == _tab)
            return;
        _tab = nt;
        _tabAnimAt = Time.unscaledTime;
        _tabLag = 0f;
        _scroll = 0f;
        _scrollPending = 0f;
    }

    private static float SmoothSat(float t)
    {
        t = Ui.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private float Ent(float delay, float len)
    {
        if (_enterAge > 50f)
            return 1f;
        float i = 1f - Ui.Clamp01((_enterAge - delay) / len);
        return 1f - i * i * i;
    }

    private float Pop(float delay, float len)
    {
        if (_enterAge > 50f)
            return 1f;
        float tb = Ui.Clamp01((_enterAge - delay) / len) - 1f;
        return 1f + 2.7f * tb * tb * tb + 1.7f * tb * tb;
    }

    private static Color Dim(float k)
    {
        Color prev = NocturneStyle.Tint;
        if (k < 0.999f)
            NocturneStyle.Tint = Ui.C(prev.r, prev.g, prev.b, prev.a * k);
        return prev;
    }

    private static int RectId(Rect r) => (Ui.RoundToInt(r.m_XMin) * 73856093) ^ (Ui.RoundToInt(r.m_YMin) * 19349663) ^ (Ui.RoundToInt(r.m_Width) * 83492791);

    private float PressK(int id)
    {
        if (_press != id)
            return 1f;
        float t = (NocturneStyle.Now - _pressAt) / 0.13f;
        if (t >= 1f)
        {
            _press = 0;
            return 1f;
        }
        return Ui.Lerp(0.97f, 1f, SmoothSat(t));
    }

    private void Pressed(Rect r, int id)
    {
        Event e = NocturneStyle.Ev;
        if (e != null && NocturneStyle.Is(EventType.MouseDown) && Ui.In(r, NocturneStyle.Mouse))
        {
            _press = id;
            _pressAt = Time.unscaledTime;
        }
    }

    private static void SetMoveable(bool value)
    {
        if (PlayerControl.LocalPlayer != null)
            PlayerControl.LocalPlayer.moveable = value;
    }

    internal void DrawGui()
    {
        if (!_open)
            return;

        Build();
        RefreshAccentStyles(NocturneStyle.Current.Accent);
        HandleRebindCapture();

        int sw = Screen.width;
        int sh = Screen.height;
        float baseS = Mobile
            ? Ui.Clamp(sh / 850f, 0.8f, 2.4f)
            : Ui.Clamp(sh / 1080f, 0.72f, 2.1f);
        float s = Ui.Clamp(baseS * NocturneConfig.MenuScale.Value, 0.5f, 3.2f);
        if (!Mobile)
            s = Ui.Min(s, Ui.Min(sw / (MinW + 24f), sh / (FullH + 24f)));
        Matrix4x4 prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(Ui.V3(s, s, 1f));
        NocturneStyle.Sync();
        float vw = sw / s;
        float vh = sh / s;

        float now = NocturneStyle.Now;
        bool closing = _closeAt >= 0f;
        if (NocturneStyle.Painting)
        {
            float k = closing ? CloseK : OpenK;
            float c = closing ? CloseC : OpenC;
            float goal = closing ? 0f : 1f;
            int steps = NocturneStyle.Dt > 0.02f ? 3 : 1;
            float hs = NocturneStyle.Dt / steps;
            for (int i = 0; i < steps; i++)
            {
                _av += (k * (goal - _ax) - c * _av) * hs;
                _ax += _av * hs;
            }
        }

        if (closing && (_ax <= 0.02f || now - _closeAt > 0.7f))
        {
            _open = false;
            _closeAt = -1f;
            _openAt = -1f;
            _ax = 0f;
            _av = 0f;
            NocturneMenuBg.Zoom = 1f;
            GUI.matrix = prevMatrix;
            return;
        }

        float lean = Ui.Clamp01(_ax * 1.35f);
        float fade = lean * lean * (3f - 2f * lean);
        float xs = Ui.Min(_ax, 1.12f);
        float veil = Ui.Clamp01(_ax);
        float scale = 0.935f + 0.065f * xs;
        float lift = (1f - xs) * 26f;
        if (closing)
        {
            scale = 1f;
            lift = (1f - xs) * 12f;
        }
        float zoom = 1f;
        _flare = 0f;
        _enterAge = 99f;
        if (_openAt >= 0f)
        {
            float age = now - _openAt;
            float z = 1f - Ui.Clamp01(age / ZoomLen);
            zoom = 1f + 0.07f * z * z * z * veil;
            if (!closing)
            {
                _enterAge = age;
                float fl = 1f - Ui.Clamp01(age / 0.5f);
                _flare = fl * fl;
            }
            if (age >= EnterLen)
                _openAt = -1f;
        }
        _fade = fade;
        NocturneMenuBg.Zoom = zoom;

        bool plain = NocturneConfig.LiteMenu != null && NocturneConfig.LiteMenu.Value;
        bool veilOn = !_compact && (NocturneConfig.MenuVeil == null || NocturneConfig.MenuVeil.Value);
        NocturneStyle.Lazy = !plain;
        if (veilOn)
            NocturneStyle.Fill(Ui.R(0f, 0f, vw, vh), Ui.C(0.02f, 0.02f, 0.022f, 0.34f * veil));

        if (Mobile)
            CenterWindow(vw, vh);
        else
        {
            ClampWindow(vw, vh);
            if (fade >= 1f)
                HandleResize(vw, vh);
        }
        Patches.MouseShield.Cover(Ui.R(_window.m_XMin - 8f, _window.m_YMin - 8f, _window.m_Width + 16f, _window.m_Height + 16f));

        Color prevColor = NocturneStyle.Tint;
        NocturneStyle.Tint = Ui.C(1f, 1f, 1f, fade);

        Rect shown = _window;
        _bgScale = 1f;
        if (!plain)
        {
            shown.m_YMin += Ui.Round(lift);
            _bgScale = scale;
        }

        GUI.BeginGroup(shown);
        NocturneStyle.Sync();
        DrawWindow();
        GUI.EndGroup();
        NocturneStyle.Sync();
        HandleWindowDrag(vw, vh);

        NocturneStyle.Lazy = false;
        NocturneStyle.Tint = prevColor;
        GUI.matrix = prevMatrix;
    }

    private int _winDrag;
    private Vector2 _winDragOff;

    private void HandleWindowDrag(float vw, float vh)
    {
        Event e = NocturneStyle.Ev;
        if (e == null || _resize != 0)
            return;
        var header = Ui.R(_window.m_XMin, _window.m_YMin, _window.m_Width, _compact ? CompactHeaderH : HeaderH);
        if (NocturneStyle.Is(EventType.MouseDown) && e.button == 0 && Ui.In(header, NocturneStyle.Mouse))
        {
            _winDrag = 1;
            _winDragOff = Ui.V(NocturneStyle.Mouse.x - _window.m_XMin, NocturneStyle.Mouse.y - _window.m_YMin);
            e.Use();
        }
        else if (_winDrag == 1 && NocturneStyle.Is(EventType.MouseDrag))
        {
            _window.m_XMin = Ui.Clamp(NocturneStyle.Mouse.x - _winDragOff.x, 0f, Ui.Max(0f, vw - _window.m_Width));
            _window.m_YMin = Ui.Clamp(NocturneStyle.Mouse.y - _winDragOff.y, 0f, Ui.Max(0f, vh - _window.m_Height));
            e.Use();
        }
        else if (_winDrag == 1 && NocturneStyle.Is(EventType.MouseUp))
        {
            _winDrag = 0;
            SaveWindow();
            e.Use();
        }
    }

    private const int RzL = 1, RzR = 2, RzT = 4, RzB = 8;

    private void HandleResize(float vw, float vh)
    {
        Event e = NocturneStyle.Ev;
        if (e == null)
            return;

        if (NocturneStyle.Is(EventType.MouseDown) && e.button == 0)
        {
            Vector2 m = NocturneStyle.Mouse;
            bool inX = m.x >= _window.m_XMin - 8f && m.x <= Ui.Right(_window) + 8f;
            bool inY = m.y >= _window.m_YMin - 8f && m.y <= Ui.Bottom(_window) + 8f;
            int dir = 0;
            if (!_compact && inY && Ui.Abs(m.x - _window.m_XMin) <= 8f)
                dir |= RzL;
            if (inY && Ui.Abs(m.x - Ui.Right(_window)) <= 8f)
                dir |= RzR;
            if (!_compact && inX && Ui.Abs(m.y - _window.m_YMin) <= 8f)
                dir |= RzT;
            if (inX && Ui.Abs(m.y - Ui.Bottom(_window)) <= 8f)
                dir |= RzB;
            if (dir != 0)
            {
                _resize = dir;
                e.Use();
            }
        }
        else if (_resize != 0 && NocturneStyle.Is(EventType.MouseDrag))
        {
            Vector2 m = NocturneStyle.Mouse;
            float minW = _compact ? CompactMinW : MinW;
            float minH = _compact ? CompactMinH : FullH;
            float maxW = _compact ? CompactMaxW : vw - _window.m_XMin;

            if ((_resize & RzR) != 0)
                _window.m_Width = Ui.Clamp(m.x - _window.m_XMin, minW, Ui.Max(minW, Ui.Min(maxW, vw - _window.m_XMin)));
            if ((_resize & RzB) != 0)
                _h = Ui.Clamp(m.y - _window.m_YMin, minH, Ui.Max(minH, vh - _window.m_YMin));
            if ((_resize & RzL) != 0)
            {
                float right = _window.m_XMin + _window.m_Width;
                float nx = Ui.Clamp(m.x, 0f, right - minW);
                _window.m_XMin = nx;
                _window.m_Width = right - nx;
            }
            if ((_resize & RzT) != 0)
            {
                float bottom = _window.m_YMin + _h;
                float ny = Ui.Clamp(m.y, 0f, bottom - minH);
                _window.m_YMin = ny;
                _h = bottom - ny;
            }
            e.Use();
        }
        else if (_resize != 0 && NocturneStyle.Is(EventType.MouseUp))
        {
            _resize = 0;
            SaveWindow();
            e.Use();
        }
    }

    private void CenterWindow(float vw, float vh)
    {
        float w = _compact ? CompactW : Ui.Clamp(840f, MinW, vw);
        float bodyH = _compact ? CompactH : Ui.Clamp(vh * 0.9f, Ui.Min(320f, vh), FullH);
        _window.m_Width = w;
        _h = bodyH;
        _window.m_Height = bodyH;
        if (!_mobileCentered)
        {
            _mobileCentered = true;
            _window.m_XMin = Ui.Max(0f, (vw - w) * 0.5f);
            _window.m_YMin = Ui.Max(0f, (vh - _window.m_Height) * 0.5f);
        }
        _window.m_XMin = Ui.Clamp(_window.m_XMin, 0f, Ui.Max(0f, vw - _window.m_Width));
        _window.m_YMin = Ui.Clamp(_window.m_YMin, 0f, Ui.Max(0f, vh - _window.m_Height));
    }

    private void ClampWindow(float vw, float vh)
    {
        float minW = _compact ? CompactMinW : MinW;
        float minH = _compact ? CompactMinH : FullH;
        float maxW = _compact ? CompactMaxW : Ui.Max(minW, vw);
        _window.m_Width = Ui.Clamp(_window.m_Width, minW, Ui.Max(minW, Ui.Min(maxW, vw)));
        _h = Ui.Clamp(_h, minH, Ui.Max(minH, vh));
        _window.m_Height = _h;
        _window.m_XMin = Ui.Clamp(_window.m_XMin, 0f, Ui.Max(0f, vw - _window.m_Width));
        _window.m_YMin = Ui.Clamp(_window.m_YMin, 0f, Ui.Max(0f, vh - _window.m_Height));
    }

    private void ApplyCompact(bool on)
    {
        if (_compact == on)
            return;

        if (on)
        {
            _fullW = _window.m_Width;
            _fullH = _h;
            _compact = true;
            _window.m_Width = CompactW;
            _h = CompactH;
            _scroll = 0f;
            _scrollGoal = 0f;
            _scrollPending = 0f;
        }
        else
        {
            _compact = false;
            _window.m_Width = _fullW;
            _h = _fullH;
        }

        _window.m_Height = _h;
        _resize = 0;
        _winDrag = 0;
        SaveWindow();
    }

    private string SectionName()
    {
        if (_tab == FavTab)
            return NocturneText.T("Избранное", "Favorites");
        if (_tab < Tabs.Length)
            return Tabs[_tab].Name;
        return NocturneText.T("Настройки", "Settings");
    }

    private float _areaX;
    private float _areaY;

    [HideFromIl2Cpp]
    private void DrawHeader(float w, NocturnePalette p)
    {
        if (_compact)
        {
            Tc(_secTitle, p.Text);
            Lab(Ui.R(14f, 7f, w - 96f, 24f), SectionName(), _secTitle);
            var cxpB = Ui.R(w - 64f, 8f, 26f, 22f);
            var clcB = Ui.R(w - 34f, 8f, 26f, 22f);
            if (WindowButton(cxpB, NocturneIcon.Expand, p))
                ApplyCompact(false);
            if (WindowButton(clcB, NocturneIcon.Close, p))
                RequestClose();
            return;
        }

        if (NocturneStyle.Lite)
        {
            Tc(_brand, p.Text);
            Lab(Ui.R(14f, 10f, w - 90f, 24f), "NocturneMenu  v" + NocturnePlugin.PluginVersion, _brand);
            var lminB = Ui.R(w - 64f, 11f, 26f, 22f);
            var lcloseB = Ui.R(w - 34f, 11f, 26f, 22f);
            if (WindowButton(lminB, NocturneIcon.Minimize, p))
                ApplyCompact(!_compact);
            if (WindowButton(lcloseB, NocturneIcon.Close, p))
                RequestClose();
            NocturneStyle.Fill(Ui.R(0f, HeaderH - 1f, w, 1f), Pane.A(Ui.White, 0.12f));
            return;
        }

        float eBrand = Ent(0.04f, 0.3f);
        _brand.wordWrap = false;
        var brandR = Ui.R(Ui.Round(16f - 10f * (1f - eBrand)), 10f, 200f, 24f);
        Color keep = Dim(eBrand);
        Lab(brandR, NocturneHud.Title(), _brand);
        NocturneStyle.Restore(keep);

        float eChip = Ent(0.10f, 0.3f);
        keep = Dim(eChip);
        var ver = Ui.R(w - 130f, 11f + Ui.Round(-6f * (1f - eChip)), 58f, 22f);
        Skin.Glass(ver, 11);
        Tc(_verPill, p.Accent);
        Lab(ver, "v" + NocturnePlugin.PluginVersion, _verPill);
        NocturneStyle.Restore(keep);

        var minB = Ui.R(w - 64f, 11f, 26f, 22f);
        var closeB = Ui.R(w - 36f, 11f, 26f, 22f);
        keep = Dim(Ent(0.16f, 0.3f));
        if (WindowButton(minB, NocturneIcon.Minimize, p))
            ApplyCompact(!_compact);
        if (WindowButton(closeB, NocturneIcon.Close, p))
            RequestClose();
        NocturneStyle.Restore(keep);

        if (!NocturneMenuBg.Active)
            NocturneStyle.Fill(Ui.R(0f, HeaderH - 1f, w, 1f), Pane.A(Ui.White, 0.07f));
    }

    [HideFromIl2Cpp]
    private bool WindowButton(Rect r, NocturneIcon icon, NocturnePalette p)
    {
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
            if (NocturneStyle.Lite)
            {
                if (hover)
                    NocturneStyle.FillRounded(r, Pane.A(Ui.White, 0.07f), 7);
                Tc(_centerMuted, hover ? p.Text : p.Muted);
                Lab(r, icon == NocturneIcon.Close ? "✕" : "—", _centerMuted);
            }
            else
            {
                var disc = Ui.R(r.m_XMin + (r.m_Width - r.m_Height) * 0.5f, r.m_YMin, r.m_Height, r.m_Height);
                if (hover)
                    Skin.Lit(disc, 11);
                else
                    Skin.Glass(disc, 11);
                NocturneIcons.Draw(icon, Ui.R(r.m_XMin + r.m_Width / 2f - 7f, r.m_YMin + r.m_Height / 2f - 7f, 14f, 14f), hover ? p.Text : Pane.A(p.Text, 0.7f));
            }
            if (scaled)
                GUI.matrix = m;
        }

        return Btn(r);
    }

    private bool _inScroll;

    private bool Cull(float y, float h) => _inScroll && (y + h < -4f || y > _viewH + 4f);

    private bool RowCull(ref float y, float h, float step)
    {
        if (!Cull(y, h))
            return false;
        y += step;
        return true;
    }

    private readonly Dictionary<string, bool> _cardCollapsed = new Dictionary<string, bool>();
    private readonly HashSet<string> _knownCards = new HashSet<string>();
    private readonly Dictionary<string, string> _upperCache = new Dictionary<string, string>();

    private sealed class CountText
    {
        internal int N = -1;
        internal string Base;
        internal string Text;
    }

    private readonly Dictionary<string, CountText> _countText = new Dictionary<string, CountText>();

    private sealed class Memo
    {
        private long _key = long.MinValue;
        private bool _ru;
        internal string Text;

        internal bool Stale(long key)
        {
            bool ru = NocturneText.IsRussian;
            if (Text != null && key == _key && ru == _ru)
                return false;
            _key = key;
            _ru = ru;
            return true;
        }
    }

    private static long Pack(int a, int b) => ((long)a << 32) | (uint)b;

    private readonly Memo _banStat = new Memo(), _nickStat = new Memo(), _platStat = new Memo();
    private readonly Memo _dummyKey = new Memo(), _twinStat = new Memo();
    private readonly Memo _vkSel = new Memo(), _blindSel = new Memo(), _paintClear = new Memo();
    private readonly Memo _tasksLeft = new Memo(), _floodWait = new Memo(), _forceStat = new Memo(), _ventStat = new Memo(), _pickSlot = new Memo();
    private readonly Memo _favMissing = new Memo();
    private string _glitchLine;
    private float _glitchAt;

    private static bool Hid(Rect b) => b.m_YMin < -10000f;

    private void Grp(int g) => _cardGrp = g;

    private const int SettingsTab = 9;
    private const int FavTab = SettingsTab + 1;

    private enum FavKind
    {
        Bool, Float, Int, Cycle, Key
    }

    private sealed class FavItem
    {
        public FavKind Kind;
        public string Label;
        public readonly HashSet<string> Cards = new HashSet<string>();
        public string LastCard;
        public bool Live;
        public ConfigEntry<bool> B;
        public ConfigEntry<float> F;
        public ConfigEntry<int> I;
        public ConfigEntry<string> S;
        public ConfigEntry<KeyCode> K;
        public float Min, Max;
        public string Fmt;
        public string[] Vals, Disp;
    }

    private readonly Dictionary<string, FavItem> _favReg = new Dictionary<string, FavItem>();
    private readonly List<string> _favOrder = NocturneFavs.Order;
    private readonly HashSet<string> _favSet = NocturneFavs.Set;
    private string _curCard;

    private const int RecentMax = 8;
    private readonly List<string> _recent = new List<string>();
    private bool _recentLoaded;

    private static void FavLoad() => NocturneFavs.Load();

    private static void FavSave() => NocturneFavs.Save();

    private bool _favHydrated;
    private bool _favRu;
    private int _favRevision = -1;
    private int _searchRevision = -1;

    private static readonly Dictionary<ConfigEntryBase, string> _favKeys = new Dictionary<ConfigEntryBase, string>();

    private static readonly int[][] RailGroups =
    {
        new[] { 0, 2, 4 },
        new[] { 5, 3, 1, 8 },
        new[] { 6, 7 },
    };

    private int[] _railOrder;

    private static string GroupName(int g) => g switch
    {
        0 => NocturneText.T("Игра", "Game"),
        1 => NocturneText.T("Фичи", "Features"),
        _ => NocturneText.T("Система", "System"),
    };

    private readonly Dictionary<string, string> _cardKeys = new Dictionary<string, string>();
    private int _cardKeyTab = -1;

    private int _layCols = 1;
    private readonly float[] _layY = new float[3];
    private float _layX;
    private float _layW;

    private const float LayGap = 8f;

    private const float LayMinCol = 236f;

    private float CardW(float w) => _layCols > 1 ? LayColW() : w;

    private float RowPad => _layCols > 1 ? 60f : 74f;

    private float LayColW() => (_layW - (_layCols - 1) * LayGap) / _layCols;

    private static readonly string[] KickBanVals = { "Kick", "Ban" };
    private static readonly string[] VoteVals = { "Null", "Warn", "Kick", "Ban" };
    private static readonly string[] WarnKickBanVals = { "Warn", "Kick", "Ban" };
    private static string[] _kickBanDisp, _voteDisp, _warnKickBanDisp;
    private static bool _dispRu;

    private static void EnsureDisp()
    {
        bool ru = NocturneText.IsRussian;
        if (_kickBanDisp != null && ru == _dispRu)
            return;
        _dispRu = ru;
        _kickBanDisp = new[] { NocturneText.T("Кик", "Kick"), NocturneText.T("Бан", "Ban") };
        _voteDisp = new[] { NocturneText.T("Нулл", "Null"), NocturneText.T("Варн", "Warn"), NocturneText.T("Кик", "Kick"), NocturneText.T("Бан", "Ban") };
        _warnKickBanDisp = new[] { NocturneText.T("Варн", "Warn"), NocturneText.T("Кик", "Kick"), NocturneText.T("Бан", "Ban") };
    }

    private static string[] KickBanDisp
    {
        get
        {
            EnsureDisp();
            return _kickBanDisp;
        }
    }
    private static string[] VoteDisp
    {
        get
        {
            EnsureDisp();
            return _voteDisp;
        }
    }

    private static string[] WarnKickBanDisp
    {
        get
        {
            EnsureDisp();
            return _warnKickBanDisp;
        }
    }

    private static readonly string[] GuardSubsRu = { "Списки", "Фильтры", "Защита" };
    private static readonly string[] GuardSubsEn = { "Lists", "Filters", "Shield" };

    private void ReserveSelectedColor()
    {
        PlayerControl sel = NocturneMouseTools.Selected;
        if (sel == null || sel.Data == null || sel.Data.DefaultOutfit == null)
        {
            NocturneToast.Push(NocturneText.T("Резерв цвета", "Color reserve"), NocturneText.T("Выбери игрока (ЛКМ).", "Select a player (LMB)."), 2.5f, NocturneNotifyKind.Warning);
            return;
        }
        string fc = NocturneColorReservations.Fc(sel);
        if (string.IsNullOrWhiteSpace(fc))
        {
            NocturneToast.Push(NocturneText.T("Резерв цвета", "Color reserve"), NocturneText.T("Нет FriendCode.", "No FriendCode."), 2.5f, NocturneNotifyKind.Warning);
            return;
        }
        bool saved = NocturneColorReservations.AddOrUpdate(fc, sel.Data.DefaultOutfit.ColorId, sel.Data.PlayerName);
        NocturneToast.Push(NocturneText.T("Резерв цвета", "Color reserve"),
            saved ? sel.Data.PlayerName : NocturneText.T("Не удалось сохранить резерв цвета.", "Could not save the color reservation."),
            2.5f, saved ? NocturneNotifyKind.Success : NocturneNotifyKind.Warning);
    }

    private void DrawSnipe(float x, ref float y, float w)
    {
        bool on = NocturneConfig.SnipeColor.Value;
        int max = NocturneColorSnipe.Max();
        int cols = Ui.Max(1, Ui.FloorToInt((w - 36f + 6f) / 32f));
        int rows = Ui.CeilToInt((max + 1f) / cols);

        Rect b = Card(x, ref y, w, NocturneText.T("Перехват цвета", "Color snipe"), RowH + (on ? rows * 32f + 24f : 0f));
        float by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ловить цвет в лобби", "Snipe color in lobby"), NocturneConfig.SnipeColor);
        if (!on)
            return;

        PlayerControl me = PlayerControl.LocalPlayer;
        int want = Ui.Clamp(NocturneConfig.SnipeColorId.Value, 0, max);
        for (int i = 0; i <= max; i++)
        {
            var r = Ui.R(b.m_XMin + (i % cols) * 32f, by + (i / cols) * 32f, 26f, 26f);
            NocturneStyle.FillRounded(r, Pane.A(Ui.Black, 0.25f), 6);
            DrawColorDot(Ui.R(r.m_XMin + 5f, r.m_YMin + 5f, 16f, 16f), i);
            bool busy = me != null && NocturneColorSnipe.Taken(i, me);
            if (busy)
                Lab(r, "×", _star);
            NocturneStyle.StrokeRounded(r, i == want ? NocturneStyle.Current.Accent : Pane.A(Ui.White, 0.10f), 6, i == want ? 2 : 1);
            if (Btn(r))
                NocturneConfig.SnipeColorId.Value = i;
        }
        by += rows * 32f;

        bool free = me != null && !NocturneColorSnipe.Taken(want, me);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f),
            free ? NocturneText.T("Цвет свободен — беру.", "Color is free, taking it.") : NocturneText.T("Занят — жду, пока освободится.", "Taken, waiting for it to free up."), _muted);
    }

    private void DrawColorAll(float x, ref float y, float w)
    {
        bool on = NocturneConfig.ColorAll.Value;
        int max = NocturneColorSnipe.Max();
        int cols = Ui.Max(1, Ui.FloorToInt((w - 36f + 6f) / 32f));
        int rows = Ui.CeilToInt((max + 1f) / cols);

        Rect b = Card(x, ref y, w, NocturneText.T("Цвет всем (хост)", "Color all (host)"), RowH + (on ? rows * 32f + 22f : 22f));
        float by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Красить всех в один цвет", "Force one color on all"), NocturneConfig.ColorAll);
        if (!on)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Хостом. Красит и новозашедших.", "Host only. Colors new joiners too."), _muted);
            return;
        }

        int pick = Ui.Clamp(NocturneConfig.ColorAllId.Value, 0, max);
        for (int i = 0; i <= max; i++)
        {
            var r = Ui.R(b.m_XMin + (i % cols) * 32f, by + (i / cols) * 32f, 26f, 26f);
            NocturneStyle.FillRounded(r, Pane.A(Ui.Black, 0.25f), 6);
            DrawColorDot(Ui.R(r.m_XMin + 5f, r.m_YMin + 5f, 16f, 16f), i);
            NocturneStyle.StrokeRounded(r, i == pick ? NocturneStyle.Current.Accent : Pane.A(Ui.White, 0.10f), 6, i == pick ? 2 : 1);
            if (Btn(r))
                NocturneConfig.ColorAllId.Value = i;
        }
        by += rows * 32f;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Красит и новозашедших. Выкл — вернут свои цвета.", "Colors new joiners. Off: they repick colors."), _muted);
    }

    private static readonly string[] CycleRu = { "Цвет", "Шапка", "Скин", "Визор", "Питомец", "Табличка" };
    private static readonly string[] CycleEn = { "Color", "Hat", "Skin", "Visor", "Pet", "Plate" };

    private void DrawCycler(float x, ref float y, float w)
    {
        bool on = NocturneConfig.Cycler.Value;
        bool players = NocturneConfig.CyclerPlayers.Value;

        Rect b = Card(x, ref y, w, NocturneText.T("Циклер образа", "Outfit cycler"), RowH + (on ? 50f + 2f * RowH + (players ? 0f : 56f) + 22f : 0f));
        float by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Менять образ по кругу", "Cycle your outfit"), NocturneConfig.Cycler);
        if (!on)
            return;

        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Интервал круга, с", "Round interval, s"), NocturneConfig.CyclerInterval, 0.3f, 2f, "0.00");
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Образы других игроков", "Other players' outfits"), NocturneConfig.CyclerPlayers);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Работать в собрании", "Keep going in meetings"), NocturneConfig.CyclerMeeting);

        if (!players)
        {
            int mask = NocturneConfig.CyclerMask.Value;
            float cw = (b.m_Width - 8f) / 3f;
            for (int i = 0; i < 6; i++)
            {
                var r = Ui.R(b.m_XMin + (i % 3) * (cw + 4f), by + (i / 3) * 28f, cw, 24f);
                Color col = (mask & (1 << i)) != 0 ? NocturneStyle.Current.Accent : Ui.C(0.36f, 0.39f, 0.47f, 1f);
                if (SmallButton(r, NocturneText.T(CycleRu[i], CycleEn[i]), col))
                    NocturneConfig.CyclerMask.Value = mask ^ (1 << i);
            }
            by += 56f;
        }
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Круг: каждая выбранная часть меняется один раз, подряд.", "A round changes every chosen part once, back to back."), _muted);
    }

    private static Color[] _dotCols;

    private readonly List<PlayerControl> _pcCache = new List<PlayerControl>();
    private readonly List<PlayerControl> _pcOthers = new List<PlayerControl>();
    private int _pcPass = -1;
    private int _hostId = -1;

    private static float AutoW(float w) => Ui.Clamp(w * 0.24f, 56f, 86f);

    private static float VoteW(float w) => Ui.Clamp(w * 0.30f, 76f, 96f);

    private const float TaskStackW = 330f;

    private static float TaskRowStep(float w) => w < TaskStackW ? 54f : 32f;

    private string _homeAbout, _homeImp;
    private float _homeAboutH, _homeImpH, _homeTextW = -1f;

    private void DrawHome(float x, ref float y, float w)
    {
        SubBar(x, ref y, w, HomeSubsRu, HomeSubsEn);

        string about = NocturneText.T(
            "<b>Nocturne</b> — клиент-сайд мод-меню для Among Us.",
            "<b>Nocturne</b> is a client-side mod menu for Among Us.");
        MeasureHome(about, CardW(w));
        float ah = _homeAboutH;
        Grp(0);
        Rect b = Card(x, ref y, w, NocturneText.T("О моде", "About"), ah + 2f * 30f + 8f);
        Lab(Ui.R(b.m_XMin, b.m_YMin, b.m_Width, ah), about, _wrapLabel);
        float by = b.m_YMin + ah + 8f;
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Версия", "Version"), "v" + NocturnePlugin.PluginVersion);
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Автор", "Author"), "Kawasaki");

        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Горячие клавиши", "Hotkeys"), 12f * 30f, true);
        by = b.m_YMin;
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Меню", "Menu"), KeyDisp(NocturneConfig.MenuKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Код лобби", "Lobby code"), KeyDisp(NocturneConfig.CopyCodeKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Завершить матч", "End match"), KeyDisp(NocturneConfig.EndMatchKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Досчитать голоса", "Tally votes"), KeyDisp(NocturneConfig.CloseVotingKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Закрыть собрание", "Close meeting"), KeyDisp(NocturneConfig.CloseMeetingKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Открыть плеер", "Open player"), KeyDisp(NocturneConfig.MusicToggleKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Предыдущий трек", "Previous track"), KeyDisp(NocturneConfig.MusicPrevKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Следующий трек", "Next track"), KeyDisp(NocturneConfig.MusicNextKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Играть / Пауза", "Play / Pause"), KeyDisp(NocturneConfig.MusicPlayPauseKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Стоп", "Stop"), KeyDisp(NocturneConfig.MusicStopKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Громкость +", "Volume up"), KeyDisp(NocturneConfig.MusicVolumeUpKey));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Громкость -", "Volume down"), KeyDisp(NocturneConfig.MusicVolumeDownKey));

        string imp = NocturneText.T(
            "<color=#FFD166>Мод может конфликтовать с другими модами. Перед запуском отключи или удали остальные — меньше вылетов и багов.</color>",
            "<color=#FFD166>The mod may conflict with other mods. Disable or remove other mods before launching to avoid crashes and bugs.</color>");
        float ih = _homeImpH;
        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Важно", "Important"), ih);
        Lab(b, imp, _wrapLabel);

        Grp(0);
        DrawUpdate(x, ref y, w);

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Ссылки", "Links"), 3f * RowH);
        by = b.m_YMin;
        LinkRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сайт", "Website"), "https://onyxmenu.kawas-set.workers.dev");
        LinkRow(b.m_XMin, ref by, b.m_Width, "Discord", "https://discord.gg/cP4MrVUfM7");
        LinkRow(b.m_XMin, ref by, b.m_Width, "GitHub", "https://github.com/Veltrix-s/OnyxMenu");

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Быстрые действия", "Quick actions"), 48f, true);
        if (ActionRow(b, NocturneIcon.Bell, NocturneText.T("Тест уведомления", "Test notification"), NocturneText.T("Проверить", "Test")))
            NocturneToast.Demo();
    }

    private void MeasureHome(string about, float w)
    {
        string imp = NocturneText.T(
            "<color=#FFD166>Мод может конфликтовать с другими модами. Перед запуском отключи или удали остальные — меньше вылетов и багов.</color>",
            "<color=#FFD166>The mod may conflict with other mods. Disable or remove other mods before launching to avoid crashes and bugs.</color>");
        if (Ui.Abs(w - _homeTextW) < 0.5f && ReferenceEquals(about, _homeAbout) && ReferenceEquals(imp, _homeImp))
            return;
        _homeTextW = w;
        _homeAbout = about;
        _homeImp = imp;
        float tw = w - 36f;
        _homeAboutH = _wrapLabel.CalcHeight(new GUIContent(about), tw);
        _homeImpH = _wrapLabel.CalcHeight(new GUIContent(imp), tw);
    }

    private void DrawUpdate(float x, ref float y, float w)
    {
        UpState st = NocturneUpdateCheck.State;
        Rect b = Card(x, ref y, w, NocturneText.T("Обновление", "Update"), 30f + 30f);
        float by = b.m_YMin;

        string info;
        switch (st)
        {
            case UpState.Checking:
                info = NocturneText.T("Проверяю…", "Checking…");
                break;
            case UpState.Found:
                info = NocturneText.T("Доступна v", "Version v") + NocturneUpdateCheck.Latest;
                break;
            case UpState.Loading:
                info = NocturneText.T("Качаю…", "Downloading…");
                break;
            case UpState.Done:
                info = NocturneText.T("Готово — перезапусти игру", "Done, restart the game");
                break;
            case UpState.Fail:
                info = NocturneText.T("Ошибка: ", "Error: ") + NocturneUpdateCheck.Err;
                break;
            default:
                info = NocturneText.T("Установлена последняя: v", "Up to date: v") + NocturnePlugin.PluginVersion;
                break;
        }
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), info, _muted);
        by += 30f;

        float cw = (b.m_Width - 10f) / 2f;
        bool busy = st == UpState.Checking || st == UpState.Loading;
        if (SmallButton(Ui.R(b.m_XMin, by, cw, 26f), NocturneText.T("ПРОВЕРИТЬ", "CHECK"), busy ? Ui.C(0.5f, 0.5f, 0.58f, 1f) : NocturneStyle.Current.Accent, !busy) && !busy)
            NocturneUpdateCheck.Recheck();

        if (st == UpState.Done)
        {
            if (SmallButton(Ui.R(b.m_XMin + cw + 10f, by, cw, 26f), NocturneText.T("ВЫЙТИ ИЗ ИГРЫ", "QUIT GAME"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                NocturneUpdateCheck.Restart();
        }
        else if (SmallButton(Ui.R(b.m_XMin + cw + 10f, by, cw, 26f), NocturneText.T("СКАЧАТЬ", "DOWNLOAD"), st == UpState.Found ? Ui.C(0.30f, 0.72f, 0.40f, 1f) : Ui.C(0.5f, 0.5f, 0.58f, 1f)) && st == UpState.Found)
            NocturneUpdateCheck.Download();
    }

    private void LinkRow(float x, ref float y, float w, string label, string url)
    {
        var r = Ui.R(x, y, w, RowH - 4f);
        Skin.Glass(r, 15);
        if (Ui.In(r, M))
            NocturneStyle.FillRounded(r, Pane.A(NocturneStyle.Current.Accent, 0.22f), 15);
        Lab(Ui.R(r.m_XMin + 16f, r.m_YMin, r.m_Width - 52f, r.m_Height), label, _rowLabel);
        Lab(Ui.R(r.m_XMin + w - 40f, r.m_YMin, 34f, r.m_Height), "↗", _value);
        if (!string.IsNullOrEmpty(url) && Btn(r))
            OpenLink(url);
        y += RowH;
    }

    private struct RoleDef
    {
        public string Ru, En;
        public RoleTypes Role;
        public bool Imp;
        public float DetailH;
        public RoleDef(string ru, string en, RoleTypes role, bool imp, float dh)
        {
            Ru = ru;
            En = en;
            Role = role;
            Imp = imp;
            DetailH = dh;
        }
    }

    private static readonly RoleDef[] HostRoles =
    {
        new RoleDef("Учёный", "Scientist", RoleTypes.Scientist, false, 100f),
        new RoleDef("Инженер", "Engineer", RoleTypes.Engineer, false, 100f),
        new RoleDef("Ангел", "Guardian Angel", RoleTypes.GuardianAngel, false, 134f),
        new RoleDef("Следопыт", "Tracker", RoleTypes.Tracker, false, 150f),
        new RoleDef("Паникёр", "Noisemaker", RoleTypes.Noisemaker, false, 84f),
        new RoleDef("Детектив", "Detective", RoleTypes.Detective, false, 50f),
        new RoleDef("Судья", "Judge", RoleTypes.Judge, false, 50f),
        new RoleDef("Инфлюэнсер", "Spirit Guide", RoleTypes.SpiritGuide, false, 50f),
        new RoleDef("Оборотень", "Shapeshifter", RoleTypes.Shapeshifter, true, 134f),
        new RoleDef("Фантом", "Phantom", RoleTypes.Phantom, true, 100f),
        new RoleDef("Гадюка", "Viper", RoleTypes.Viper, true, 50f),
    };

    private void DrawHideAndSeekSettings(float x, ref float y, float w)
    {
        Grp(1);
        Rect b = Card(x, ref y, w, NocturneText.T("Основное (прятки)", "Basics (Hide & Seek)"), 4f * RowH + 100f);
        if (!Hid(b))
        {
            float by = b.m_YMin;
            int map = Ui.Clamp(NocturneLobbySettings.Map(), 0, 5);
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Карта", "Map"), MapsShort[map]))
            {
                int next = (map + 1) % 6;
                NocturneLobbySettings.SetMap(next == 3 ? 4 : next);
            }
            HnsInt(b.m_XMin, ref by, b.m_Width, "Игроки", "Players", Int32OptionNames.MaxPlayers, 4, 15);
            HnsFloat(b.m_XMin, ref by, b.m_Width, "Скорость игроков", "Player speed", FloatOptionNames.PlayerSpeedMod, 0.5f, 3f, 0.25f, "0.00", "×");
            DrawSeekerOption(b.m_XMin, ref by, b.m_Width);
            HnsBool(b.m_XMin, ref by, b.m_Width, "Показывать имена", "Show player names", BoolOptionNames.ShowCrewmateNames);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Пред без форы", "Seeker: skip head start"), NocturneConfig.SeekerInstantStart);
        }

        b = Card(x, ref y, w, NocturneText.T("Время пряток", "Hide time"), 100f);
        if (!Hid(b))
        {
            float by = b.m_YMin;
            string seconds = NocturneText.T("с", "s");
            HnsFloat(b.m_XMin, ref by, b.m_Width, "Основное время", "Hiding time", FloatOptionNames.EscapeTime, 160f, 300f, 20f, "0", seconds);
            HnsFloat(b.m_XMin, ref by, b.m_Width, "Финальный отсчёт", "Final countdown", FloatOptionNames.FinalEscapeTime, 30f, 120f, 5f, "0", seconds);
        }

        b = Card(x, ref y, w, NocturneText.T("Обзор и фонарики", "Vision & flashlights"), RowH + 100f);
        if (!Hid(b))
        {
            float by = b.m_YMin;
            HnsBool(b.m_XMin, ref by, b.m_Width, "Использовать фонарики", "Use flashlights", BoolOptionNames.UseFlashlight);
            if (NocturneLobbySettings.GetB(BoolOptionNames.UseFlashlight))
            {
                HnsFloat(b.m_XMin, ref by, b.m_Width, "Фонарик мирных", "Crew flashlight", FloatOptionNames.CrewmateFlashlightSize, 0.1f, 0.5f, 0.05f, "0.00", "");
                HnsFloat(b.m_XMin, ref by, b.m_Width, "Фонарик преда", "Seeker flashlight", FloatOptionNames.ImpostorFlashlightSize, 0.1f, 0.5f, 0.05f, "0.00", "");
            }
            else
            {
                HnsFloat(b.m_XMin, ref by, b.m_Width, "Обзор мирных", "Crew vision", FloatOptionNames.CrewLightMod, 0.25f, 1f, 0.05f, "0.00", "×");
                HnsFloat(b.m_XMin, ref by, b.m_Width, "Обзор преда", "Seeker vision", FloatOptionNames.ImpostorLightMod, 0.25f, 1f, 0.05f, "0.00", "×");
            }
        }

        b = Card(x, ref y, w, NocturneText.T("Венты мирных", "Crew vents"), 100f);
        if (!Hid(b))
        {
            float by = b.m_YMin;
            HnsInt(b.m_XMin, ref by, b.m_Width, "Входов в вент", "Vent uses", Int32OptionNames.CrewmateVentUses, 0, 5);
            HnsFloat(b.m_XMin, ref by, b.m_Width, "Время в венте", "Time in vent", FloatOptionNames.CrewmateTimeInVent, 1f, 10f, 1f, "0", NocturneText.T("с", "s"));
        }

        b = Card(x, ref y, w, NocturneText.T("Финальная охота", "Final hunt"), 2f * RowH + 100f);
        if (!Hid(b))
        {
            float by = b.m_YMin;
            HnsFloat(b.m_XMin, ref by, b.m_Width, "Скорость преда в финале", "Seeker final speed", FloatOptionNames.SeekerFinalSpeed, 1f, 3f, 0.05f, "0.00", "×");
            HnsBool(b.m_XMin, ref by, b.m_Width, "Метки мирных на карте", "Crew locations on map", BoolOptionNames.SeekerFinalMap);
            HnsBool(b.m_XMin, ref by, b.m_Width, "Сигналы местоположения", "Location pings", BoolOptionNames.SeekerPings);
            HnsFloat(b.m_XMin, ref by, b.m_Width, "Интервал сигналов", "Ping interval", FloatOptionNames.MaxPingTime, 3f, 10f, 1f, "0", NocturneText.T("с", "s"));
        }

        b = Card(x, ref y, w, NocturneText.T("Задания (прятки)", "Tasks (Hide & Seek)"), 150f);
        if (!Hid(b))
        {
            float by = b.m_YMin;
            HnsInt(b.m_XMin, ref by, b.m_Width, "Общие задания", "Common tasks", Int32OptionNames.NumCommonTasks, 0, 8);
            HnsInt(b.m_XMin, ref by, b.m_Width, "Длинные задания", "Long tasks", Int32OptionNames.NumLongTasks, 0, 8);
            HnsInt(b.m_XMin, ref by, b.m_Width, "Короткие задания", "Short tasks", Int32OptionNames.NumShortTasks, 0, 12);
        }
    }

    private void DrawSeekerOption(float x, ref float y, float w)
    {
        if (AmongUsClient.Instance.IsGamePublic)
        {
            Lab(Ui.R(x + 12f, y, w - 24f, RowH), NocturneText.T("Пред: по очереди (публичная комната)", "Seeker: round robin (public room)"), _muted);
            y += RowH;
            return;
        }

        PcRefresh();
        int id = NocturneLobbySettings.GetI(Int32OptionNames.ImpostorPlayerID);
        int selected = -1;
        for (int i = 0; i < _pcCache.Count; i++)
        {
            if (_pcCache[i].PlayerId != id)
                continue;
            selected = i;
            break;
        }
        string name = selected >= 0 ? NameOf(_pcCache[selected]) : NocturneText.T("По очереди", "Round robin");
        if (CycleRow(x, ref y, w, NocturneText.T("Пред", "Seeker"), name))
        {
            int next = selected + 1;
            NocturneLobbySettings.SetI(Int32OptionNames.ImpostorPlayerID, next < _pcCache.Count ? _pcCache[next].PlayerId : -1);
        }
    }

    private void HnsFloat(float x, ref float y, float w, string ru, string en, FloatOptionNames key, float min, float max, float step, string format, string suffix)
    {
        float value = NocturneLobbySettings.GetF(key);
        float next = SliderFloatVal(x, ref y, w, NocturneText.T(ru, en), value, Ui.Min(min, value), Ui.Max(max, value), step, format, suffix);
        if (Ui.Abs(next - value) > 0.001f)
            NocturneLobbySettings.SetF(key, next);
    }

    private void HnsInt(float x, ref float y, float w, string ru, string en, Int32OptionNames key, int min, int max)
    {
        int value = NocturneLobbySettings.GetI(key);
        int next = SliderIntVal(x, ref y, w, NocturneText.T(ru, en), value, Ui.Min(min, value), Ui.Max(max, value), "");
        if (next != value)
            NocturneLobbySettings.SetI(key, next);
    }

    private void HnsBool(float x, ref float y, float w, string ru, string en, BoolOptionNames key)
    {
        bool value = NocturneLobbySettings.GetB(key);
        bool next = ToggleVal(x, ref y, w, NocturneText.T(ru, en), value);
        if (next != value)
            NocturneLobbySettings.SetB(key, next);
    }

    private void DrawPresets(float x, ref float y, float w)
    {
        var names = NocturneLobbyPresets.Names();
        int pn = names.Count;
        Rect b = Card(x, ref y, w, NocturneText.T("Пресеты", "Presets"), 34f + (pn > 0 ? pn * RowH : RowH) + 6f, true);
        float by = b.m_YMin;

        _presetName = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 128f, 26f), _presetName ?? "", "nocturnePreset");
        if (string.IsNullOrEmpty(_presetName) && _textFocus != "nocturnePreset")
            Lab(Ui.R(b.m_XMin + 10f, by, b.m_Width - 140f, 26f), NocturneText.T("Имя пресета…", "Preset name…"), _muted);
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 120f, by + 1f, 118f, 24f), NocturneText.T("СОХРАНИТЬ", "SAVE"), NocturneStyle.Current.Accent))
        {
            NocturneToast.Push(NocturneText.T("Пресет", "Preset"), NocturneLobbyPresets.Save(_presetName), 2.5f, NocturneNotifyKind.Info);
            _presetName = "";
            _textFocus = null;
        }
        by += 34f;

        if (pn == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто. Задай имя и сохрани текущие настройки.", "Empty. Name it and save current settings."), _muted);
            return;
        }

        for (int i = 0; i < pn; i++)
        {
            string name = names[i];
            var r = Ui.R(b.m_XMin, by, b.m_Width, RowH - 4f);
            HoverFill(r);
            if (Btn(Ui.R(r.m_XMin, r.m_YMin, r.m_Width - 34f, r.m_Height)))
                NocturneToast.Push(NocturneText.T("Пресет", "Preset"), NocturneLobbyPresets.Apply(name), 2f, NocturneNotifyKind.Success);
            NocturneStyle.FillRounded(Ui.R(r.m_XMin + 10f, r.m_YMin + (r.m_Height - 8f) / 2f, 8f, 8f), NocturneStyle.Current.Accent, 4);
            Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 70f, r.m_Height), name, _rowLabel);
            Lab(Ui.R(r.m_XMin + r.m_Width - 80f, r.m_YMin, 44f, r.m_Height), "▸", _value);
            var del = Ui.R(Ui.Right(r) - 28f, r.m_YMin + (r.m_Height - 22f) / 2f, 24f, 22f);
            if (NocturneStyle.Painting)
            {
                if (Ui.In(del, M))
                    Skin.Lit(del, 10);
                else
                    Skin.Glass(del, 10);
                NocturneIcons.Draw(NocturneIcon.Close, Ui.R(del.m_XMin + (del.m_Width - 14f) / 2f, del.m_YMin + (del.m_Height - 14f) / 2f, 14f, 14f), NocturneStyle.Current.Accent);
            }
            if (Btn(del))
                NocturneLobbyPresets.Delete(name);
            by += RowH;
        }
    }

    [HideFromIl2Cpp]
    private bool RoleRow(float x, ref float y, float w, RoleDef d, Color team)
    {
        var r = Ui.R(x, y, w, RowH - 4f);
        HoverFill(r);
        int key = (int)d.Role;
        bool open = _roleOpen.Contains(key);
        if (Btn(Ui.R(r.m_XMin, r.m_YMin, r.m_Width - 200f, r.m_Height)))
        {
            if (open)
                _roleOpen.Remove(key);
            else
                _roleOpen.Add(key);
            open = !open;
        }
        Lab(Ui.R(r.m_XMin + 6f, r.m_YMin, 16f, r.m_Height), open ? "▾" : "▸", _centerMuted);
        NocturneStyle.FillRounded(Ui.R(r.m_XMin + 24f, r.m_YMin + (r.m_Height - 8f) / 2f, 8f, 8f), team, 4);
        Lab(Ui.R(r.m_XMin + 38f, r.m_YMin, Ui.Max(40f, r.m_Width - 238f), r.m_Height), NocturneText.T(d.Ru, d.En), _rowLabel);

        int cnt = NocturneLobbySettings.RoleNum(d.Role);
        int chc = NocturneLobbySettings.RoleChance(d.Role);
        int nCnt = Stepper(Ui.R(Ui.Right(r) - 190f, r.m_YMin, 76f, r.m_Height), d.Ru, cnt, 0, 15, 1, "");
        int nChc = Stepper(Ui.R(Ui.Right(r) - 100f, r.m_YMin, 96f, r.m_Height), d.En, chc, 0, 100, 10, "%");
        if (nCnt != cnt || nChc != chc)
            NocturneLobbySettings.SetRole(d.Role, nCnt, nChc);
        y += RowH;
        return open;
    }

    private void DrawRoleDetails(float x, ref float y, float w, RoleTypes role)
    {
        switch (role)
        {
            case RoleTypes.Scientist:
                RoleFloat(role, x, ref y, w, "Перезарядка сканера", "Scan cooldown", NocturneLobbySettings.SciCd, NocturneLobbySettings.SetSciCd, 0, 60, NocturneText.T("с", "s"));
                RoleFloat(role, x, ref y, w, "Время батареи", "Battery time", NocturneLobbySettings.SciBat, NocturneLobbySettings.SetSciBat, 0, 30, NocturneText.T("с", "s"));
                break;
            case RoleTypes.Engineer:
                RoleFloat(role, x, ref y, w, "Перезарядка", "Cooldown", NocturneLobbySettings.EngCd, NocturneLobbySettings.SetEngCd, 0, 60, NocturneText.T("с", "s"));
                RoleFloat(role, x, ref y, w, "Время в венте", "Vent time", NocturneLobbySettings.EngVent, NocturneLobbySettings.SetEngVent, 0, 60, NocturneText.T("с", "s"));
                break;
            case RoleTypes.GuardianAngel:
                RoleFloat(role, x, ref y, w, "Перезарядка", "Cooldown", NocturneLobbySettings.GaCd, NocturneLobbySettings.SetGaCd, 0, 60, NocturneText.T("с", "s"));
                RoleFloat(role, x, ref y, w, "Время щита", "Shield time", NocturneLobbySettings.GaDur, NocturneLobbySettings.SetGaDur, 0, 30, NocturneText.T("с", "s"));
                RoleBool(x, ref y, w, "Преды видят щит", "Impostors see shield", NocturneLobbySettings.GaImpSee, NocturneLobbySettings.SetGaImpSee);
                break;
            case RoleTypes.Tracker:
                RoleFloat(role, x, ref y, w, "Перезарядка", "Cooldown", NocturneLobbySettings.TrCd, NocturneLobbySettings.SetTrCd, 0, 60, NocturneText.T("с", "s"));
                RoleFloat(role, x, ref y, w, "Длительность", "Duration", NocturneLobbySettings.TrDur, NocturneLobbySettings.SetTrDur, 0, 60, NocturneText.T("с", "s"));
                RoleFloat(role, x, ref y, w, "Задержка метки", "Ping delay", NocturneLobbySettings.TrDelay, NocturneLobbySettings.SetTrDelay, 0, 30, NocturneText.T("с", "s"));
                break;
            case RoleTypes.Noisemaker:
                RoleFloat(role, x, ref y, w, "Длит. сигнала", "Alert duration", NocturneLobbySettings.NmDur, NocturneLobbySettings.SetNmDur, 0, 30, NocturneText.T("с", "s"));
                RoleBool(x, ref y, w, "Преды видят сигнал", "Impostors see alert", NocturneLobbySettings.NmImpAlert, NocturneLobbySettings.SetNmImpAlert);
                break;
            case RoleTypes.Detective:
                RoleFloat(role, x, ref y, w, "Лимит улик", "Suspect limit", NocturneLobbySettings.DetLimit, NocturneLobbySettings.SetDetLimit, 0, 10, "");
                break;
            case RoleTypes.Shapeshifter:
                RoleFloat(role, x, ref y, w, "Перезарядка", "Cooldown", NocturneLobbySettings.SsCd, NocturneLobbySettings.SetSsCd, 0, 60, NocturneText.T("с", "s"));
                RoleFloat(role, x, ref y, w, "Длительность", "Duration", NocturneLobbySettings.SsDur, NocturneLobbySettings.SetSsDur, 0, 60, NocturneText.T("с", "s"));
                RoleBool(x, ref y, w, "Оставлять облик", "Leave skin", NocturneLobbySettings.SsSkin, NocturneLobbySettings.SetSsSkin);
                break;
            case RoleTypes.Phantom:
                RoleFloat(role, x, ref y, w, "Перезарядка", "Cooldown", NocturneLobbySettings.PhCd, NocturneLobbySettings.SetPhCd, 0, 60, NocturneText.T("с", "s"));
                RoleFloat(role, x, ref y, w, "Длительность", "Duration", NocturneLobbySettings.PhDur, NocturneLobbySettings.SetPhDur, 0, 60, NocturneText.T("с", "s"));
                break;
            case RoleTypes.Viper:
                RoleFloat(role, x, ref y, w, "Время растворения", "Dissolve time", NocturneLobbySettings.VpDis, NocturneLobbySettings.SetVpDis, 0, 60, NocturneText.T("с", "s"));
                break;
            case RoleTypes.Judge:
                RoleFloat(role, x, ref y, w, "% открытых заданий", "Tasks opened %", NocturneLobbySettings.JudgeTaskPct, NocturneLobbySettings.SetJudgeTaskPct, 0, 100, "%");
                break;
            case RoleTypes.SpiritGuide:
                RoleFloat(role, x, ref y, w, "Перезарядка", "Cooldown", NocturneLobbySettings.SgCd, NocturneLobbySettings.SetSgCd, 0, 60, NocturneText.T("с", "s"));
                break;
        }
    }

    [HideFromIl2Cpp]
    private void RoleFloat(RoleTypes role, float x, ref float y, float w, string ru, string en, Func<float> get, Action<float> set, int min, int max, string suffix)
    {
        int v = Ui.RoundToInt(get());
        int nv = SliderIntVal(x + 14f, ref y, w - 14f, NocturneText.T(ru, en), v, min, max, suffix, ru.GetHashCode() ^ (((int)role + 1) * 397));
        if (nv != v)
            set(nv);
    }

    [HideFromIl2Cpp]
    private void RoleBool(float x, ref float y, float w, string ru, string en, Func<bool> get, Action<bool> set)
    {
        bool v = get();
        bool nv = ToggleVal(x + 14f, ref y, w - 14f, NocturneText.T(ru, en), v);
        if (nv != v)
            set(nv);
    }

    private static readonly string[] CheatSubsRu = { "Собрания", "Игроки", "Себе", "Карта", "Задания", "Чат" };
    private static readonly string[] CheatSubsEn = { "Meetings", "Players", "Self", "Map", "Tasks", "Chat" };

    private static readonly string[] HomeSubsRu = { "О моде", "Клавиши", "Действия" };
    private static readonly string[] HomeSubsEn = { "About", "Keys", "Actions" };

    private static readonly string[] QolSubsRu = { "Интерфейс", "Чат" };
    private static readonly string[] QolSubsEn = { "Interface", "Chat" };

    private static readonly string[] LobbySubsRu = { "Основное", "Хост", "Клоны" };
    private static readonly string[] LobbySubsEn = { "Basics", "Host", "Clones" };

    private static readonly string[] PlayersSubsRu = { "Карточка", "Инфо", "Действия" };
    private static readonly string[] PlayersSubsEn = { "Card", "Info", "Actions" };

    private static readonly string[] VisualSubsRu = { "Камера", "Облик", "Эффекты" };
    private static readonly string[] VisualSubsEn = { "Camera", "Look", "Effects" };

    private static readonly string[] SettingsSubsRu = { "Интерфейс", "Клавиши", "Прочее" };
    private static readonly string[] SettingsSubsEn = { "Interface", "Keys", "Other" };

    private static readonly string[] HostSubsRu = { "Власть", "Настройки", "Роли" };
    private static readonly string[] HostSubsEn = { "Powers", "Options", "Roles" };
    private static readonly string[] HostHideAndSeekSubsRu = { "Власть", "Настройки" };
    private static readonly string[] HostHideAndSeekSubsEn = { "Powers", "Options" };

    private void DrawCheats(float x, ref float y, float w)
    {
        switch (SubBar(x, ref y, w, CheatSubsRu, CheatSubsEn))
        {
            case 1:
                CheatsPlayers(x, ref y, w);
                break;
            case 2:
                CheatsSelf(x, ref y, w);
                break;
            case 3:
                CheatsMap(x, ref y, w);
                break;
            case 4:
                CheatsTasks(x, ref y, w);
                break;
            case 5:
                CheatsChat(x, ref y, w);
                break;
            default:
                CheatsMeetings(x, ref y, w);
                break;
        }
    }

    private void CheatsTasks(float x, ref float y, float w)
    {
        bool inMatch = ShipStatus.Instance != null;
        Color acc = NocturneStyle.Current.Accent;
        float cw;

        Rect b = Card(x, ref y, w, NocturneText.T("Прятки: слив таймера", "Hide & seek: drain timer"), 28f + RowH + 50f);
        float by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f),
            TaskDrain.Running
                ? NocturneText.T("Идёт слив — таймер мирных утекает.", "Draining: the crew timer is running out.")
                : NocturneText.T("Только в прятках. Работает и призраком.", "Hide and seek only. Keeps working as a ghost."), _muted);
        by += 26f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сливать таймер", "Drain the timer"), NocturneConfig.HnsDrain);
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Шаг отправки, сек", "Send step, sec"), NocturneConfig.HnsDrainStep, 0.15f, 1.5f, "0.00");

        _roleClients.Clear();
        CollectOthers(_roleClients);
        int tkN = _roleClients.Count;
        bool tkOn = inMatch && Utils.Host;
        float tkStep = TaskRowStep(CardW(w) - 20f);
        b = Card(x, ref y, w, NocturneText.T("Задания (хост)", "Tasks (host)"), 26f + (tkOn && tkN > 0 ? 24f + tkN * tkStep : 24f));
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else if (!Utils.Host)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только для хоста.", "Host only."), _muted);
        else if (tkN == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Обнулить — палит, завалить — гора тасков.", "Clear exposes them, flood buries in tasks."), _muted);
            by += 26f;
            for (int i = 0; i < _roleClients.Count; i++)
                TaskRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
        }

        float fakeBody = inMatch ? 40f + 30f + RowH * 2f : 26f;
        b = Card(x, ref y, w, NocturneText.T("Фейк-задания", "Fake tasks"), fakeBody);
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), NocturneText.T("Проиграть анимацию задания для окружающих (казаться занятым).", "Play a task animation for others (look busy)."), _muted);
            by += 40f;
            cw = (b.m_Width - 20f) / 3f;
            if (SmallButton(Ui.R(b.m_XMin, by, cw, 26f), NocturneText.T("ЩИТЫ", "SHIELDS"), acc))
                NocturneFakeTasks.Shields();
            if (SmallButton(Ui.R(b.m_XMin + cw + 10f, by, cw, 26f), NocturneText.T("АСТЕРОИДЫ", "ASTEROIDS"), acc))
                NocturneFakeTasks.Asteroids();
            if (SmallButton(Ui.R(b.m_XMin + (cw + 10f) * 2f, by, cw, 26f), NocturneText.T("МУСОР", "GARBAGE"), acc))
                NocturneFakeTasks.Garbage();
            by += 30f;
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скан в медбэе (постоянно)", "Medbay scan (held)"), NocturneConfig.FakeScan);
            if (NocturneFakeTasks.HasCams())
                Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Камеры «заняты»", "Cameras in use"), NocturneConfig.FakeCams);
            else
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Камеры — не на этой карте.", "Cameras: not on this map."), _muted);
        }

        bool autoOn = NocturneConfig.AutoTasks.Value;
        b = Card(x, ref y, w, NocturneText.T("Авто-задания", "Auto tasks"), RowH + (autoOn ? 76f : 24f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Делать задания сами", "Finish tasks by itself"), NocturneConfig.AutoTasks);
        if (autoOn)
        {
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Пауза между заданиями", "Gap between tasks"), NocturneConfig.AutoTasksDelay, 0.8f, 6f, "0.0");
            int left = NocturneAutoTasks.Left();
            if (inMatch && _tasksLeft.Stale(left))
                _tasksLeft.Text = NocturneText.T("Осталось: ", "Left: ") + $"<b>{left}</b>";
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f),
                inMatch ? _tasksLeft.Text : NocturneText.T("Только в матче, мирным.", "In match, crewmate only."), _muted);
        }
        else
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("По одному, не в собрании. Не для предов.", "One by one, never in a meeting. Not for impostors."), _muted);
    }

    private void DrawElectricalMaze(float x, ref float y, float w)
    {
        string title = NocturneText.T("Лабиринт электрической (Airship)", "Electrical maze (Airship)");
        if (!_cardCollapsed.TryGetValue(title, out bool collapsed) || !collapsed)
            ElectricalMaze.Refresh();
        var gates = ElectricalMaze.Gates;
        bool available = gates.Length > 0;
        Rect b = Card(x, ref y, w, title, available ? 374f : 26f, true);
        if (Cull(b.m_YMin, b.m_Height))
            return;
        if (!available)
        {
            Lab(Ui.R(b.m_XMin + 2f, b.m_YMin, b.m_Width - 4f, 24f), NocturneText.T("Доступен в матче на Airship.", "Available during an Airship match."), _muted);
            return;
        }

        bool canEdit = ElectricalMaze.CanEdit;
        Color acc = NocturneStyle.Current.Accent;
        Color green = Ui.C(0.35f, 0.85f, 0.55f, 1f);
        Color red = Ui.C(0.9f, 0.4f, 0.4f, 1f);
        float by = b.m_YMin;
        string hint = NocturneText.T("Изменения доступны в матче вне собрания.", "Gates can be edited during a match, outside meetings.");
        if (canEdit)
        {
            hint = Utils.Host
                ? NocturneText.T("Нажми на перегородку. Зелёная открыта, красная закрыта.", "Click a gate. Green is open, red is closed.")
                : NocturneText.T("Без хоста — локально. Зелёная открыта, красная закрыта.", "Local changes as a client. Green is open, red is closed.");
        }
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 4f, 22f), hint, _muted);
        by += 26f;

        Rect map = Ui.R(b.m_XMin, by, b.m_Width, 240f);
        NocturneStyle.Fill(map, Pane.A(Ui.Black, 0.18f));
        Rect bounds = ElectricalMaze.Bounds;
        float scale = Ui.Min((map.m_Width - 40f) / bounds.m_Width, (map.m_Height - 32f) / bounds.m_Height);
        Vector2 center = Ui.Mid(bounds);
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && canEdit;
        for (int i = 0; i < gates.Length; i++)
        {
            if (gates[i].Door == null)
                continue;
            Vector2 pos = gates[i].Pos - center;
            Rect button = Ui.R(Ui.Mid(map).x + pos.x * scale - 16f, Ui.Mid(map).y - pos.y * scale - 12f, 32f, 24f);
            if (SmallButton(button, gates[i].Label, gates[i].Open ? green : red))
                ElectricalMaze.Toggle(i);
        }

        by += 246f;
        float half = (b.m_Width - 8f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, half, 26f), NocturneText.T("ОТКРЫТЬ ВСЕ", "OPEN ALL"), green))
            ElectricalMaze.SetAll(true);
        if (SmallButton(Ui.R(b.m_XMin + half + 8f, by, half, 26f), NocturneText.T("ЗАКРЫТЬ ВСЕ", "CLOSE ALL"), red))
            ElectricalMaze.SetAll(false);
        by += 30f;

        if (SmallButton(Ui.R(b.m_XMin, by, half, 26f), NocturneText.T("СОХРАНИТЬ СХЕМУ", "SAVE LAYOUT"), acc))
        {
            ElectricalMaze.Save();
            NocturneToast.Push(NocturneText.T("Лабиринт", "Maze"), NocturneText.T("Схема сохранена до конца матча.", "Layout saved for this match."), 2f, NocturneNotifyKind.Info);
        }
        GUI.enabled = enabled && canEdit && ElectricalMaze.HasSaved;
        if (SmallButton(Ui.R(b.m_XMin + half + 8f, by, half, 26f), NocturneText.T("ПРИМЕНИТЬ СХЕМУ", "APPLY LAYOUT"), acc))
            ElectricalMaze.Restore(true);
        GUI.enabled = enabled && canEdit;
        by += 30f;

        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("ВЕРНУТЬ ИСХОДНУЮ СХЕМУ", "RESTORE ORIGINAL LAYOUT"), acc))
            ElectricalMaze.Restore(false);
        GUI.enabled = enabled;
    }

    private static readonly Color CBlue = Ui.C(0.55f, 0.7f, 1f, 1f);
    private static readonly Color CGray = Ui.C(0.5f, 0.55f, 0.62f, 1f);
    private static readonly Color COrange = Ui.C(0.86f, 0.5f, 0.28f, 1f);
    private static readonly Color CRed = Ui.C(0.9f, 0.36f, 0.36f, 1f);
    private static readonly Color CPurple = Ui.C(0.78f, 0.42f, 0.95f, 1f);
    private static readonly Color CGold = Ui.C(0.95f, 0.78f, 0.3f, 1f);

    private readonly List<PlayerControl> _cardPlayers = new List<PlayerControl>();
    private byte _cardPid = 255;

    private static readonly string[] ActTabsRu = { "ДЕЙСТ.", "ОБЛИК", "АТАКА" };
    private static readonly string[] ActTabsEn = { "ACTIONS", "LOOK", "ATTACK" };

    private int _cardAct;

    private bool CardBtn(float x, float y, float bw, int col, string label, Color tint)
        => SmallButton(Ui.R(x + (bw + 8f) * col, y, bw, 24f), label, tint);

    private byte _livePid = 255;
    private float _liveAt = -99f;
    private string _liveSeen = "—";
    private string _liveFc = string.Empty, _livePuid = string.Empty, _livePuidShort = "—", _liveLvl = "?", _livePlat = string.Empty;
    private string _liveIds = string.Empty, _liveMod, _liveNicks = string.Empty, _liveSt = string.Empty;
    private int _liveNickN;

    private const int LobbyHistShown = 8;

    private float _copyFlash = -9f;
    private string _copyRow;


    private static void FunToast(string msg) => NocturneToast.Push(NocturneText.T("Фан", "Fun"), msg, 2.5f, NocturneNotifyKind.Info);
    private static string St(bool on) => on ? NocturneText.T(": вкл", ": on") : NocturneText.T(": выкл", ": off");
    private static Color FunCol(bool on) => on ? NocturneStyle.Current.Accent : Ui.C(0.5f, 0.55f, 0.62f, 1f);

    private static readonly string[] PlatNames = { "Epic", "Steam", "Mac", "MS Store", "Itch", "iOS", "Android", "Switch", "Xbox", "PS", "Starlight", "Unknown" };

    private static readonly object FpsKey = new object();
    private float _netAt = -9f;
    private string _netPing = "—";
    private string _netServer = "—";
    private bool _netLobby;

    private void NetStats()
    {
        float now = NocturneStyle.Now;
        if (now - _netAt < 0.5f)
            return;
        _netAt = now;

        var net = AmongUsClient.Instance;
        int ping = -1;
        string server = "—";
        if (net != null)
        {
            ping = net.Ping;
            if (!string.IsNullOrEmpty(net.networkAddress))
                server = net.networkAddress + ":" + net.networkPort;
        }
        _netPing = ping >= 0 ? ping + " ms" : "—";
        _netServer = server;
        _netLobby = LobbyBehaviour.Instance != null;
    }

    private static readonly string[] SlotRu = { "Слот 1", "Слот 2", "Слот 3", "Слот 4" };
    private static readonly string[] SlotEn = { "Slot 1", "Slot 2", "Slot 3", "Slot 4" };
    private readonly string[] _slotRaw = new string[4];
    private readonly string[] _slotTxt = new string[4];
    private bool _slotRu;

    private string SlotSummary(int i, string data)
    {
        bool ru = NocturneText.IsRussian;
        if (ru != _slotRu)
        {
            _slotRu = ru;
            Array.Clear(_slotRaw, 0, _slotRaw.Length);
        }
        if (!string.Equals(_slotRaw[i], data))
        {
            _slotRaw[i] = data;
            _slotTxt[i] = NocturneOutfits.Summary(data);
        }
        return _slotTxt[i];
    }

    private void FavoriteRow(float x, ref float y, float w, int i)
    {
        ConfigEntry<string> slot = i < NocturneConfig.FavoriteOutfits.Length ? NocturneConfig.FavoriteOutfits[i] : null;
        string data = slot != null ? slot.Value : "";
        bool has = !string.IsNullOrWhiteSpace(data);
        var r = Ui.R(x, y, w, 26f);
        HoverFill(r);
        Lab(Ui.R(r.m_XMin + 4f, r.m_YMin, 52f, 26f), NocturneText.T(SlotRu[i & 3], SlotEn[i & 3]), _rowLabel);
        Lab(Ui.R(r.m_XMin + 58f, r.m_YMin, 88f, 26f), has ? SlotSummary(i & 3, data) : NocturneText.T("пусто", "empty"), _muted);

        var apply = Ui.R(Ui.Right(r) - 208f, r.m_YMin + 1f, 66f, 24f);
        var mine = Ui.R(Ui.Right(r) - 138f, r.m_YMin + 1f, 48f, 24f);
        var sel = Ui.R(Ui.Right(r) - 86f, r.m_YMin + 1f, 52f, 24f);
        var clr = Ui.R(Ui.Right(r) - 30f, r.m_YMin + 1f, 26f, 24f);
        if (SmallButton(apply, NocturneText.T("НАДЕТЬ", "APPLY"), has ? NocturneStyle.Current.Accent : Ui.C(0.5f, 0.55f, 0.62f, 1f)) && has)
            NocturneToast.Push(NocturneText.T("Образ", "Outfit"), NocturneOutfits.Apply(PlayerControl.LocalPlayer, data) ? NocturneText.T("надет", "applied") : NocturneText.T("не готов", "not ready"), 2f, NocturneNotifyKind.Info);
        if (SmallButton(mine, NocturneText.T("МОЙ", "MINE"), Ui.C(0.5f, 0.55f, 0.62f, 1f)) && slot != null)
        {
            string cap = NocturneOutfits.Capture(PlayerControl.LocalPlayer);
            if (cap.Length > 0)
                slot.Value = cap;
        }
        if (SmallButton(sel, NocturneText.T("ВЫБР.", "SEL."), _outfitPickSlot == i ? NocturneStyle.Current.Accent : Ui.C(0.5f, 0.55f, 0.62f, 1f)) && slot != null)
        {
            _outfitPickSlot = _outfitPickSlot == i ? -1 : i;
            NocturneToast.Push(NocturneText.T("Образ", "Outfit"), _outfitPickSlot == i ? NocturneText.T($"Слот {i + 1}: выбери игрока", $"Slot {i + 1}: pick a player") : NocturneText.T("список закрыт", "list closed"), 1.6f, NocturneNotifyKind.Info);
        }
        if (SmallButton(clr, "✕", Ui.C(0.9f, 0.4f, 0.4f, 1f)) && slot != null)
            slot.Value = "";
        y += 30f;
    }

    [HideFromIl2Cpp]
    private void DrawEmpty(Rect area, NocturneIcon icon, string msg)
    {
        NocturnePalette p = NocturneStyle.Current;
        float s = 66f;
        var ic = Ui.R(Ui.Mid(area).x - s / 2f, area.m_YMin + area.m_Height * 0.30f, s, s);
        NocturneStyle.FillRounded(Ui.R(ic.m_XMin - 12f, ic.m_YMin - 12f, s + 24f, s + 24f), Pane.A(p.Accent, 0.06f), 22);
        NocturneIcons.Draw(icon, ic, Pane.A(p.Muted, 0.55f));
        Lab(Ui.R(area.m_XMin, Ui.Bottom(ic) + 16f, area.m_Width, 24f), msg, _centerMuted);
    }

    [HideFromIl2Cpp]
    private static void OpenWallpaperDir()
    {
        {
            string dir = Patches.NocturneMainArt.SkinDir;
            System.IO.Directory.CreateDirectory(dir);
            Application.OpenURL("file:///" + dir.Replace('\\', '/'));
        }    }

    private static void OpenMenuBgDir()
    {
        {
            string dir = NocturneMenuBg.Dir;
            System.IO.Directory.CreateDirectory(dir);
            Application.OpenURL("file:///" + dir.Replace('\\', '/'));
        }    }

    private static void ReloadMenuBg()
    {
        NocturneMenuBg.Reload();
        NocturneToast.Push(NocturneText.T("Фон меню", "Menu background"),
            NocturneText.T("Картинка перечитана.", "Picture reloaded."), 2.2f, NocturneNotifyKind.Success);
    }

    private static void ReloadWallpaper()
    {
        Patches.NocturneMainArt.ReloadManual();
        NocturneToast.Push(NocturneText.T("Обои", "Wallpaper"),
            NocturneText.T("Картинка перечитана.", "Picture reloaded."), 2.2f, NocturneNotifyKind.Success);
    }

    private readonly Dictionary<object, string> _numStr = new Dictionary<object, string>();
    private readonly Dictionary<object, float> _numVal = new Dictionary<object, float>();

    private const float SwW = 28f, SwH = 22f, SwGap = 6f;

    private static int ThemeCols(float w) => Ui.Max(1, Ui.FloorToInt((w + SwGap) / (SwW + SwGap)));

    private static float ThemeGridHeight(float w) =>
        Ui.CeilToInt((float)NocturneStyle.ThemeCount / ThemeCols(w)) * (SwH + SwGap) - SwGap;

    private bool _hueDrag;

    private float _collapseAt = -9f;
    private bool _collapseMost;

    private static string TabBlurb(int tab) => tab switch
    {
        0 => NocturneText.T("О моде, клавиши и быстрые действия", "About, hotkeys and quick actions"),
        1 => NocturneText.T("Отображение, чат и уведомления", "Display, chat and notifications"),
        2 => NocturneText.T("Комната, хост и клоны игроков", "Room, host tools and player clones"),
        3 => NocturneText.T("Камера, облик и эффекты", "Camera, look and effects"),
        4 => NocturneText.T("Выбранный игрок и действия над ним", "Selected player and what you can do to them"),
        5 => NocturneText.T("Собрания, игроки, карта и задания", "Meetings, players, map and tasks"),
        6 => NocturneText.T("Списки доступа, фильтры и защита", "Access lists, filters and shields"),
        7 => NocturneText.T("Платформа, уровень, соединение и сервер", "Platform, level, connection and server"),
        8 => NocturneText.T("Власть хоста, настройки и роли", "Host powers, options and roles"),
        SettingsTab => NocturneText.T("Интерфейс, клавиши и прочее", "Interface, keys and other"),
        FavTab => NocturneText.T("Закреплённые и недавние функции", "Pinned and recent features"),
        _ => string.Empty,
    };

    private readonly Dictionary<int, float> _hov = new Dictionary<int, float>();

    private static readonly Dictionary<KeyCode, string> _keyStr = new Dictionary<KeyCode, string>();
    private static string KeyName(ConfigEntry<KeyCode> key) =>
        key != null ? NocturneKeys.Prefix(NocturneKeys.Mod(key)) + KeyStr(key.Value) : "?";

    private static string KeyDisp(ConfigEntry<KeyCode> key) =>
        key == null || key.Value == KeyCode.None ? "—" : NocturneKeys.Prefix(NocturneKeys.Mod(key)) + KeyStr(key.Value);
    private readonly Dictionary<string, float> _labW = new Dictionary<string, float>();
    private readonly Dictionary<string, float> _hintW = new Dictionary<string, float>();
    private readonly Dictionary<string, float> _valW = new Dictionary<string, float>();
    private readonly Dictionary<string, float> _cardW = new Dictionary<string, float>();
    private int _labFont = -1;

    private sealed class Lc
    {
        internal string Text;
        internal GUIContent C;
        internal GUIContent Plain;
        internal bool Tag;
        internal readonly GUIContent[] Fade = new GUIContent[8];
    }

    private Dictionary<string, Lc> _labC = new Dictionary<string, Lc>();
    private Dictionary<string, Lc> _labOld = new Dictionary<string, Lc>();
    private readonly Dictionary<GUIStyle, Color> _tcs = new Dictionary<GUIStyle, Color>();
    private readonly Dictionary<int, string> _names = new Dictionary<int, string>();
    private readonly Dictionary<byte, int> _dotIds = new Dictionary<byte, int>();
    private readonly Dictionary<int, string> _lines = new Dictionary<int, string>();
    private float _namesAt;
    private float _linesAt;
    private int _fontMode;

    private bool Btn(Rect r) => (NocturneStyle.Lite || !NocturneStyle.Painting) && GUI.Button(r, NocturneStyle.Blank, _invisible);

    private const int TagHost = 1, TagDead = 2, TagMe = 3;

    private readonly Dictionary<(object, int), string> _rowLines = new Dictionary<(object, int), string>();
    private float _rowLinesAt;

    private Color _accentApplied = Ui.C(-1f, -1f, -1f, -1f);

    private static Color Rgb(byte r, byte g, byte b) => Ui.C(r / 255f, g / 255f, b / 255f, 1f);
}
