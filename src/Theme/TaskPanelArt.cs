using HarmonyLib;
using UnityEngine;

namespace Nocturne.Patches;

[HarmonyPatch(typeof(TaskPanelBehaviour), nameof(TaskPanelBehaviour.Update))]
internal static class TaskPanelArt
{
    private static TaskPanelBehaviour _panel;
    private static Color _background;
    private static Color _tab;

    private static void Postfix(TaskPanelBehaviour __instance)
    {
        if (NocturneConfig.Vanilla || !ChatArt.Enabled)
        {
            Restore();
            return;
        }

        var background = __instance.background;
        var tab = __instance.tab;
        if (background == null || tab == null) return;

        if (_panel != __instance)
        {
            Restore();
            _panel = __instance;
            _background = background.color;
            _tab = tab.color;
        }

        var palette = NocturneStyle.Current;
        Tint(background, palette.Panel);
        Tint(tab, palette.Button);
    }

    private static void Restore()
    {
        if (_panel != null)
        {
            Tint(_panel.background, _background);
            Tint(_panel.tab, _tab);
        }

        _panel = null;
    }

    private static void Tint(SpriteRenderer sprite, Color tint)
    {
        if (sprite == null) return;

        var current = sprite.color;
        tint.a = current.a;
        if (!tint.Equals(current))
            sprite.color = tint;
    }
}
