using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Nocturne;

public sealed class NocturneSnow : MonoBehaviour
{
    private sealed class Flake
    {
        public Transform Tr;
        public SpriteRenderer Sr;
        public Color Col;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Fall;
        public float Drift;
        public float Phase;
        public float Spin;
        public float Rot;
        public float Flap;
        public float Angle;
        public float Size;
        public float Alpha;
        public float Wait;
        public float Depth;
        public float BaseX;
        public float BaseY;
        public float Flutter;
        public float Twinkle;
        public bool Fog;
    }

    private const int PerFrame = 48;
    private const int Order = 500;
    private const int FlashOrder = 501;

    private static readonly (int Art, float Share, int Cap)[] Preset =
    {
        (0, 0f, 0),
        (1, 1f, 420),
        (2, 1f, 420),
        (6, 1f, 360),
        (7, 1f, 360),
        (3, 0.08f, 30),
        (14, 0.35f, 170),
        (5, 0.09f, 16),
        (0, 0.55f, 260),
        (12, 0.1f, 40),
        (4, 0.7f, 300),
        (0, 0.9f, 320),
        (8, 0.42f, 170),
        (14, 0.5f, 210),
        (2, 1f, 460),
        (9, 0.55f, 220),
        (12, 0.3f, 140),
        (1, 1f, 540),
        (16, 0.14f, 26),
        (17, 0.5f, 240),
        (18, 0.12f, 34),
        (19, 0.07f, 20),
        (9, 1f, 160)
    };

    internal static int PresetCount => Preset.Length;

    private static readonly Color[] Leaves =
    {
        Ui.C(0.85f, 0.42f, 0.12f, 0.95f),
        Ui.C(0.72f, 0.20f, 0.12f, 0.95f),
        Ui.C(0.92f, 0.68f, 0.18f, 0.95f),
        Ui.C(0.55f, 0.35f, 0.13f, 0.95f)
    };

    private static readonly Color[] Petals =
    {
        Ui.C(1f, 0.72f, 0.82f, 0.95f),
        Ui.C(1f, 0.82f, 0.89f, 0.95f),
        Ui.C(0.96f, 0.60f, 0.76f, 0.95f)
    };

    private static readonly Color[] Sparks =
    {
        Ui.C(1f, 0.92f, 0.35f, 1f),
        Ui.C(0.72f, 1f, 0.42f, 1f),
        Ui.C(1f, 1f, 0.72f, 1f)
    };

    private static readonly Color[] Neon =
    {
        Ui.C(1f, 0.32f, 0.72f, 1f),
        Ui.C(0.35f, 0.9f, 1f, 1f),
        Ui.C(0.72f, 1f, 0.42f, 1f)
    };

    private static readonly Color[] AuroraColors =
    {
        Ui.C(0.35f, 1f, 0.62f, 1f),
        Ui.C(0.35f, 0.85f, 1f, 1f),
        Ui.C(0.66f, 0.5f, 1f, 1f),
        Ui.C(0.3f, 1f, 0.85f, 1f)
    };

    private static readonly Color[] Feathers =
    {
        Ui.C(1f, 0.98f, 0.96f, 1f),
        Ui.C(0.9f, 0.95f, 1f, 1f),
        Ui.C(1f, 0.93f, 0.96f, 1f),
        Ui.C(0.94f, 0.9f, 1f, 1f)
    };

    private static readonly Color[] Butterflies =
    {
        Ui.C(1f, 0.45f, 0.75f, 1f),
        Ui.C(0.45f, 0.9f, 1f, 1f),
        Ui.C(1f, 0.85f, 0.35f, 1f),
        Ui.C(0.7f, 0.65f, 1f, 1f)
    };

    private static readonly Color[] Balloons =
    {
        Ui.C(1f, 0.45f, 0.55f, 1f),
        Ui.C(0.5f, 0.95f, 0.65f, 1f),
        Ui.C(1f, 0.82f, 0.35f, 1f),
        Ui.C(0.65f, 0.6f, 1f, 1f),
        Ui.C(0.45f, 0.85f, 1f, 1f)
    };

    private static readonly List<Flake> _live = new List<Flake>();
    private static readonly Sprite[] _art = new Sprite[21];
    private static GameObject _flashGo;
    private static SpriteRenderer _flashSr;
    private int _type;
    private float _flash;
    private float _nextBolt;
    private static int _fog;
    private float _boltGap;

