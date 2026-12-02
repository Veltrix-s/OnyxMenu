using System;
using System.Globalization;
using System.Text;
using Nocturne.Patches;
using UnityEngine;

namespace Nocturne;

internal static class NocturneNameColor
{
    private enum Kind
    {
        Gradient, Rgb, Pulse, Wave, Sweep, Alt, Fade, Glitch, Typing, Flame, Hue, Blink
    }

    private struct Preset
    {
        internal readonly string Ru;
        internal readonly string En;
        internal readonly Kind Anim;
        internal readonly Color A;
        internal readonly Color B;
        internal Preset(string ru, string en, Kind anim, Color a, Color b)
        {
            Ru = ru;
            En = en;
            Anim = anim;
            A = a;
            B = b;
        }
    }

    private static readonly Preset[] Presets =
    {
        new Preset("Aqua → Violet", "Aqua → Violet", Kind.Gradient, Hex("#45FFD9"), Hex("#9B5CFF")),
        new Preset("Закат",         "Sunset",        Kind.Gradient, Hex("#FF9A3D"), Hex("#FF3D77")),
        new Preset("Огонь",         "Fire",          Kind.Gradient, Hex("#FFE259"), Hex("#FF512F")),
        new Preset("Лёд",           "Ice",           Kind.Gradient, Hex("#A8EDFF"), Hex("#2A6CFF")),
        new Preset("Токсик",        "Toxic",         Kind.Gradient, Hex("#C6FF4D"), Hex("#1FA34A")),
        new Preset("Золото",        "Gold",          Kind.Gradient, Hex("#FFE9A8"), Hex("#C9971B")),
        new Preset("Океан",         "Ocean",         Kind.Gradient, Hex("#00C6FF"), Hex("#0072FF")),
        new Preset("Галактика",     "Galaxy",        Kind.Gradient, Hex("#7F00FF"), Hex("#E100FF")),
        new Preset("Неон",          "Neon",          Kind.Gradient, Hex("#39FF14"), Hex("#00E5FF")),
        new Preset("Изумруд",       "Emerald",       Kind.Gradient, Hex("#43E97B"), Hex("#38F9D7")),
        new Preset("Радуга",        "Rainbow",       Kind.Rgb,      Ui.White,    Ui.White),
        new Preset("Пульс огня",    "Fire pulse",    Kind.Pulse,    Hex("#FFB347"), Hex("#FF2222")),
        new Preset("Пульс аква",    "Aqua pulse",    Kind.Pulse,    Hex("#45FFD9"), Hex("#1170FF")),
        new Preset("Мерцание",      "Shimmer",       Kind.Wave,     Hex("#45FFD9"), Hex("#9B5CFF")),
        new Preset("Комета",        "Comet",         Kind.Sweep,    Hex("#6A82FB"), Hex("#FC5C7D")),
        new Preset("Белый",         "White",         Kind.Gradient, Ui.White,    Ui.White),
        new Preset("Киберпанк",     "Cyberpunk",     Kind.Gradient, Hex("#00F0FF"), Hex("#FF2FB9")),
        new Preset("Кровь",         "Blood",         Kind.Gradient, Hex("#FF2D2D"), Hex("#6B0000")),
        new Preset("Сумерки",       "Dusk",          Kind.Gradient, Hex("#6A7BFF"), Hex("#2B1B4D")),
        new Preset("Сакура",        "Sakura",        Kind.Gradient, Hex("#FFD6E7"), Hex("#FF5FA2")),
        new Preset("Хром",          "Chrome",        Kind.Gradient, Hex("#F2F7FF"), Hex("#6E7C91")),
        new Preset("Сияние",        "Aurora",        Kind.Wave,     Hex("#7CFFB2"), Hex("#6A5CFF")),
        new Preset("Пульс яда",     "Venom pulse",   Kind.Pulse,    Hex("#B6FF3D"), Hex("#1B7A2E")),
        new Preset("Молния",        "Lightning",     Kind.Sweep,    Ui.White,    Hex("#4FC3FF")),
        new Preset("Шахматка",      "Zebra",         Kind.Alt,      Hex("#FF3B3B"), Ui.White),
        new Preset("Призрак",       "Ghost",         Kind.Fade,     Hex("#DCE6FF"), Hex("#7A8BB5")),
        new Preset("Ржавчина",      "Rust",          Kind.Gradient, Hex("#FFA24C"), Hex("#7A2E12")),
        new Preset("Ультрафиолет",  "Ultraviolet",   Kind.Gradient, Hex("#B14BFF"), Hex("#2A0A5E")),
        new Preset("Гроза",         "Storm",         Kind.Gradient, Hex("#C7D2FF"), Hex("#2B3350")),
        new Preset("Волна жары",    "Heat wave",     Kind.Wave,     Hex("#FFD166"), Hex("#FF4D4D")),
        new Preset("Метеор",        "Meteor",        Kind.Sweep,    Hex("#FFE9A8"), Hex("#FF6A00")),
        new Preset("Пульс льда",    "Ice pulse",     Kind.Pulse,    Hex("#DFF6FF"), Hex("#4FA8FF")),
        new Preset("Полоски",       "Stripes",       Kind.Alt,      Hex("#FFD166"), Hex("#7A4BFF")),
        new Preset("Глитч",         "Glitch",        Kind.Glitch,   Hex("#00FFC6"), Hex("#FF0055")),
        new Preset("Матрица",       "Matrix",        Kind.Typing,   Hex("#35FF6B"), Hex("#0B4D1E")),
        new Preset("Пламя",         "Flame",         Kind.Flame,    Hex("#FFE066"), Hex("#FF3D00")),
        new Preset("Хамелеон",      "Chameleon",     Kind.Hue,      Ui.White,    Ui.White),
        new Preset("Сирена",        "Siren",         Kind.Blink,    Hex("#2E7BFF"), Hex("#FF2E2E")),
        new Preset("Свой",          "Custom",        Kind.Gradient, Ui.White,    Ui.White),
    };

