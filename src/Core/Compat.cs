using System;
using System.IO;
using UnityEngine;

namespace Nocturne;

internal static class Compat
{
    private const string Needle = "aunlocker";
    private static bool _checked;
    private static bool _found;

    internal static bool AUnlocker
    {
        get
        {
            if (!_checked)
            {
                _checked = true;
                _found = Detect();
            }
            return _found;
        }
    }

    private static bool Detect()
    {
        string dir = BepInEx.Paths.PluginPath;
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir) && Scan(dir, true))
            return true;

        string own = typeof(Compat).Assembly.Location;
        if (string.IsNullOrEmpty(own))
            return false;

        string home = Path.GetDirectoryName(own);
        return !string.IsNullOrEmpty(home) && Directory.Exists(home) && Scan(home, false);
    }

    private static bool Scan(string dir, bool deep)
    {
        EnumerationOptions opt = new EnumerationOptions
        {
            RecurseSubdirectories = deep,
            IgnoreInaccessible = true,
            AttributesToSkip = (FileAttributes)0
        };

        foreach (string file in Directory.EnumerateFiles(dir, "*.dll", opt))
        {
            if (Path.GetFileNameWithoutExtension(file).IndexOf(Needle, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }
}

public sealed class CompatAlert : MonoBehaviour
{
    private const float BoxW = 560f;
    private const float BoxH = 330f;
    private const float Pad = 32f;
    private const float TitleH = 32f;
    private const float RuleGap = 16f;
    private const float BodyGap = 18f;
    private const float Fade = 0.18f;
    private const float BtnW = 168f;
    private const float BtnH = 44f;

    private static GUIStyle _title, _body, _btn;
    private static bool _visible;
    private static float _openedAt;

    private float _next;
    private bool _done;

    private void Update()
    {
        if (_done)
            return;

        float now = Time.unscaledTime;
        if (now < _next)
            return;
        _next = now + 0.5f;

        if (UnityEngine.Object.FindObjectOfType<MainMenuManager>() == null)
            return;

        _done = true;
        if (!Compat.AUnlocker)
            return;

        NocturnePlugin.Logger?.LogWarning("AUnlocker detected in the plugins folder.");
        _visible = true;
        _openedAt = now;
    }

    internal static void Draw()
    {
        if (!_visible)
            return;

        Styles();

        Event e = Event.current;
        float sc = Scale();
        float sw = Screen.width / sc;
        float sh = Screen.height / sc;
        float w = Ui.Min(BoxW, sw - 40f);
        float x = (sw - w) * 0.5f;
        float y = (sh - BoxH) * 0.5f;
        Rect box = Ui.R(x, y, w, BoxH);
        Rect btn = Ui.R(x + (w - BtnW) * 0.5f, y + BoxH - Pad - BtnH, BtnW, BtnH);
        Vector2 mouse = e != null ? e.mousePosition / sc : Ui.Zero2;

        if (e != null && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
        {
            _visible = false;
            e.Use();
            return;
        }

        if (e != null && e.type == EventType.MouseDown && e.button == 0 && Ui.In(btn, mouse))
        {
            _visible = false;
            e.Use();
            return;
        }

        if (!NocturneStyle.Painting)
            return;

        float t = Ui.Clamp01((NocturneStyle.Now - _openedAt) / Fade);
        if (t <= 0f)
            return;

        NocturnePalette p = NocturneStyle.Current;
        bool hot = e != null && Ui.In(btn, mouse);
        Color prev = NocturneStyle.Tint;
        Matrix4x4 keep = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(Ui.V3(sc, sc, 1f));

        NocturneStyle.Fill(Ui.R(0f, 0f, sw, sh), Ui.C(0f, 0f, 0f, 0.62f * t));
        NocturneStyle.Use(Ui.C(1f, 1f, 1f, t));
        Skin.Drop(box, 1f);
        Skin.Glass(box, 16);
        NocturneStyle.Done(prev);

        NocturneStyle.StrokeRounded(box, Ui.C(p.Accent.r, p.Accent.g, p.Accent.b, 0.75f * t), 16, 1);

        string body = NocturneText.T(
            "Обнаружен AUnlocker. Мод с ним работает некорректно.\n\nУдалите его из папки BepInEx/plugins и перезапустите игру.",
            "AUnlocker was detected. It breaks this mod.\n\nRemove it from BepInEx/plugins and restart the game.");
        float inner = w - Pad * 2f;
        float ruleY = y + Pad + TitleH + RuleGap;
        float bodyY = ruleY + BodyGap;
        float bodyH = (y + BoxH - Pad - BtnH - 24f) - bodyY;

        Ink(Ui.R(x + Pad, y + Pad, inner, TitleH), NocturneText.T("Несовместимый мод", "Incompatible mod"), _title, p.Accent, t);
        NocturneStyle.Fill(Ui.R(x + Pad, ruleY, inner, 1f), Ui.C(p.Accent.r, p.Accent.g, p.Accent.b, 0.3f * t));
        Ink(Ui.R(x + Pad, bodyY, inner, bodyH), body, _body, p.Muted, t);

        NocturneStyle.Use(Ui.C(1f, 1f, 1f, t));
        Skin.Plate(btn, 12, hot ? p.ButtonHover : p.Button, hot);
        NocturneStyle.Done(prev);

        Ink(btn, NocturneText.T("Закрыть", "Close"), _btn, p.Text, t);

        GUI.matrix = keep;
    }

    private static float Scale()
    {
        float fit = Ui.Clamp(Screen.height / 1080f, 1f, 2.4f) * Ui.Clamp(NocturneConfig.MenuScale.Value, 0.7f, 1.8f);
        float wide = Screen.width / (BoxW + 80f);
        return Ui.Max(0.6f, Ui.Min(fit, wide));
    }

    private static void Ink(Rect r, string text, GUIStyle st, Color c, float a)
    {
        Color prev = NocturneStyle.Tint;
        NocturneStyle.Use(Ui.C(c.r, c.g, c.b, a));
        GUI.Label(r, text, st);
        NocturneStyle.Done(prev);
    }

    private static void Styles()
    {
        if (_title != null)
            return;

        _title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Clip
        };

        _title.padding = new RectOffset();

        _body = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            alignment = TextAnchor.UpperCenter,
            wordWrap = true,
            clipping = TextClipping.Clip
        };

        _body.padding = new RectOffset();

        _btn = new GUIStyle(_title)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter
        };
    }
}



