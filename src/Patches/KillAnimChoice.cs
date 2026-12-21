namespace Nocturne.Patches;

internal static class KillAnimChoice
{
    internal static bool Show(KillOverlay overlay, NetworkedPlayerInfo killer, NetworkedPlayerInfo victim)
    {
        int style = NocturneConfig.KillAnimStyle.Value;
        if (style <= 0)
            return false;

        OverlayKillAnimation anim = Pick(overlay, killer, (KillAnimType)(style - 1));
        if (anim == null)
            return false;

        overlay.ShowKillAnimation(anim, killer, victim);
        return true;
    }

    private static OverlayKillAnimation Pick(KillOverlay overlay, NetworkedPlayerInfo killer, KillAnimType type)
    {
        OverlayKillAnimation anim = Find(overlay.KillAnims, type);
        if (anim == null)
            anim = Find(overlay.ClassicKillAnims, type);
        if (anim == null)
            anim = Find(overlay.CustomKillAnimations, type);
        if (anim == null)
            anim = Find(overlay.HorseWrangleAnims, type);
        if (anim == null && killer.Role != null)
            anim = Find(killer.Role.CustomKillAnimations, type);

        return anim;
    }

    private static OverlayKillAnimation Find(OverlayKillAnimation[] pool, KillAnimType type)
    {
        if (pool == null)
            return null;

        for (int i = 0; i < pool.Length; i++)
        {
            OverlayKillAnimation anim = pool[i];
            if (anim != null && anim.KillType == type)
                return anim;
        }

        return null;
    }
}