    private static readonly Kind[] CustomKinds =
    {
        Kind.Gradient, Kind.Pulse, Kind.Wave, Kind.Sweep, Kind.Alt, Kind.Fade, Kind.Glitch, Kind.Typing, Kind.Flame, Kind.Blink,
    };

    private static readonly string[] KindRu =
    {
        "Градиент", "Пульс", "Волна", "Комета", "Чередование", "Затухание", "Глитч", "Печать", "Пламя", "Мигание",
    };

    private static readonly string[] KindEn =
    {
        "Gradient", "Pulse", "Wave", "Comet", "Alternate", "Fade", "Glitch", "Typing", "Flame", "Blink",
    };

    internal const float AnimStep = 1f / 30f;
    internal const float RoleStep = 1f / 20f;

    private static readonly StringBuilder Builder = new StringBuilder(256);
    private static readonly StringBuilder StripBuilder = new StringBuilder(64);

    private static bool _fxReady;
    private static int _fxSig;
    private static string _fxOpen = string.Empty;
    private static string _fxClose = string.Empty;
    private static string _cyrOpen = string.Empty;
    private static string _cyrClose = string.Empty;
    private static float _opacity = 1f;
    private static float _alpha = 1f;
    private static bool _wrapCyr;

    internal static int KindCount => CustomKinds.Length;

    internal static int Clamp(int i) => i < 0 ? 0 : (i >= Presets.Length ? Presets.Length - 1 : i);
    internal static int Next(int i)
    {
        i = Clamp(i) + 1;
        return i >= Presets.Length ? 0 : i;
    }
    internal static string StyleName(int i)
    {
        Preset p = Presets[Clamp(i)];
        return NocturneText.T(p.Ru, p.En);
    }