    public void Update()
    {
        int type = Ui.Clamp(NocturneConfig.LobbyWeather.Value, 0, Preset.Length - 1);
        if (type == 0 || !Allowed())
        {
            if (_type != 0)
            {
                _type = 0;
                Clear();
            }
            return;
        }

        Camera cam = Camera.main;
        if (cam == null)
            return;

        if (_type != type)
        {
            _type = type;
            Clear();
        }

        int n = Count(type, NocturneConfig.LobbySnowAmount.Value);
        if (_live.Count != n)
            Fit(cam, n, type);
        if (_live.Count == 0)
            return;

        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        float top = c.y + h + 0.6f;
        float bot = c.y - h - 0.6f;
        float dt = Ui.Min(Time.deltaTime, 0.1f);
        float t = Time.time;
        float wind = MathF.Sin(t * 0.37f) * 0.55f + MathF.Sin(t * 0.19f + 2.1f) * 0.45f;
        float gust = 1f + 0.6f * MathF.Sin(t * 0.11f);
        bool rain = type == 2 || type == 14;
        float leanHalf = rain ? -wind * gust * 0.12f : 0f;
        bool burst = type == 22;
        float burstX = 0f;
        float burstY = 0f;
        float burstLife = 0f;
        int burstSeed = 0;
        if (burst)
        {
            const float span = 1.9f;
            float bt = t / span;
            burstSeed = (int)MathF.Floor(bt);
            burstLife = (bt - burstSeed) * span;
            burstX = c.x + (Hash01(burstSeed * 3 + 1) - 0.5f) * w * 1.15f;
            burstY = c.y + (Hash01(burstSeed * 7 + 2) - 0.5f) * h * 0.95f;
        }

        if (type == 14)
            Bolt(cam, h, dt, t);

        Vector3 p = default;
        p.z = c.z + 6f;
        Vector3 sc = default;
        sc.z = 1f;
        Quaternion q = default;
        Color col = default;

        for (int i = 0; i < _live.Count; i++)
        {
            Flake f = _live[i];
            float py;

            switch (type)
            {
                case 1:
                case 11:
                case 17:
                {
                    if (f.Y < bot || f.X < c.x - w - 1.5f || f.X > c.x + w + 1.5f)
                        Spawn(f, type, c, w, h, false);
                    else if (f.Y > top + 2f)
                        Spawn(f, type, c, w, h, false);

                    float gustK = type == 17 ? 2.6f : 1f;
                    f.X += wind * gust * f.Drift * gustK * dt;
                    f.Y -= f.Fall * dt;
                    py = f.Y;

                    if (f.Rot != 0f)
                    {
                        f.Angle = (f.Angle + f.Rot * dt) % 360f;
                        float half = f.Angle * Mathf.Deg2Rad * 0.5f;
                        q.z = MathF.Sin(half);
                        q.w = MathF.Cos(half);
                        f.Tr.rotation = q;
                    }
                    break;
                }

                case 2:
                case 14:
                {
                    float gustK = type == 14 ? 1.7f : 1f;
                    f.X += wind * gust * f.Drift * gustK * 2.4f * dt;
                    f.Y -= f.Fall * dt;
                    if (f.Y < bot || f.X < c.x - w - 1.5f || f.X > c.x + w + 1.5f)
                        Spawn(f, type, c, w, h, false);

                    q.z = MathF.Sin(leanHalf);
                    q.w = MathF.Cos(leanHalf);
                    f.Tr.rotation = q;
                    py = f.Y;
                    break;
                }

                case 3:
                case 4:
                case 19:
                {
                    f.Y -= f.Fall * dt;
                    f.X += (wind * gust * f.Drift + MathF.Sin(t * 0.8f + f.Phase) * f.Drift * 0.35f) * dt;
                    if (f.Y < bot || f.X < c.x - w - 1.5f || f.X > c.x + w + 1.5f)
                        Spawn(f, type, c, w, h, false);
                    else if (f.Y > top + 2f)
                        Spawn(f, type, c, w, h, false);

                    py = f.Y;
                    if (f.Rot != 0f)
                    {
                        f.Angle = (f.Angle + f.Rot * dt) % 360f;
                        float half = f.Angle * Mathf.Deg2Rad * 0.5f;
                        q.z = MathF.Sin(half);
                        q.w = MathF.Cos(half);
                        f.Tr.rotation = q;
                    }
                    break;
                }

                case 5:
                case 20:
                {
                    f.X += f.Vx * dt;
                    if (MathF.Abs(f.X - c.x) > w + 1.5f)
                        Spawn(f, type, c, w, h, false);
                    else if (MathF.Abs(f.Y - c.y) > h + 1.5f)
                        f.Y = c.y + Random.Range(-h * 0.6f, h * 0.85f);

                    float a = t * f.Spin + f.Phase;
                    py = f.Y + (MathF.Sin(a) + MathF.Sin(a * 2.3f + 1.7f) * 0.4f) * f.Drift;
                    if (type == 20)
                    {
                        sc.x = f.Size * (0.32f + 0.68f * MathF.Abs(MathF.Cos(t * f.Flap + f.Phase)));
                        sc.y = f.Size;
                    }
                    else
                    {
                        sc.x = f.Size;
                        sc.y = f.Size * (0.7f + 0.3f * MathF.Sin(t * f.Flap + f.Phase));
                    }

                    f.Tr.localScale = sc;
                    break;
                }

                case 6:
                case 13:
                case 15:
                {
                    f.X += (f.Vx + MathF.Cos(t * 0.8f + f.Phase) * f.Drift) * dt;
                    f.Y += (f.Vy + MathF.Sin(t * 1.1f + f.Phase * 1.7f) * f.Drift) * dt;
                    if (f.X > c.x + w + 1f)
                        f.X -= 2f * w + 2f;
                    else if (f.X < c.x - w - 1f)
                        f.X += 2f * w + 2f;
                    if (f.Y > c.y + h + 1f)
                        f.Y -= 2f * h + 2f;
                    else if (f.Y < c.y - h - 1f)
                        f.Y += 2f * h + 2f;

                    py = f.Y;
                    float blink = 0.5f + 0.5f * MathF.Sin(t * f.Spin + f.Phase);
                    float pulse = type == 6
                        ? 0.12f + 0.88f * blink * MathF.Sqrt(blink)
                        : type == 15 ? 0.22f + 0.78f * blink * blink : 0.35f + 0.65f * blink;
                    col = f.Col;
                    col.a = f.Alpha * pulse;
                    f.Sr.color = col;
                    break;
                }

                case 7:
                case 18:
                    f.X += f.Vx * dt;
                    if (MathF.Abs(f.X - c.x) > w + f.Size)
                        Spawn(f, type, c, w, h, false);
                    else if (MathF.Abs(f.Y - c.y) > h + f.Size * 0.35f)
                        f.Y = c.y + Random.Range(-h * 0.8f, h * 0.8f);
                    py = f.Y + MathF.Sin(t * 0.2f + f.Phase) * 0.3f;
                    break;

                case 8:
                {
                    f.Y -= f.Fall * dt;
                    f.X += (MathF.Sin(t * f.Spin + f.Phase) * f.Drift + wind * 0.4f) * dt;
                    if (f.Y > top || f.X < c.x - w - 1f || f.X > c.x + w + 1f)
                        Spawn(f, type, c, w, h, false);
                    else if (f.Y < bot - 1.5f)
                    {
                        Spawn(f, type, c, w, h, false);
                        f.Y = top - Random.Range(0f, 0.4f);
                    }

                    py = f.Y;
                    float k = Math.Clamp((f.Y - bot) / (top - bot), 0f, 1f);
                    col.r = 1f;
                    col.g = 0.85f - 0.6f * k;
                    col.b = 0.3f - 0.25f * k;
                    col.a = f.Alpha * Math.Min(1f, (1f - k) * 1.6f) * (0.75f + 0.25f * MathF.Sin(t * 17f + f.Phase));
                    f.Sr.color = col;
                    break;
                }

                case 9:
                    if (f.Wait > 0f)
                    {
                        f.Wait -= dt;
                        if (f.Wait > 0f)
                            continue;
                        Spawn(f, type, c, w, h, false);
                    }

                    f.X += f.Vx * dt;
                    f.Y += f.Vy * dt;
                    if (f.Y < bot || f.X < c.x - w - 3f)
                    {
                        f.Wait = Random.Range(0.3f, 3.5f);
                        f.Sr.enabled = false;
                        continue;
                    }
                    py = f.Y;
                    break;

                case 10:
                {
                    f.Y -= f.Fall * dt;
                    f.X += (wind * gust * f.Drift + MathF.Sin(t * 1.1f + f.Phase) * f.Drift * 0.4f) * dt;
                    if (f.Y < bot || f.X < c.x - w - 1.5f || f.X > c.x + w + 1.5f)
                        Spawn(f, type, c, w, h, false);
                    else if (f.Y > top + 2f)
                        Spawn(f, type, c, w, h, false);

                    py = f.Y;
                    if (f.Rot != 0f)
                    {
                        f.Angle = (f.Angle + f.Rot * dt) % 360f;
                        float half = f.Angle * Mathf.Deg2Rad * 0.5f;
                        q.z = MathF.Sin(half);
                        q.w = MathF.Cos(half);
                        f.Tr.rotation = q;
                    }

                    if (f.Flap > 0f)
                    {
                        sc.x = f.Size * (0.35f + 0.65f * MathF.Abs(MathF.Cos(t * f.Flap + f.Phase)));
                        sc.y = f.Size;
                        f.Tr.localScale = sc;
                    }
                    break;
                }

                case 12:
                {
                    f.Y += f.Fall * dt;
                    f.X += MathF.Sin(t * f.Spin + f.Phase) * f.Drift * dt;
                    if (f.Y > top + 1.5f || f.X > c.x + w + 1f || f.X < c.x - w - 1f)
                        Spawn(f, type, c, w, h, false);

                    py = f.Y;
                    float k = Math.Clamp((top - f.Y) / 1.2f, 0f, 1f);
                    sc.x = f.Size * k;
                    sc.y = f.Size * k;
                    f.Tr.localScale = sc;
                    col = f.Col;
                    col.a = f.Alpha * k;
                    f.Sr.color = col;
                    break;
                }

                case 16:
                    f.X += f.Vx * dt;
                    f.Y += f.Vy * dt;
                    if (f.Y < bot || f.X > c.x + w + 2f || f.X < c.x - w - 2f)
                        Spawn(f, type, c, w, h, false);

                    py = f.Y;
                    break;

                case 21:
                {
                    f.Y -= f.Fall * dt;
                    f.X += (MathF.Sin(t * 0.62f + f.Phase) * f.Drift + wind * 0.25f) * dt;
                    if (f.Y > top + 1.5f || f.X < c.x - w - 2f || f.X > c.x + w + 2f)
                        Spawn(f, type, c, w, h, false);

                    py = f.Y;
                    float tilt = MathF.Sin(t * 0.7f + f.Phase) * 0.1f + wind * 0.06f;
                    q.z = MathF.Sin(tilt * 0.5f);
                    q.w = MathF.Cos(tilt * 0.5f);
                    f.Tr.rotation = q;
                    break;
                }

                case 22:
                {
                    float grow = 1f - MathF.Exp(-burstLife * 4.2f);
                    float rad = f.Vx * grow;
                    f.X = burstX + MathF.Cos(f.Angle) * rad;
                    f.Y = burstY + MathF.Sin(f.Angle) * rad * 0.9f - 1.3f * burstLife * burstLife;
                    py = f.Y;

                    float fade = Math.Clamp(burstLife * 6f, 0f, 1f) * Math.Clamp((1.75f - burstLife) / 0.85f, 0f, 1f);
                    col = Color.HSVToRGB(Ui.Repeat(f.Angle / 6.2832f + burstSeed * 0.137f, 1f), 0.72f, 1f);
                    col.a = f.Alpha * fade * (0.6f + 0.4f * MathF.Sin(t * 22f + f.Phase));
                    f.Sr.color = col;
                    sc.x = f.Size * (0.5f + 0.8f * fade);
                    sc.y = sc.x;
                    f.Tr.localScale = sc;
                    break;
                }

                default:
                    py = f.Y;
                    break;
            }

            if (f.Flutter > 0f)
            {
                sc.x = f.BaseX * (0.18f + 0.82f * MathF.Abs(MathF.Cos(t * f.Flutter + f.Phase)));
                sc.y = f.BaseY;
                f.Tr.localScale = sc;
            }

            if (f.Twinkle > 0f)
            {
                float tk = 0.5f + 0.5f * MathF.Sin(t * f.Twinkle + f.Phase);
                col = f.Col;
                col.a = f.Alpha * (0.3f + 0.7f * tk);
                f.Sr.color = col;
            }

            p.x = f.X;
            p.y = py;
            f.Tr.position = p;
        }
    }

