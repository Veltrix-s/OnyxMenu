using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Nocturne;

[HarmonyPatch(typeof(SpiritGuideRole), nameof(SpiritGuideRole.GenerateRandomImages))]
internal static class SpiritPhotos
{
    internal const int MaxPicks = 3;
    private const int ThumbSize = 48;

    private static readonly List<Sprite> _pool = new();
    private static readonly List<string> _labels = new();
    private static readonly List<Sprite> _picks = new(MaxPicks);
    private static readonly Dictionary<int, Texture2D> _thumbs = new();
    private static ShipStatus _ship;
    private static SpiritGuideRole _role;
    private static int _frame = -1;
    private static int _budget;
    private static float _nextScan;

    internal static int Count => _pool.Count;
    internal static int PickCount => _picks.Count;
    internal static string Label(int i) => _labels[i];
    internal static int PickOrder(int i) => _picks.IndexOf(_pool[i]);

    internal static void Scan()
    {
        int frame = Time.frameCount;
        if (_frame == frame) return;
        _frame = frame;
        _budget = 2;

        ShipStatus ship = ShipStatus.Instance;
        PlayerControl pc = PlayerControl.LocalPlayer;
        var data = pc == null ? null : pc.Data;
        RoleBehaviour current = data == null ? null : data.Role;
        if (ship == null || current == null || current.Role != RoleTypes.SpiritGuide)
        {
            if (_pool.Count != 0 || _picks.Count != 0)
                Reset();
            return;
        }

        if (_ship != ship || _role != current)
        {
            Reset();
            _ship = ship;
            _role = current.TryCast<SpiritGuideRole>();
        }
        if (_role == null || Time.unscaledTime < _nextScan) return;
        _nextScan = Time.unscaledTime + 0.3f;

        var sprites = _role.possibleSprites;
        if (sprites == null || sprites.Count == 0)
        {
            var feed = ship.socialMediumFeedSystem;
            if (feed != null)
            {
                sprites = feed.PossibleSpriteList;
                if (sprites == null || sprites.Count == 0)
                    sprites = feed.possibleSprites;
            }
        }
        int count = sprites == null ? 0 : sprites.Count;
        _pool.Clear();
        for (int i = 0; i < count; i++)
        {
            _pool.Add(sprites[i]);
            if (_labels.Count <= i)
                _labels.Add("#" + (i + 1));
        }
    }

    internal static void Toggle(int i)
    {
        Sprite sprite = _pool[i];
        if (sprite == null) return;
        if (_picks.Remove(sprite)) return;
        if (_picks.Count == MaxPicks)
            _picks.RemoveAt(0);
        _picks.Add(sprite);
    }

    internal static void Clear() => _picks.Clear();

    internal static Texture2D Thumb(int i)
    {
        Sprite sprite = _pool[i];
        if (sprite == null) return null;
        int id = sprite.GetInstanceID();
        if (_thumbs.TryGetValue(id, out Texture2D tex)) return tex;
        if (_budget <= 0) return null;
        _budget--;

        tex = Bake(sprite);
        _thumbs.Add(id, tex);
        return tex;
    }

    private static Texture2D Bake(Sprite sprite)
    {
        RenderTexture prev = RenderTexture.active;
        RenderTexture rt = null;
        Texture2D tex = null;
        bool ready = false;
        try
        {
            Texture2D src = sprite.texture;
            if (src == null || (sprite.packed && sprite.packingRotation != SpritePackingRotation.None))
                return null;
            Rect r = sprite.textureRect;
            if (r.m_Width <= 0f || r.m_Height <= 0f)
                return null;

            float scale = Ui.Min(1f, ThumbSize / Ui.Max(r.m_Width, r.m_Height));
            int w = Ui.Max(1, Ui.RoundToInt(r.m_Width * scale));
            int h = Ui.Max(1, Ui.RoundToInt(r.m_Height * scale));
            rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt, Ui.V(r.m_Width / src.width, r.m_Height / src.height), Ui.V(r.m_XMin / src.width, r.m_YMin / src.height));
            RenderTexture.active = rt;
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.ReadPixels(Ui.R(0f, 0f, w, h), 0, 0, false);
            tex.Apply(false, true);
            ready = true;
            return tex;
        }
        finally
        {
            RenderTexture.active = prev;
            if (rt != null)
                RenderTexture.ReleaseTemporary(rt);
            if (!ready && tex != null)
                Object.Destroy(tex);
        }
    }

    private static void Reset()
    {
        _ship = null;
        _role = null;
        _nextScan = 0f;
        _picks.Clear();
        _pool.Clear();
        foreach (Texture2D tex in _thumbs.Values)
            if (tex != null)
                Object.Destroy(tex);
        _thumbs.Clear();
    }

    public static void Postfix(SpiritGuideRole __instance)
    {
        if (_picks.Count == 0 || __instance == null || _ship != ShipStatus.Instance || _role != __instance || __instance.Player != PlayerControl.LocalPlayer)
            return;

        var sprites = __instance.possibleSprites;
        var buttons = __instance.imageButtons;
        if (sprites == null || buttons == null)
            return;

        int n = sprites.Count;
        Span<int> slots = stackalloc int[MaxPicks];
        Span<int> ordered = stackalloc int[MaxPicks];
        int count = 0;
        for (int i = 0; i < buttons.Count && count < MaxPicks; i++)
            if (buttons[i] != null)
                slots[count++] = i;

        int used = 0;
        for (int p = 0; p < _picks.Count && used < count; p++)
        {
            Sprite pick = _picks[p];
            if (pick == null) continue;
            for (int i = 0; i < n; i++)
            {
                if (sprites[i] != pick) continue;
                if (!ordered[..used].Contains(i))
                    ordered[used++] = i;
                break;
            }
        }
        if (used == 0) return;

        for (int i = 0; i < count && used < count; i++)
        {
            int idx = buttons[slots[i]].myIndex;
            if ((uint)idx < (uint)n && sprites[idx] != null && !ordered[..used].Contains(idx))
                ordered[used++] = idx;
        }

        for (int i = 0; i < n && used < count; i++)
            if (sprites[i] != null && !ordered[..used].Contains(i))
                ordered[used++] = i;

        for (int i = 0; i < used; i++)
        {
            int idx = ordered[i];
            SpiritGuideImageButton btn = buttons[slots[i]];
            if (btn.myIndex == idx) continue;
            btn.SetSprite(sprites[idx]);
            btn.myIndex = idx;
        }
    }

    [HarmonyPatch(typeof(SpiritGuideRole), nameof(SpiritGuideRole.OpenSpiritGuidePanel))]
    private static class PanelOpened
    {
        public static void Postfix(SpiritGuideRole __instance) => SpiritPhotos.Postfix(__instance);
    }

    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.OnDestroy))]
    private static class ShipGone
    {
        public static void Prefix(ShipStatus __instance)
        {
            if (_ship == __instance)
                Reset();
        }
    }
}