    internal static bool IsCustom(int i) => Clamp(i) == Presets.Length - 1;

    internal static string KindName(int i)
    {
        i = Ui.Clamp(i, 0, CustomKinds.Length - 1);
        return NocturneText.T(KindRu[i], KindEn[i]);
    }

    internal static float Speed
    {
        get
        {
            int v = NocturneConfig.NameColorSpeed == null ? 1 : NocturneConfig.NameColorSpeed.Value;
            return v <= 0 ? 0.55f : v == 1 ? 1f : 2.2f;
        }
    }

    internal static string SpeedName(int i)
    {
        if (i <= 0)
            return NocturneText.T("Медленно", "Slow");

        return i == 1 ? NocturneText.T("Обычно", "Normal") : NocturneText.T("Быстро", "Fast");
    }

    internal static int NextKind(int i) => (Ui.Clamp(i, 0, CustomKinds.Length - 1) + 1) % CustomKinds.Length;

    internal static int Signature() => HashCode.Combine(
        NocturneConfig.NameColorStyle.Value,
        NocturneConfig.NameColorKind.Value,
        NocturneConfig.NameColorSpeed.Value,
        HashCode.Combine(NocturneConfig.NameColorAH.Value, NocturneConfig.NameColorAS.Value, NocturneConfig.NameColorAV.Value),
        HashCode.Combine(NocturneConfig.NameColorBH.Value, NocturneConfig.NameColorBS.Value, NocturneConfig.NameColorBV.Value),
        FxSignature());

    private static Preset Pick(int styleIndex)
    {
        int i = Clamp(styleIndex);
        if (i < Presets.Length - 1)
            return Presets[i];

        Color a = Color.HSVToRGB(NocturneConfig.NameColorAH.Value, NocturneConfig.NameColorAS.Value, NocturneConfig.NameColorAV.Value);
        Color b = Color.HSVToRGB(NocturneConfig.NameColorBH.Value, NocturneConfig.NameColorBS.Value, NocturneConfig.NameColorBV.Value);
        Preset own = Presets[i];
        return new Preset(own.Ru, own.En, CustomKinds[Ui.Clamp(NocturneConfig.NameColorKind.Value, 0, CustomKinds.Length - 1)], a, b);
    }

    private static int FxSignature()
    {
        int flags = (NocturneConfig.NameBold.Value ? 1 : 0) | (NocturneConfig.NameItalic.Value ? 2 : 0)
            | (NocturneConfig.NameUnderline.Value ? 4 : 0) | (NocturneConfig.NameStrike.Value ? 8 : 0);
        return HashCode.Combine(flags, NocturneConfig.NameFont.Value, NocturneConfig.NameSize.Value, NocturneConfig.NameOpacity.Value,
            NocturneConfig.NameSpacing.Value, NocturneConfig.NameRaise.Value, NocturneConfig.NameTilt.Value);
    }

