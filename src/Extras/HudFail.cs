using UnityEngine;

namespace Nocturne;

internal static class HudFail
{
    private static float _next;
    private static bool _seen;

    internal static bool Quiet(HudManager hud, System.Exception error)
    {
        if (error == null)
            return false;

        bool idle = hud == null || hud.TaskPanel == null || (ShipStatus.Instance == null && LobbyBehaviour.Instance == null);
        if (!idle)
            return false;

        Note(hud, error);
        return true;
    }

    private static void Note(HudManager hud, System.Exception error)
    {
        if (ShipStatus.Instance == null && LobbyBehaviour.Instance == null)
            return;

        if (_seen && Time.unscaledTime < _next)
            return;

        _seen = true;
        _next = Time.unscaledTime + 30f;
        NocturnePlugin.Logger?.LogWarning("[Hud] update aborted: " + error.Message
            + " panel=" + (hud != null && hud.TaskPanel != null)
            + " stuff=" + (hud != null && hud.TaskStuff != null)
            + " ship=" + (ShipStatus.Instance != null)
            + " lobby=" + (LobbyBehaviour.Instance != null)
            + " local=" + (PlayerControl.LocalPlayer != null)
            + " data=" + (GameData.Instance != null));
    }
}
