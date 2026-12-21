using HarmonyLib;
using UnityEngine;

namespace Nocturne;

public sealed partial class NocturneMenu
{
    [HarmonyPatch(typeof(NocturneMenu), nameof(CheatsSelf))]
    private static class CameraCardPatch
    {
        private static void Postfix(NocturneMenu __instance, float x, ref float y, float w)
        {
            Rect b = __instance.Card(x, ref y, w, NocturneText.T("Камеры", "Cameras"), 56f);
            float by = b.m_YMin;
            __instance.Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f),
                NocturneText.T("Открыть камеры с любой точки карты.", "Open cameras from anywhere on the map."), __instance._muted);
            by += 26f;
            if (!__instance.SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f),
                    NocturneText.T("ОТКРЫТЬ КАМЕРЫ", "OPEN CAMERAS"), NocturneStyle.Current.Accent))
                return;

            string result = OpenCameras();
            if (result == null)
                __instance.RequestClose();
            else
                NocturneToast.Push(NocturneText.T("Камеры", "Cameras"), result, 2.5f, NocturneNotifyKind.Info);
        }
    }

    private static string OpenCameras()
    {
        PlayerControl me = PlayerControl.LocalPlayer;
        if (ShipStatus.Instance == null || me == null || me.Data == null)
            return NocturneText.T("Доступно только в матче.", "Available in a match only.");
        if (MeetingHud.Instance != null || ExileController.Instance != null || Minigame.Instance != null)
            return NocturneText.T("Сейчас нельзя открыть камеры.", "Cannot open cameras right now.");

        SystemConsole[] consoles = UnityEngine.Object.FindObjectsOfType<SystemConsole>();
        foreach (SystemConsole console in consoles)
        {
            if (console == null || console.MinigamePrefab == null) continue;
            Minigame prefab = console.MinigamePrefab;
            if (prefab.TryCast<SurveillanceMinigame>() == null
                && prefab.TryCast<PlanetSurveillanceMinigame>() == null
                && prefab.TryCast<FungleSurveillanceMinigame>() == null)
                continue;

            float distance = console.usableDistance;
            bool fromBelow = console.onlyFromBelow;
            try
            {
                console.usableDistance = float.MaxValue;
                console.onlyFromBelow = false;
                console.Use();
            }
            finally
            {
                if (console != null)
                {
                    console.usableDistance = distance;
                    console.onlyFromBelow = fromBelow;
                }
            }

            return Minigame.Instance != null ? null
                : NocturneText.T("Не удалось открыть камеры в текущем состоянии.", "Could not open cameras in the current state.");
        }

        return NocturneText.T("На этой карте консоль камер не найдена.", "No camera console found on this map.");
    }
}