    private static void RefreshFx()
    {
        int sig = FxSignature();
        if (_fxReady && sig == _fxSig)
            return;
        _fxReady = true;
        _fxSig = sig;

        var open = new StringBuilder(96);
        var close = new StringBuilder(64);

        void Wrap(string tagOpen, string tagClose)
        {
            open.Append(tagOpen);
            close.Insert(0, tagClose);
        }

        int fontIndex = NocturneConfig.NameFont.Value;
        string font = TextFonts.Open(fontIndex);
        if (font.Length > 0)
            Wrap(font, TextFonts.Close);
        _cyrOpen = TextFonts.CyrillicOpen(fontIndex);
        _cyrClose = TextFonts.CyrillicClose(fontIndex);
        if (NocturneConfig.NameBold.Value)
            Wrap("<b>", "</b>");
        if (NocturneConfig.NameItalic.Value)
            Wrap("<i>", "</i>");
        if (NocturneConfig.NameUnderline.Value)
            Wrap("<u>", "</u>");
        if (NocturneConfig.NameStrike.Value)
            Wrap("<s>", "</s>");

        int size = NocturneConfig.NameSize.Value;
        if (size != 100)
            Wrap("<size=" + size.ToString(CultureInfo.InvariantCulture) + "%>", "</size>");

        float spacing = NocturneConfig.NameSpacing.Value;
        if (Ui.Abs(spacing) >= 0.005f)
            Wrap("<cspace=" + spacing.ToString("0.##", CultureInfo.InvariantCulture) + "em>", "</cspace>");

        float raise = NocturneConfig.NameRaise.Value;
        if (Ui.Abs(raise) >= 0.005f)
            Wrap("<voffset=" + raise.ToString("0.##", CultureInfo.InvariantCulture) + "em>", "</voffset>");

        int tilt = NocturneConfig.NameTilt.Value;
        if (tilt != 0)
            Wrap("<rotate=" + tilt.ToString(CultureInfo.InvariantCulture) + ">", "<rotate=0>");

        _fxOpen = open.ToString();
        _fxClose = close.ToString();
        _opacity = NocturneConfig.NameOpacity.Value / 100f;
    }

    internal static string Strip(string value)
    {
        if (string.IsNullOrEmpty(value) || (value.IndexOf('<') < 0 && value.IndexOf('&') < 0))
            return value ?? string.Empty;

        StripBuilder.Length = 0;
        int i = 0;
        while (i < value.Length)
        {
            char ch = value[i];
            if (ch == '<')
            {
                int close = value.IndexOf('>', i + 1);
                if (close >= 0)
                {
                    i = close + 1;
                    continue;
                }
            }
            StripBuilder.Append(ch);
            i++;
        }
        StripBuilder.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&amp;", "&");
        return StripBuilder.ToString();
    }

