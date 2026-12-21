using HarmonyLib;
using UnityEngine;

namespace Nocturne.Patches;

[HarmonyPatch(typeof(Vent), nameof(Vent.SetOutline))]
internal static class VentOutlineGuard
{
    private static bool Prefix(Vent __instance)
    {
        if (__instance == null) return false;

        if (__instance.myRend == null)
        {
            SpriteRenderer renderer = __instance.GetComponent<SpriteRenderer>();
            if (renderer == null) return false;
            __instance.myRend = renderer;
        }

        return true;
    }
}
