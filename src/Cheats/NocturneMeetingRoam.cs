using UnityEngine;

namespace Nocturne;

internal static class NocturneMeetingRoam
{
    internal static string Roam()
    {
        try
        {
            if (MeetingHud.Instance != null)
            {
                MeetingHud.Instance.DespawnOnDestroy = false;
                UnityEngine.Object.Destroy(MeetingHud.Instance.gameObject);
                if (!Restore())
                    return NocturneText.T("Собрание закрыто, но управление восстановлено не полностью.", "Meeting closed, but controls were only partly restored.");
                return NocturneText.T("Ходим — у других собрание идёт.", "Roaming. The meeting still runs for others.");
            }
            if (ExileController.Instance != null)
            {
                ExileController.Instance.ReEnableGameplay();
                ExileController.Instance.WrapUp();
                if (!Restore())
                    return NocturneText.T("Экран выгона закрыт, но управление восстановлено не полностью.", "Ejection screen closed, but controls were only partly restored.");
                return NocturneText.T("Вышли с экрана выгона.", "Left the ejection screen.");
            }
        }
finally{}        return NocturneText.T("Сейчас нет собрания.", "No meeting right now.");
    }

    private static bool Restore()
    {
        bool restored = true;
        HudManager h = HudManager.Instance;
        try
        {
            if (h != null)
            {
                h.SetHudActive(true);
                h.SetMapAndInfoButtonsEnabled(true);
                h.StartCoroutine(h.CoFadeFullScreen(Ui.Black, Ui.Clear, 0.2f, false));
            }
        }
finally{}        try
        {
            if (ControllerManager.Instance != null)
                ControllerManager.Instance.CloseAndResetAll();
        }
finally{}        try
        {
            if (Camera.main != null)
            {
                FollowerCamera fc = Camera.main.GetComponent<FollowerCamera>();
                if (fc != null)
                    fc.Locked = false;
            }
        }
finally{}        return restored;
    }
}
