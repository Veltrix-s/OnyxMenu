using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nocturne;

internal sealed class RolePainter
{
    private static readonly Regex ColorTag = new Regex("</?color[^>]*>", RegexOptions.Compiled);

    private sealed class Slot
    {
        internal TextMeshPro Text;
        internal string WasText;
        internal bool Stripped;
        internal Color WasColor;
        internal bool WasGradient;
        internal VertexGradient WasGrad;
        internal bool WasOverride;
    }

    private readonly List<Slot> _slots = new List<Slot>();
    private readonly List<string> _barProps = new List<string>();
    private readonly List<Color> _barWas = new List<Color>();
    private bool _barApplied;
    private MeshRenderer _bar;
    private Material _barMat;

    internal void Text(TextMeshPro text, IntroStyle.Skin skin, bool flow, bool always)
    {
        if (text == null || !text.gameObject.activeInHierarchy)
            return;

        if (!always && string.IsNullOrEmpty(text.text))
            return;

        Slot slot = SlotOf(text);

        if (text.text.IndexOf("<color", StringComparison.Ordinal) >= 0)
        {
            string clean = ColorTag.Replace(text.text, "");
            if (clean != text.text)
            {
                if (!slot.Stripped)
                    slot.WasText = text.text;

                slot.Stripped = true;
                text.text = clean;
            }
        }

        float alpha = text.color.a;
        float hueA = skin == null ? NocturneConfig.IntroRoleAH.Value : skin.TextH.Value;
        float satA = skin == null ? NocturneConfig.IntroRoleAS.Value : skin.TextS.Value;
        float valA = skin == null ? NocturneConfig.IntroRoleAV.Value : skin.TextV.Value;
        float hueB = skin == null ? NocturneConfig.IntroRoleBH.Value : hueA;
        float satB = skin == null ? NocturneConfig.IntroRoleBS.Value : satA;
        float valB = skin == null ? NocturneConfig.IntroRoleBV.Value : valA;

        text.overrideColorTags = true;

        if (!flow || !NocturneConfig.IntroRoleAnim.Value)
        {
            text.enableVertexGradient = false;
            Color solid = Color.HSVToRGB(Ui.Repeat(hueA, 1f), satA, valA);
            solid.a = alpha;
            text.color = solid;
            return;
        }

        float wob = MathF.Sin(Time.time * Rate() * 9f);
        float h1 = Ui.Repeat(hueA - 0.12f * wob, 1f);
        float h2 = Ui.Repeat(hueA + 0.12f * wob, 1f);
        float dark = 0.70f + 0.15f * wob;
        if (skin == null)
        {
            h1 = Ui.Repeat(Ui.Lerp(hueA, hueB, 0.5f + 0.5f * wob), 1f);
            h2 = Ui.Repeat(h1 + 0.08f, 1f);
            dark = 0.7f;
        }

        Color top1 = Color.HSVToRGB(h1, satA, valA);
        Color top2 = Color.HSVToRGB(h2, satB, valB);
        Color bot1 = Color.HSVToRGB(h1, satA, valA * dark);
        Color bot2 = Color.HSVToRGB(h2, satB, valB * dark);
        top1.a = alpha;
        top2.a = alpha;
        bot1.a = alpha;
        bot2.a = alpha;

        Color tint = Color.white;
        tint.a = alpha;
        text.color = tint;
        text.enableVertexGradient = true;
        text.colorGradient = new VertexGradient(top1, top2, bot1, bot2);
    }

    internal void Bar(MeshRenderer bar, IntroStyle.Skin skin)
    {
        if (bar == null)
            return;

        if (bar != _bar)
        {
            _bar = bar;
            _barMat = bar.material;
            _barProps.Clear();
            _barWas.Clear();
            if (_barMat != null)
                Collect(_barMat);
            _barApplied = false;
        }

        if (_barMat == null || _barProps.Count == 0)
            return;

        float hue;
        float sat;
        float val;
        if (skin == null)
        {
            hue = 0f;
            sat = (NocturneConfig.IntroRoleAS.Value + NocturneConfig.IntroRoleBS.Value) * 0.5f;
            val = (NocturneConfig.IntroRoleAV.Value + NocturneConfig.IntroRoleBV.Value) * 0.31f;
        }
        else
        {
            hue = skin.BgH.Value;
            sat = skin.BgS.Value;
            val = skin.BgV.Value;
        }

        float k = 0.5f;
        if (NocturneConfig.IntroRoleAnim.Value)
            k = 0.5f + 0.5f * MathF.Sin(Time.time * Rate() * 9f);

        if (skin == null)
            hue = Ui.Lerp(NocturneConfig.IntroRoleAH.Value, NocturneConfig.IntroRoleBH.Value, k);
        else
            hue += 0.06f * k;

        Color tint = Color.HSVToRGB(Ui.Repeat(hue, 1f), sat, val);
        for (int i = 0; i < _barProps.Count; i++)
        {
            Color c = tint;
            if (i > 0)
            {
                c.r *= 0.6f;
                c.g *= 0.6f;
                c.b *= 0.6f;
            }

            c.a = _barWas[i].a <= 0.05f ? 1f : _barWas[i].a;
            _barMat.SetColor(_barProps[i], c);
        }

        _barApplied = true;
    }

    private Slot SlotOf(TextMeshPro text)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Text == text)
                return _slots[i];
        }

        var slot = new Slot
        {
            Text = text,
            WasText = text.text,
            WasColor = text.color,
            WasGradient = text.enableVertexGradient,
            WasGrad = text.colorGradient,
            WasOverride = text.overrideColorTags
        };

        _slots.Add(slot);
        return slot;
    }

    private void Collect(Material mat)
    {
        Shader shader = mat.shader;
        if (shader != null)
        {
            int count = shader.GetPropertyCount();
            for (int i = 0; i < count; i++)
            {
                if (shader.GetPropertyType(i) != ShaderPropertyType.Color)
                    continue;

                string name = shader.GetPropertyName(i);
                if (Skip(name))
                    continue;

                if (!mat.HasProperty(name))
                    continue;

                _barProps.Add(name);
                _barWas.Add(mat.GetColor(name));
            }
        }

        if (_barProps.Count == 0 && mat.HasProperty("_TintColor"))
        {
            _barProps.Add("_TintColor");
            _barWas.Add(mat.GetColor("_TintColor"));
        }
    }

    internal void RestoreText()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            Slot slot = _slots[i];
            TextMeshPro text = slot.Text;
            if (text == null)
                continue;

            text.color = slot.WasColor;
            text.enableVertexGradient = slot.WasGradient;
            if (slot.WasGradient)
                text.colorGradient = slot.WasGrad;
            text.overrideColorTags = slot.WasOverride;
            if (slot.Stripped)
            {
                text.text = slot.WasText;
                slot.Stripped = false;
            }
        }

        _slots.Clear();
    }

    internal void RestoreBar()
    {
        if (!_barApplied || _barMat == null)
            return;

        for (int i = 0; i < _barProps.Count; i++)
            _barMat.SetColor(_barProps[i], _barWas[i]);
        _barApplied = false;
    }

    internal static float Rate()
    {
        int speed = Ui.Clamp(NocturneConfig.IntroRoleSpeed.Value, 0, 2);
        return speed == 0 ? 0.07f : (speed == 1 ? 0.16f : 0.34f);
    }

    private static bool Skip(string name)
    {
        if (string.IsNullOrEmpty(name))
            return true;

        return name.Contains("Renderer") || name.Contains("Flip") || name.Contains("Stencil");
    }
}