    private static bool Allowed()
    {
        if (MeetingHud.Instance != null || ExileController.Instance != null || IntroCutscene.Instance != null || Minigame.Instance != null)
            return false;

        MapBehaviour map = MapBehaviour.Instance;
        if (map != null && map.isActiveAndEnabled)
            return false;
        if (LobbyBehaviour.Instance != null)
            return true;
        if (ShipStatus.Instance == null)
            return false;
        return NocturneConfig.LobbyWeatherGame == null || NocturneConfig.LobbyWeatherGame.Value;
    }

    private void Bolt(Camera cam, float h, float dt, float t)
    {
        if (_nextBolt <= 0f)
            _nextBolt = t + Random.Range(1.5f, 5f);

        if (t > _nextBolt)
        {
            _nextBolt = t + Random.Range(4.5f, 11f);
            _flash = Random.Range(0.75f, 1f);
            _boltGap = Random.Range(0.09f, 0.2f);
        }

        if (_boltGap > 0f)
        {
            _boltGap -= dt;
            if (_boltGap <= 0f)
                _flash = Ui.Max(_flash, 0.6f);
        }

        if (_flash <= 0f)
        {
            if (_flashSr != null)
                _flashSr.color = Ui.C(0f, 0f, 0f, 0f);
            return;
        }

        _flash = Ui.Max(0f, _flash - dt * 2.2f);
        if (_flashSr == null)
        {
            _flashGo = new GameObject("nocturne_weather_flash");
            _flashGo.transform.SetParent(transform, false);
            _flashSr = _flashGo.AddComponent<SpriteRenderer>();
            _flashSr.sprite = Art(20);
            _flashSr.sortingOrder = FlashOrder;
        }

        Vector3 c = cam.transform.position;
        _flashGo.transform.position = Ui.V3(c.x, c.y, c.z + 7f);
        _flashGo.transform.localScale = Ui.V3(h * cam.aspect * 1.32f, h * 1.32f, 1f);
        float flick = 0.55f + 0.45f * MathF.Abs(MathF.Sin(t * 47f + 1.3f));
        _flashSr.color = Ui.C(0.78f, 0.86f, 1f, 0.17f * _flash * flick);
    }

