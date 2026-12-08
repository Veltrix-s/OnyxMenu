using HarmonyLib;
using UnityEngine;

namespace Nocturne.Patches;

[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.HandleAnimation))]
internal static class NocturneNoAnimLocalPatch
{
    public static bool Prefix(PlayerPhysics __instance, bool amDead)
    {
        if (!amDead && RunInPlaceVelocityPatch.ActiveFor(__instance))
        {
            var anim = __instance.Animations;
            var cosmetics = __instance.myPlayer.cosmetics;
            if (anim != null && cosmetics != null && __instance.body != null
                && !anim.IsPlayingSpawnAnimation() && !anim.IsPlayingClimbAnimation())
            {
                __instance.body.velocity = Ui.Zero2;
                if (!anim.IsPlayingRunAnimation() || !cosmetics.IsSkinPlayingRunAnim())
                {
                    anim.PlayRunAnimation();
                    cosmetics.AnimateSkinRun();
                }
                return HarmonyControl.SkipOriginal;
            }
        }

        if (!NocturneConfig.WalkNoAnim.Value || __instance == null || !__instance.AmOwner)
            return HarmonyControl.Continue;
        __instance.ResetAnimState();
        return HarmonyControl.SkipOriginal;
    }
}

internal static class RunInPlaceVelocityPatch
{
    internal static bool ActiveFor(PlayerPhysics phys)
    {
        if (!NocturneAnimations.RunInPlace || LobbyBehaviour.Instance == null || phys == null)
            return false;

        PlayerControl me = phys.myPlayer;
        return me != null && me == PlayerControl.LocalPlayer && me.Data != null && !me.Data.IsDead
            && !me.petting;
    }


}

[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.HandleAnimation))]
internal static class NocturneAnimForcePatch
{
    public static void Postfix(PlayerPhysics __instance)
    {
        if (!NocturneAnimations.ClimbHeld) return;
        if (__instance == null || __instance.myPlayer == null || __instance.myPlayer != PlayerControl.LocalPlayer)
            return;
        NocturneAnimations.ForceClimb(__instance.Animations);
    }
}