    internal static string Apply(string rawName, int styleIndex, bool animated)
    {
        if (string.IsNullOrEmpty(rawName))
            return rawName ?? string.Empty;
        rawName = Strip(rawName);
        if (rawName.Length == 0)
            return string.Empty;

        Preset preset = Pick(styleIndex);
        float time = animated ? Time.unscaledTime * Speed : 0f;
        RefreshFx();
        _alpha = _opacity;
        _wrapCyr = _cyrOpen.Length > 0;
        Builder.Length = 0;
        Builder.Append(_fxOpen);
        int n = rawName.Length;

        switch (preset.Anim)
        {
            case Kind.Rgb:
                for (int i = 0; i < n; i++)
                {
                    float phase = i * 0.5f + time * 2.5f;
                    AppendChar(rawName[i], Ui.Sin(phase) * 0.5f + 0.5f, Ui.Sin(phase + 4f) * 0.5f + 0.5f, Ui.Sin(phase + 2f) * 0.5f + 0.5f);
                }
                break;

            case Kind.Pulse:
            {
                float t = animated ? Ui.Sin(time * 2.2f) * 0.5f + 0.5f : 0.5f;
                Color c = Close(preset.A, preset.B) ? preset.A : LerpOkLab(preset.A, preset.B, t);
                AppendSolid(rawName, c);
                break;
            }

            case Kind.Wave:
            {
                float hi = Ui.Repeat(time * 8f, n + 4f) - 2f;
                for (int i = 0; i < n; i++)
                {
                    float pos = n == 1 ? 0.5f : (float)i / (n - 1);
                    Color c = LerpOkLab(preset.A, preset.B, pos);
                    if (animated)
                    {
                        float glow = Ui.Clamp01(1f - Ui.Abs(i - hi) / 1.6f);
                        if (glow > 0f)
                            c = Ui.Mix(c, Ui.White, glow * 0.6f);
                    }
                    AppendChar(rawName[i], c.r, c.g, c.b);
                }
                break;
            }

            case Kind.Sweep:
            {
                float sweep = Ui.Repeat(time * 10f, n + 6f) - 3f;
                for (int i = 0; i < n; i++)
                {
                    Color c;
                    if (animated)
                    {
                        float band = Ui.Clamp01(1f - Ui.Abs(i - sweep) / 2.2f);
                        c = band > 0f ? LerpOkLab(preset.A, preset.B, band) : preset.A;
                    }
                    else
                    {
                        float pos = n == 1 ? 0.5f : (float)i / (n - 1);
                        c = LerpOkLab(preset.A, preset.B, pos);
                    }
                    AppendChar(rawName[i], c.r, c.g, c.b);
                }
                break;
            }

            case Kind.Alt:
            {
                int shift = animated ? Ui.FloorToInt(time * 4f) : 0;
                for (int i = 0; i < n; i++)
                {
                    Color c = ((i + shift) & 1) == 0 ? preset.A : preset.B;
                    AppendChar(rawName[i], c.r, c.g, c.b);
                }
                break;
            }

            case Kind.Fade:
            {
                float t = animated ? Ui.Sin(time * 2.6f) * 0.5f + 0.5f : 1f;
                Color c = LerpOkLab(preset.A, preset.B, t);
                c.a = Ui.Lerp(0.4f, 1f, t);
                AppendSolid(rawName, c);
                break;
            }

            case Kind.Glitch:
            {
                int step = animated ? Ui.FloorToInt(time * 12f) : 0;
                for (int i = 0; i < n; i++)
                {
                    int h = (i * 73856093) ^ (step * 19349663);
                    h ^= h >> 13;
                    bool hit = (h & 7) == 0;
                    Color c = hit ? (((h >> 3) & 1) == 0 ? Ui.White : preset.B) : preset.A;
                    AppendChar(rawName[i], c.r, c.g, c.b);
                }
                break;
            }

            case Kind.Typing:
            {
                float head = animated ? Ui.Repeat(time * 6f, n + 5f) : n;
                for (int i = 0; i < n; i++)
                {
                    float d = head - i;
                    Color c;
                    if (d < 0f)
                        c = preset.B;
                    else if (d < 1f)
                        c = Ui.White;
                    else
                        c = LerpOkLab(preset.A, preset.B, Ui.Clamp01((d - 1f) / 6f));
                    AppendChar(rawName[i], c.r, c.g, c.b);
                }
                break;
            }

            case Kind.Flame:
            {
                for (int i = 0; i < n; i++)
                {
                    float t = animated
                        ? (Ui.Sin(i * 1.7f + time * 5f) + Ui.Sin(i * 0.9f - time * 3.3f)) * 0.25f + 0.5f
                        : (n == 1 ? 0.5f : (float)i / (n - 1));
                    Color c = LerpOkLab(preset.A, preset.B, t);
                    AppendChar(rawName[i], c.r, c.g, c.b);
                }
                break;
            }

            case Kind.Hue:
            {
                float h = animated ? Ui.Repeat(time * 0.12f, 1f) : 0.62f;
                AppendSolid(rawName, Ui.Mix(HueRgb(h), Ui.White, 0.18f));
                break;
            }

            case Kind.Blink:
            {
                bool second = animated && Ui.Repeat(time * 3f, 2f) >= 1f;
                AppendSolid(rawName, second ? preset.B : preset.A);
                break;
            }

            default:
            {
                bool solid = Close(preset.A, preset.B);
                if (solid || n == 1)
                {
                    AppendSolid(rawName, solid ? preset.A : LerpOkLab(preset.A, preset.B, 0.5f));
                    break;
                }
                float flow = time * 5.4f;
                float span = 2f * (n - 1);
                for (int i = 0; i < n; i++)
                {
                    float cycle = Ui.Repeat(i + flow, span);
                    float t = cycle <= (n - 1) ? cycle / (n - 1) : (span - cycle) / (n - 1);
                    Color c = LerpOkLab(preset.A, preset.B, t);
                    AppendChar(rawName[i], c.r, c.g, c.b);
                }
                break;
            }
        }

        Builder.Append(_fxClose);
        return Builder.ToString();
    }