    private static int Count(int type, int amount)
    {
        var pre = Preset[type];
        int n = Ui.Clamp(Ui.RoundToInt(amount * pre.Share), 2, pre.Cap);
        if (NocturneConfig.LiteMenu != null && NocturneConfig.LiteMenu.Value)
            n = Ui.Max(2, n / 2);
        return n;
    }

    private void Fit(Camera cam, int n, int type)
    {
        while (_live.Count > n)
        {
            int last = _live.Count - 1;
            if (_live[last].Fog)
                _fog--;
            Destroy(_live[last].Tr.gameObject);
            _live.RemoveAt(last);
        }
        if (_live.Count >= n)
            return;

        Sprite s = Art(Preset[type].Art);
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        int stop = Ui.Min(n, _live.Count + PerFrame);

        while (_live.Count < stop)
        {
            var go = new GameObject("nocturne_weather");
            go.transform.SetParent(transform, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = Order;

            var f = new Flake { Tr = go.transform, Sr = sr };
            Spawn(f, type, c, w, h, true);
            _live.Add(f);
        }
    }

    private static float DepthAlpha(float d) => Ui.Clamp01(0.5f + 0.5f * ((d - 0.65f) / 0.7f));

    private static void Spawn(Flake f, int type, Vector3 c, float w, float h, bool first)
    {
        float sx;
        float sy;
        Color col;
        float top = c.y + h + 0.6f;
        float bot = c.y - h - 0.6f;

        f.Phase = Random.Range(0f, 10f);
        f.Spin = Random.Range(0.6f, 1.8f);
        f.Drift = 0f;
        f.Rot = 0f;
        f.Flap = 0f;
        f.Alpha = 1f;
        f.Depth = Random.Range(0.65f, 1.35f);
        f.Flutter = 0f;
        f.Twinkle = 0f;
        f.Sr.enabled = true;
        f.Sr.sprite = Art(Preset[type].Art);

        if (f.Fog)
        {
            _fog--;
            f.Fog = false;
        }

        switch (type)
        {
            case 1:
            case 17:
            {
                bool blizzard = type == 17;
                float s = Random.Range(0.05f, 0.12f) * (blizzard ? 1.35f : 1f);
                sx = s * f.Depth;
                sy = sx;
                col = Color.Lerp(Ui.C(1f, 1f, 1f, 1f), Ui.C(0.78f, 0.88f, 1f, 1f), Random.Range(0f, 0.45f));
                col.a = Random.Range(0.55f, 0.95f) * DepthAlpha(f.Depth);
                f.Alpha = col.a;
                f.Fall = Random.Range(1f, 2.6f) * f.Depth * (blizzard ? 2.1f : 1f);
                f.Drift = Random.Range(0.6f, 1.5f);
                if (Random.value < (blizzard ? 0.5f : 0.38f))
                {
                    f.Sr.sprite = Art(1);
                    f.Rot = Random.Range(-60f, 60f);
                    f.Angle = Random.Range(0f, 360f);
                    f.Twinkle = Random.Range(1.2f, 3.4f);
                }
                else
                    f.Sr.sprite = Art(0);
                break;
            }
            case 2:
            case 14:
            {
                bool lite = NocturneConfig.LiteMenu != null && NocturneConfig.LiteMenu.Value;
                int fogCap = lite ? 9 : 18;
                if (type == 14 && _fog < fogCap && Random.value < 0.5f)
                {
                    _fog++;
                    f.Fog = true;
                    bool big = Random.value < 0.45f;
                    float cs = (big ? Random.Range(10f, 16f) : Random.Range(6f, 9f)) * f.Depth;
                    f.Size = cs;
                    f.Sr.sprite = Art(5);
                    sx = cs;
                    sy = cs * 0.38f;
                    col = big ? Ui.C(0.5f, 0.56f, 0.7f, Random.Range(0.05f, 0.085f)) : Ui.C(0.56f, 0.62f, 0.76f, Random.Range(0.09f, 0.15f));
                    f.Fall = Random.Range(0.15f, 0.45f);
                    f.Drift = Random.Range(0.2f, 0.45f);
                    break;
                }

                bool near = Random.value < 0.32f;
                float s = Random.Range(0.028f, 0.06f) * (near ? 2.2f : 1f);
                sx = s * 0.42f * f.Depth;
                sy = s * 7.5f * f.Depth;
                col = Ui.C(0.66f, 0.8f, 1f, (near ? Random.Range(0.14f, 0.28f) : Random.Range(0.3f, 0.62f)) * DepthAlpha(f.Depth));
                f.Fall = Random.Range(8f, 14f) * f.Depth * (near ? 1.35f : 1f) * (type == 14 ? 1.55f : 1f);
                f.Drift = Random.Range(0.25f, 0.5f);
                break;
            }
            case 3:
            {
                float s = Random.Range(0.11f, 0.21f);
                bool pointy = Random.value < 0.6f;
                f.Sr.sprite = Art(pointy ? 6 : 10);
                sx = s * (pointy ? 0.95f : 1.1f) * f.Depth;
                sy = s * 1.15f * f.Depth;
                col = Color.Lerp(Leaves[Random.Range(0, Leaves.Length)], Leaves[Random.Range(0, Leaves.Length)], Random.Range(0f, 0.45f));
                col.a = Random.Range(0.85f, 1f);
                f.Fall = Random.Range(0.55f, 1.35f) * f.Depth;
                f.Drift = Random.Range(1.1f, 2.4f);
                f.Rot = Random.Range(-140f, 140f);
                f.Angle = Random.Range(0f, 360f);
                f.Flutter = Random.Range(2.2f, 5.2f);
                break;
            }
            case 4:
            {
                float s = Random.Range(0.06f, 0.13f);
                f.Sr.sprite = Random.value < 0.65f ? Art(7) : Art(15);
                sx = s * 0.8f * f.Depth;
                sy = s * f.Depth;
                col = Color.HSVToRGB(Random.value, Random.Range(0.7f, 0.95f), 1f);
                f.Fall = Random.Range(1.1f, 2.6f) * f.Depth;
                f.Drift = Random.Range(0.9f, 2f);
                f.Rot = Random.Range(-320f, 320f);
                f.Angle = Random.Range(0f, 360f);
                f.Flutter = Random.Range(6f, 12f);
                break;
            }
            case 5:
            {
                float s = Random.Range(0.6f, 1.15f) * f.Depth;
                f.Size = s;
                sx = s;
                sy = s;
                col = Ui.C(0.06f, 0.045f, 0.09f, Random.Range(0.82f, 0.96f));
                f.Vx = Random.Range(2.2f, 4.4f) * (Random.value < 0.5f ? -1f : 1f) * f.Depth;
                f.Drift = Random.Range(0.25f, 0.7f);
                f.Spin = Random.Range(1.3f, 2.6f);
                f.Flap = Random.Range(22f, 30f);
                f.X = first ? c.x + Random.Range(-w, w) : c.x - Math.Sign(f.Vx) * (w + 1.2f);
                f.Y = c.y + Random.Range(-h * 0.6f, h * 0.85f);
                break;
            }
            case 6:
            {
                float s = Random.Range(0.3f, 0.62f) * f.Depth;
                sx = s;
                sy = s;
                col = Color.Lerp(Sparks[Random.Range(0, Sparks.Length)], Ui.C(1f, 0.95f, 0.55f, 1f), Random.Range(0f, 0.5f));
                f.Alpha = Random.Range(0.55f, 1f) * DepthAlpha(f.Depth);
                f.Twinkle = Random.Range(1.8f, 3.8f);
                f.Vx = Random.Range(-0.26f, 0.26f);
                f.Vy = Random.Range(-0.18f, 0.18f);
                f.Drift = Random.Range(0.4f, 0.9f);
                f.Spin = Random.Range(1.2f, 3f);
                f.X = c.x + Random.Range(-w, w);
                f.Y = c.y + Random.Range(-h, h);
                break;
            }
            case 7:
            {
                float s = Random.Range(5f, 15f) * f.Depth;
                f.Size = s;
                sx = s;
                sy = s * Random.Range(0.3f, 0.65f);
                col = Ui.C(0.82f, 0.88f, 0.98f, Random.Range(0.05f, 0.14f) * DepthAlpha(f.Depth));
                f.Vx = Random.Range(0.15f, 0.5f) * (Random.value < 0.5f ? -1f : 1f);
                f.X = first ? c.x + Random.Range(-w, w) : c.x - Math.Sign(f.Vx) * (w + s * 0.5f);
                f.Y = c.y + Random.Range(-h * 0.8f, h * 0.8f);
                break;
            }
            case 8:
            {
                float s = Random.Range(0.09f, 0.26f) * f.Depth;
                sx = s;
                sy = s;
                col = Color.Lerp(Ui.C(1f, 0.8f, 0.25f, 1f), Ui.C(1f, 0.42f, 0.09f, 1f), Random.value);
                f.Fall = -Random.Range(0.9f, 2.4f) * f.Depth;
                f.Drift = Random.Range(0.3f, 1f);
                f.Alpha = Random.Range(0.65f, 1f);
                f.X = c.x + Random.Range(-w, w);
                f.Y = first ? c.y + Random.Range(-h, h) : bot - Random.Range(0f, 1f);
                break;
            }
            case 9:
            {
                if (first)
                {
                    f.Wait = Random.Range(0f, 3.5f);
                    f.Sr.enabled = false;
                    return;
                }

                float ang = Random.Range(203f, 237f) * Mathf.Deg2Rad;
                float speed = Random.Range(11f, 17f);
                f.Vx = MathF.Cos(ang) * speed;
                f.Vy = MathF.Sin(ang) * speed;
                sx = Random.Range(2.2f, 4.2f);
                sy = Random.Range(0.5f, 0.9f);
                col = Ui.C(0.82f, 0.92f, 1f, Random.Range(0.75f, 1f));
                f.X = c.x + Random.Range(-w * 0.4f, w * 1.3f);
                f.Y = c.y + h + 0.5f + Random.Range(0f, 1.2f);

                Quaternion q = default;
                q.z = MathF.Sin(ang * 0.5f);
                q.w = MathF.Cos(ang * 0.5f);
                f.Tr.rotation = q;
                break;
            }
            case 10:
            {
                float s = Random.Range(0.11f, 0.22f) * f.Depth;
                f.Size = s;
                f.Sr.sprite = Random.value < 0.7f ? Art(4) : Art(13);
                sx = s;
                sy = s;
                col = Petals[Random.Range(0, Petals.Length)];
                f.Fall = Random.Range(0.5f, 1.25f) * f.Depth;
                f.Drift = Random.Range(0.8f, 1.8f);
                f.Rot = Random.Range(-80f, 80f);
                f.Angle = Random.Range(0f, 360f);
                f.Flutter = Random.Range(3f, 6.5f);
                break;
            }
            case 11:
            {
                float s = Random.Range(0.045f, 0.11f) * f.Depth;
                sx = s;
                sy = s;
                col = Ui.C(0.72f, 0.73f, 0.78f, Random.Range(0.26f, 0.6f) * DepthAlpha(f.Depth));
                f.Fall = Random.Range(0.6f, 1.6f) * f.Depth;
                f.Drift = Random.Range(0.4f, 1f);
                f.Rot = Random.Range(-25f, 25f);
                break;
            }
            case 12:
            {
                float s = Random.Range(0.18f, 0.45f) * f.Depth;
                f.Size = s;
                sx = s;
                sy = s;
                col = Color.Lerp(Ui.C(0.7f, 0.92f, 1f, 1f), Ui.C(0.92f, 0.82f, 1f, 1f), Random.Range(0f, 0.55f));
                col.a = Random.Range(0.25f, 0.55f);
                f.Fall = Random.Range(0.5f, 1.3f) * f.Depth;
                f.Drift = Random.Range(0.2f, 0.7f);
                f.Spin = Random.Range(0.8f, 2f);
                f.X = c.x + Random.Range(-w, w);
                f.Y = first ? c.y + Random.Range(-h, h) : bot + Random.Range(0f, 0.8f);
                break;
            }
            case 13:
            {
                float s = Random.Range(0.14f, 0.34f) * f.Depth;
                sx = s;
                sy = s;
                col = Color.Lerp(Ui.C(1f, 0.92f, 0.6f, 1f), Ui.C(1f, 0.78f, 0.35f, 1f), Random.value);
                f.Alpha = Random.Range(0.5f, 1f);
                f.Twinkle = Random.Range(1.6f, 3.2f);
                f.Vx = Random.Range(-0.14f, 0.14f);
                f.Vy = Random.Range(0.04f, 0.2f);
                f.Drift = Random.Range(0.2f, 0.5f);
                f.Spin = Random.Range(0.6f, 1.8f);
                f.X = c.x + Random.Range(-w, w);
                f.Y = c.y + Random.Range(-h, h);
                break;
            }
            case 15:
            {
                float s = Random.Range(0.1f, 0.28f) * f.Depth;
                sx = s;
                sy = s;
                col = Color.Lerp(Ui.C(0.78f, 0.88f, 1f, 1f), Ui.C(0.9f, 0.95f, 1f, 1f), Random.value);
                f.Alpha = Random.Range(0.5f, 1f);
                f.Twinkle = Random.Range(0.9f, 2.4f);
                f.Vx = Random.Range(-0.08f, 0.08f);
                f.Vy = Random.Range(-0.08f, 0.08f);
                f.Drift = Random.Range(0.15f, 0.4f);
                f.Spin = Random.Range(0.5f, 1.6f);
                f.X = c.x + Random.Range(-w, w);
                f.Y = c.y + Random.Range(-h, h);
                break;
            }
            case 16:
            {
                float ang = Random.Range(200f, 250f) * Mathf.Deg2Rad;
                float speed = Random.Range(6f, 11f);
                f.Vx = MathF.Cos(ang) * speed;
                f.Vy = MathF.Sin(ang) * speed;
                sx = Random.Range(1.2f, 2.6f);
                sy = Random.Range(0.3f, 0.55f);
                col = Neon[Random.Range(0, Neon.Length)];
                f.Alpha = Random.Range(0.7f, 1f);
                f.Twinkle = Random.Range(2.5f, 5f);
                f.X = c.x + Random.Range(-w * 0.2f, w * 1.2f);
                f.Y = c.y + h + 0.5f + Random.Range(0f, 1.4f);

                Quaternion q = default;
                q.z = MathF.Sin(ang * 0.5f);
                q.w = MathF.Cos(ang * 0.5f);
                f.Tr.rotation = q;
                break;
            }
            case 18:
            {
                float s = Random.Range(6f, 14f) * f.Depth;
                f.Size = s;
                sx = s;
                sy = s * Random.Range(0.38f, 0.65f);
                col = AuroraColors[Random.Range(0, AuroraColors.Length)];
                col.a = Random.Range(0.05f, 0.11f) * DepthAlpha(f.Depth);
                f.Vx = Random.Range(0.08f, 0.3f) * (Random.value < 0.5f ? -1f : 1f);
                f.X = first ? c.x + Random.Range(-w, w) : c.x - Math.Sign(f.Vx) * (w + s * 0.5f);
                f.Y = c.y + Random.Range(-h * 0.55f, h * 0.85f);
                f.Alpha = col.a;
                f.Twinkle = Random.Range(0.12f, 0.3f);
                break;
            }
            case 19:
            {
                float s = Random.Range(0.16f, 0.3f) * f.Depth;
                sx = s * 0.6f;
                sy = s * 1.1f;
                col = Feathers[Random.Range(0, Feathers.Length)];
                col.a = Random.Range(0.7f, 0.95f);
                f.Alpha = col.a;
                f.Fall = Random.Range(0.35f, 0.8f) * f.Depth;
                f.Drift = Random.Range(0.7f, 1.6f);
                f.Rot = Random.Range(-60f, 60f);
                f.Angle = Random.Range(0f, 360f);
                f.Flutter = Random.Range(1.6f, 3.4f);
                break;
            }
            case 20:
            {
                float s = Random.Range(0.24f, 0.45f) * f.Depth;
                f.Size = s;
                sx = s;
                sy = s;
                col = Butterflies[Random.Range(0, Butterflies.Length)];
                f.Vx = Random.Range(1.1f, 2.6f) * (Random.value < 0.5f ? -1f : 1f) * f.Depth;
                f.Drift = Random.Range(0.25f, 0.6f);
                f.Spin = Random.Range(1.1f, 2.2f);
                f.Flap = Random.Range(11f, 17f);
                f.X = first ? c.x + Random.Range(-w, w) : c.x - Math.Sign(f.Vx) * (w + 1.2f);
                f.Y = c.y + Random.Range(-h * 0.7f, h * 0.8f);
                break;
            }
            case 21:
            {
                float s = Random.Range(0.7f, 1.35f) * f.Depth;
                f.Size = s;
                sx = s;
                sy = s;
                col = Balloons[Random.Range(0, Balloons.Length)];
                col.a = Random.Range(0.85f, 1f);
                f.Fall = -Random.Range(0.35f, 0.85f) * f.Depth;
                f.Drift = Random.Range(0.2f, 0.55f);
                f.Spin = Random.Range(0.4f, 1f);
                f.X = c.x + Random.Range(-w, w);
                f.Y = first ? c.y - h + Random.Range(0f, h * 2f) : bot - Random.Range(0.2f, 1.6f);
                break;
            }
            case 22:
            {
                float s = Random.Range(0.1f, 0.26f) * f.Depth;
                f.Size = s;
                sx = s;
                sy = s;
                col = Ui.C(1f, 1f, 1f, 1f);
                f.Alpha = Random.Range(0.7f, 1f);
                f.Angle = Random.Range(0f, 6.2832f);
                f.Vx = Random.Range(1.2f, 3.8f);
                f.Spin = Random.Range(18f, 30f);
                f.X = c.x;
                f.Y = c.y;
                break;
            }
            default:
            {
                float s = Random.Range(0.035f, 0.11f) * f.Depth;
                sx = s;
                sy = s;
                col = Ui.C(1f, 1f, 1f, Random.Range(0.45f, 0.95f));
                f.Fall = Random.Range(0.7f, 2.1f) * f.Depth;
                f.Drift = Random.Range(0.2f, 0.9f);
                break;
            }
        }

        bool falls = type <= 4 || type == 10 || type == 11 || type == 14 || type == 17 || type == 19;
        if (falls)
        {
            f.X = c.x + Random.Range(-w, w);
            f.Y = first ? c.y + Random.Range(-h, h) : top + Random.Range(0f, 1f);
        }

        f.Col = col;
        f.BaseX = sx;
        f.BaseY = sy;
        f.Tr.localScale = Ui.V3(sx, sy, 1f);
        f.Sr.color = col;
    }

    private static void Clear()
    {
        for (int i = 0; i < _live.Count; i++)
            Destroy(_live[i].Tr.gameObject);
        _live.Clear();

        if (_flashGo != null)
            Destroy(_flashGo);
        _flashGo = null;
        _flashSr = null;
        _fog = 0;
    }

    private static Sprite Art(int k)
    {
        if (_art[k] != null)
            return _art[k];

        switch (k)
        {
            case 0:
                _art[k] = Bake(16, 16, 16f, Dot);
                break;
            case 1:
                _art[k] = Bake(64, 64, 64f, SnowStar);
                break;
            case 2:
                _art[k] = Bake(64, 64, 64f, Glow);
                break;
            case 3:
                _art[k] = Bake(64, 32, 64f, Bat);
                break;
            case 4:
                _art[k] = Bake(32, 32, 32f, Petal);
                break;
            case 5:
                _art[k] = Bake(64, 64, 64f, Mist);
                break;
            case 6:
                _art[k] = Bake(96, 96, 96f, Leaf);
                break;
            case 10:
                _art[k] = Bake(96, 96, 96f, Leaf2);
                break;
            case 7:
                _art[k] = Bake(64, 16, 64f, Confetti);
                break;
            case 8:
                _art[k] = Bake(64, 64, 64f, Bubble);
                break;
            case 9:
                _art[k] = Bake(32, 32, 32f, Spark);
                break;
            case 12:
                _art[k] = Bake(64, 16, 64f, Comet);
                break;
            case 13:
                _art[k] = Bake(32, 32, 32f, Petal2);
                break;
            case 14:
                _art[k] = Bake(64, 64, 64f, Halo);
                break;
            case 15:
                _art[k] = Bake(4, 32, 32f, Flat);
                break;
            case 16:
                _art[k] = Bake(64, 64, 64f, Aurora);
                break;
            case 17:
                _art[k] = Bake(64, 64, 64f, Feather);
                break;
            case 18:
                _art[k] = Bake(64, 64, 64f, Butterfly);
                break;
            case 19:
                _art[k] = Bake(64, 128, 128f, Balloon);
                break;
            case 20:
                _art[k] = Bake(32, 32, 32f, FlashField);
                break;
            default:
                _art[k] = Bake(4, 4, 4f, Flat);
                break;
        }

        return _art[k];
    }

    private static Sprite Bake(int w, int h, float ppu, Func<float, float, float> alpha)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float sum = 0f;
                for (int j = 0; j < 3; j++)
                {
                    for (int i = 0; i < 3; i++)
                        sum += alpha((x + (i + 0.5f) / 3f) / w * 2f - 1f, (y + (j + 0.5f) / 3f) / h * 2f - 1f);
                }
                px[y * w + x] = new Color32(255, 255, 255, (byte)(sum / 9f * 255f + 0.5f));
            }
        }

        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, Ui.R(0f, 0f, w, h), Ui.V(0.5f, 0.5f), ppu);
    }

    private static float Dot(float u, float v)
    {
        float d = MathF.Sqrt(u * u + v * v);
        if (d >= 1f)
            return 0f;

        float k = 1f - d;
        return Math.Min(1f, k * k * (0.62f + 0.38f * k) + Math.Max(0f, 1f - d * 5f) * 0.45f);
    }

    private static float SnowStar(float u, float v)
    {
        float r = MathF.Sqrt(u * u + v * v);
        if (r >= 1f)
            return 0f;

        float a = MathF.Atan2(v, u);
        float arm = MathF.Pow(MathF.Abs(MathF.Cos(a * 3f)), 10f);
        float body = arm * Math.Clamp((0.9f - r) * 3.4f, 0f, 1f);
        float mid = MathF.Pow(MathF.Abs(MathF.Cos(a * 3f - 1.5708f)), 18f) * Math.Clamp((0.62f - r) * 5f, 0f, 1f) * 0.6f;
        float core = Math.Clamp((0.22f - r) * 9f, 0f, 1f);
        return Math.Clamp(body + mid + core, 0f, 1f);
    }

    private static float Mist(float u, float v)
    {
        float d = MathF.Sqrt(u * u + v * v);
        if (d >= 1f)
            return 0f;

        float k = 1f - d;
        return k * k * (3f - 2f * k);
    }

    private static float Bat(float u, float v)
    {
        float x = MathF.Abs(u);
        float y = v * 0.5f;

        float bx = x / 0.085f;
        float by = (y + 0.02f) / 0.21f;
        if (bx * bx + by * by < 1f)
            return 1f;

        float hy = y - 0.2f;
        if (x * x + hy * hy < 0.0064f)
            return 1f;
        if (y > 0.24f && y < 0.4f && x > 0.03f && x < 0.12f)
            return 1f;

        if (x < 0.07f || x > 0.97f)
            return 0f;

        float s = (x - 0.07f) / 0.9f;
        float up = 0.15f + 0.07f * s;
        float low = -0.2f + 0.38f * s + 0.05f * MathF.Abs(MathF.Sin(3f * MathF.PI * s));
        return y < up && y > low ? 1f : 0f;
    }

    private static float Petal(float u, float v)
    {
        float e = (v + 0.05f) / 0.95f;
        float half = 0.62f * MathF.Sqrt(Math.Max(0f, 1f - e * e)) * (1f - 0.2f * v);
        if (MathF.Abs(u) > half)
            return 0f;
        if (v > 0.74f && MathF.Abs(u) < (v - 0.74f) * 0.9f)
            return 0f;
        return 1f;
    }

    private static float Glow(float u, float v)
    {
        float d = MathF.Sqrt(u * u + v * v);
        if (d >= 1f)
            return 0f;

        float k = 1f - d;
        return k * k * k;
    }

    private static float Leaf(float u, float v)
    {
        float t = (v + 1f) * 0.5f;
        if (t <= 0.04f || t >= 0.98f)
            return 0f;

        float spine = -0.12f * (1f - t) * (1f - t);
        float w = MathF.Pow(MathF.Sin(t * MathF.PI), 1.05f) * (0.62f - 0.06f * t);
        float d = MathF.Abs(u - spine);

        if (t < 0.15f && d < 0.035f)
            return Math.Clamp((0.15f - t) * 34f, 0f, 1f) * Math.Clamp((t - 0.035f) * 45f, 0f, 1f);

        return Math.Clamp((w - d) * 32f, 0f, 1f);
    }

    private static float Leaf2(float u, float v)
    {
        float t = (v + 1f) * 0.5f;
        if (t <= 0.04f || t >= 0.98f)
            return 0f;

        float spine = 0.08f * MathF.Sin(t * 2.4f) - 0.04f;
        float w = MathF.Pow(MathF.Sin(t * MathF.PI), 0.8f) * 0.62f;
        float d = MathF.Abs(u - spine);
        return Math.Clamp((w - d) * 30f, 0f, 1f);
    }

    private static float Confetti(float u, float v)
    {
        float x = MathF.Abs(u);
        float y = MathF.Abs(v);
        if (x > 0.55f || y > 0.18f)
            return 0f;
        float edge = Math.Clamp((0.55f - x) * 18f, 0f, 1f) * Math.Clamp((0.18f - y) * 30f, 0f, 1f);
        return edge;
    }

    private static float Bubble(float u, float v)
    {
        float r = MathF.Sqrt(u * u + v * v);
        if (r >= 0.98f)
            return 0f;

        float rim = Math.Clamp((0.98f - r) * 9f, 0f, 1f) * Math.Clamp((r - 0.66f) * 9f, 0f, 1f);
        float hx = u + 0.3f;
        float hy = v - 0.32f;
        float hl = Math.Clamp(1f - MathF.Sqrt(hx * hx + hy * hy) * 6.5f, 0f, 1f);
        return Math.Clamp(rim * 0.85f + hl * 0.7f, 0f, 1f);
    }

    private static float Spark(float u, float v)
    {
        float r = MathF.Sqrt(u * u + v * v);
        if (r >= 1f)
            return 0f;

        float a = MathF.Atan2(v, u);
        float arm = MathF.Pow(MathF.Abs(MathF.Cos(a * 2f)), 14f);
        float body = arm * Math.Clamp(1f - r, 0f, 1f) * 1.7f;
        float glow = (1f - r) * (1f - r) * 0.32f;
        float core = Math.Clamp((0.22f - r) * 5.5f, 0f, 1f);
        return Math.Clamp(body + glow + core, 0f, 1f);
    }

    private static float Comet(float u, float v)
    {
        float head = 0.62f;
        float dx = u - head;
        float d = MathF.Sqrt(dx * dx * 0.55f + v * v * 7f);
        float glow = Math.Clamp(1f - d * 3.1f, 0f, 1f);
        glow *= glow;

        float tail = 0f;
        if (u < head)
        {
            float k = (head - u) / (head + 1f);
            float half = (1f - k) * 0.7f + 0.02f;
            float dd = MathF.Abs(v) / half;
            if (dd < 1f)
                tail = (1f - k) * (1f - dd) * 0.9f;
        }

        return Math.Clamp(glow + tail, 0f, 1f);
    }

    private static float Petal2(float u, float v)
    {
        float x = u / 0.55f;
        float y = (v - 0.02f) / 0.88f;
        float d = x * x + y * y;
        if (d >= 1f)
            return 0f;

        if (v > 0.6f && MathF.Abs(u) < (v - 0.6f) * 1.5f)
            return 0f;

        return Math.Clamp((1f - d) * 9f, 0f, 1f);
    }

    private static float Halo(float u, float v)
    {
        float d = MathF.Sqrt(u * u + v * v);
        if (d >= 1f)
            return 0f;

        float k = 1f - d;
        float soft = k * k * k * 0.6f;
        float core = Math.Clamp(1f - d * 5f, 0f, 1f);
        return Math.Clamp(soft + core, 0f, 1f);
    }

    private static float Aurora(float u, float v)
    {
        float edge = Math.Clamp(1f - MathF.Abs(u) * 1.15f, 0f, 1f);
        float vert = Math.Clamp((1f - MathF.Abs(v)) * 1.6f, 0f, 1f);
        float wave = 0.45f + 0.55f * MathF.Sin(u * 4.7f + v * 2.3f);
        float streak = 0.5f + 0.5f * MathF.Sin(u * 21f + v * 6f);
        return edge * edge * vert * wave * (0.55f + 0.45f * streak);
    }

    private static float Feather(float u, float v)
    {
        float t = (v + 1f) * 0.5f;
        float spine = 0.16f * MathF.Sin(t * 2.2f);
        float w = MathF.Pow(MathF.Sin(MathF.Pow(t, 0.7f) * MathF.PI), 0.8f) * 0.5f;
        float d = MathF.Abs(u - spine);
        float body = Math.Clamp((w - d) * 9f, 0f, 1f);
        float barb = 0.72f + 0.28f * MathF.Sin(u * 30f + v * 22f);
        return Math.Clamp(body * barb, 0f, 1f);
    }

    private static float Butterfly(float u, float v)
    {
        float x = MathF.Abs(u);
        float body = Math.Clamp((0.05f - x) * 30f, 0f, 1f) * Math.Clamp((0.95f - MathF.Abs(v)) * 6f, 0f, 1f);
        float upper = Math.Clamp((1f - (x - 0.44f) * (x - 0.44f) / 0.17f - (v - 0.3f) * (v - 0.3f) / 0.14f) * 5f, 0f, 1f);
        float lower = Math.Clamp((1f - (x - 0.3f) * (x - 0.3f) / 0.08f - (v + 0.36f) * (v + 0.36f) / 0.07f) * 5f, 0f, 1f);
        return Math.Clamp(body + upper + lower, 0f, 1f);
    }

    private static float Balloon(float u, float v)
    {
        float bx = u / 0.4f;
        float by = (v - 0.26f) / 0.42f;
        float body = Math.Clamp((1f - (bx * bx + by * by)) * 8f, 0f, 1f);
        float neck = MathF.Abs(u) < 0.05f && v < -0.16f && v > -0.3f ? 1f : 0f;
        float stringX = 0.02f * MathF.Sin((v + 0.5f) * 9f);
        float line = MathF.Abs(u - stringX) < 0.022f && v < -0.28f && v > -0.96f ? 0.8f : 0f;
        return Math.Clamp(body + neck + line, 0f, 1f);
    }

    private static float Hash01(int n)
    {
        float v = MathF.Sin(n * 12.9898f) * 43758.5453f;
        return v - MathF.Floor(v);
    }

    private static float FlashField(float u, float v)
    {
        float m = MathF.Max(MathF.Abs(u), MathF.Abs(v));
        return Math.Clamp((1f - m) / 0.2f, 0f, 1f);
    }

    private static float Flat(float u, float v) => 1f;
}