    internal static string Paint(string text, Color a, Color b) => Paint(text, a, b, false);

    internal static string Paint(string text, Color a, Color b, bool animate)
    {
        int n = text.Length;
        float flow = animate ? Time.unscaledTime * Speed * 0.45f : 0f;
        _alpha = 1f;
        _wrapCyr = false;
        Builder.Length = 0;
        for (int i = 0; i < n; i++)
        {
            char ch = text[i];
            if (ch == ' ')
            {
                Builder.Append(' ');
                continue;
            }

            float pos = n == 1 ? 0.5f : (float)i / (n - 1);
            if (animate)
            {
                float cycle = Ui.Repeat(pos + flow, 1f);
                pos = cycle <= 0.5f ? cycle * 2f : (1f - cycle) * 2f;
            }

            Color c = LerpOkLab(a, b, pos);
            AppendChar(ch, c.r, c.g, c.b);
        }
        return Builder.ToString();
    }

    private static void AppendSolid(string text, Color c)
    {
        AppendOpen(c);
        bool run = false;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            bool cyr = _wrapCyr && TextFonts.IsCyrillic(ch);
            if (cyr != run)
            {
                Builder.Append(cyr ? _cyrOpen : _cyrClose);
                run = cyr;
            }
            AppendEscaped(ch);
        }
        if (run)
            Builder.Append(_cyrClose);
        Builder.Append("</color>");
    }

    private static void AppendChar(char ch, float r, float g, float b)
    {
        AppendOpen(Ui.C(r, g, b, 1f));
        bool cyr = _wrapCyr && TextFonts.IsCyrillic(ch);
        if (cyr)
            Builder.Append(_cyrOpen);
        AppendEscaped(ch);
        if (cyr)
            Builder.Append(_cyrClose);
        Builder.Append("</color>");
    }

    private static void AppendOpen(Color c)
    {
        int r = Ui.Clamp(Ui.RoundToInt(c.r * 255f), 0, 255);
        int g = Ui.Clamp(Ui.RoundToInt(c.g * 255f), 0, 255);
        int b = Ui.Clamp(Ui.RoundToInt(c.b * 255f), 0, 255);
        const string hex = "0123456789ABCDEF";
        Builder.Append("<color=#");
        Builder.Append(hex[(r >> 4) & 0xF]).Append(hex[r & 0xF]);
        Builder.Append(hex[(g >> 4) & 0xF]).Append(hex[g & 0xF]);
        Builder.Append(hex[(b >> 4) & 0xF]).Append(hex[b & 0xF]);
        float alpha = c.a * _alpha;
        if (alpha < 0.995f)
        {
            int a = Ui.Clamp(Ui.RoundToInt(alpha * 255f), 0, 255);
            Builder.Append(hex[(a >> 4) & 0xF]).Append(hex[a & 0xF]);
        }
        Builder.Append('>');
    }

    private static void AppendEscaped(char ch)
    {
        if (ch == '<')
            Builder.Append("<noparse><</noparse>");
        else
            Builder.Append(ch);
    }

    private static Color HueRgb(float h)
    {
        float x = Ui.Repeat(h, 1f) * 6f;
        float f = x - Ui.Floor(x);
        switch ((int)x)
        {
            case 0:
                return Ui.C(1f, f, 0f, 1f);
            case 1:
                return Ui.C(1f - f, 1f, 0f, 1f);
            case 2:
                return Ui.C(0f, 1f, f, 1f);
            case 3:
                return Ui.C(0f, 1f - f, 1f, 1f);
            case 4:
                return Ui.C(f, 0f, 1f, 1f);
            default:
                return Ui.C(1f, 0f, 1f - f, 1f);
        }
    }

    private static bool Close(Color a, Color b) =>
        Ui.Abs(a.r - b.r) < 0.004f && Ui.Abs(a.g - b.g) < 0.004f && Ui.Abs(a.b - b.b) < 0.004f;

    private static Color LerpOkLab(Color a, Color b, float t)
    {
        RgbToOkLab(a, out float l1, out float a1, out float b1);
        RgbToOkLab(b, out float l2, out float a2, out float b2);
        return OkLabToRgb(Ui.Lerp(l1, l2, t), Ui.Lerp(a1, a2, t), Ui.Lerp(b1, b2, t));
    }

    private static float ToLinear(float c) => c <= 0.04045f ? c / 12.92f : Ui.Pow((c + 0.055f) / 1.055f, 2.4f);
    private static float ToSrgb(float c)
    {
        if (c < 0f)
            c = 0f;
        return c <= 0.0031308f ? 12.92f * c : 1.055f * Ui.Pow(c, 1f / 2.4f) - 0.055f;
    }
    private static float Cbrt(float x) => x <= 0f ? 0f : Ui.Pow(x, 1f / 3f);

    private static void RgbToOkLab(Color c, out float L, out float A, out float B)
    {
        float r = ToLinear(c.r), g = ToLinear(c.g), bl = ToLinear(c.b);
        float l = 0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * bl;
        float m = 0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * bl;
        float s = 0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * bl;
        float l_ = Cbrt(l), m_ = Cbrt(m), s_ = Cbrt(s);
        L = 0.2104542553f * l_ + 0.7936177850f * m_ - 0.0040720468f * s_;
        A = 1.9779984951f * l_ - 2.4285922050f * m_ + 0.4505937099f * s_;
        B = 0.0259040371f * l_ + 0.7827717662f * m_ - 0.8086757660f * s_;
    }

    private static Color OkLabToRgb(float L, float A, float B)
    {
        float l_ = L + 0.3963377774f * A + 0.2158037573f * B;
        float m_ = L - 0.1055613458f * A - 0.0638541728f * B;
        float s_ = L - 0.0894841775f * A - 1.2914855480f * B;
        float l = l_ * l_ * l_, m = m_ * m_ * m_, s = s_ * s_ * s_;
        float r = 4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s;
        float g = -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s;
        float b = -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s;
        return Ui.C(Ui.Clamp01(ToSrgb(r)), Ui.Clamp01(ToSrgb(g)), Ui.Clamp01(ToSrgb(b)), 1f);
    }

    private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Ui.White;
}

public sealed class NocturneColoredName : MonoBehaviour
{
    private const float IdleStep = 0.25f;

    private string _raw;
    private int _sig = -1;
    private bool _anim;
    private bool _polled;
    private float _next;

    public void LateUpdate()
    {
        if (!NocturneConfig.NameColor.Value)
            return;

        bool anim = NocturneConfig.NameColorAnimated.Value;
        float now = Time.unscaledTime;
        if (now < _next && anim == _polled)
            return;
        _polled = anim;
        _next = now + (anim ? NocturneNameColor.AnimStep : IdleStep);

        PlayerControl me = PlayerControl.LocalPlayer;
        if (me == null || me.cosmetics == null || me.cosmetics.nameText == null)
            return;

        if (VisualAssist.OwnsName(me, now))
        {
            _raw = null;
            return;
        }

        string raw = me.CurrentOutfit != null ? me.CurrentOutfit.PlayerName : (me.Data != null ? me.Data.PlayerName : null);
        raw = NocturneNameColor.Strip(raw);
        if (string.IsNullOrEmpty(raw))
            return;

        int sig = NocturneNameColor.Signature();
        if (!anim && raw == _raw && sig == _sig && !_anim)
            return;
        try
        {
            me.cosmetics.nameText.text = NocturneNameColor.Apply(raw, NocturneConfig.NameColorStyle.Value, anim);
            _raw = raw;
            _sig = sig;
            _anim = anim;
        }
        finally { }
    }
}
