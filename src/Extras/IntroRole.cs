using BepInEx.Logging;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using TMPro;
using UnityEngine;

namespace Nocturne;

public sealed class IntroRole : MonoBehaviour
{
    private const float FindStep = 0.5f;

    internal static IntroCutscene Live;

    private readonly RolePainter _paint = new RolePainter();
    private float _nextFind;
    private IntroCutscene _cut;

    public void LateUpdate()
    {
        bool textOn = NocturneConfig.IntroRoleColor.Value;
        bool backOn = NocturneConfig.IntroBgColor.Value;
        if (NocturneConfig.Vanilla || (!textOn && !backOn))
        {
            _paint.RestoreText();
            _paint.RestoreBar();
            return;
        }

        IntroCutscene cutscene = Cutscene();
        if (cutscene == null)
        {
            _paint.RestoreText();
            _paint.RestoreBar();
            return;
        }

        IntroStyle.Skin skin = IntroStyle.Get(IntroStyle.LocalRole());
        if (textOn)
            PaintText(cutscene, skin);
        else
            _paint.RestoreText();

        if (backOn)
            _paint.Bar(cutscene.BackgroundBar, skin);
        else
            _paint.RestoreBar();
    }

    [HideFromIl2Cpp]
    private void PaintText(IntroCutscene cutscene, IntroStyle.Skin skin)
    {
        _paint.Text(cutscene.RoleText, skin, true, true);
        _paint.Text(cutscene.TeamTitle, skin, true, false);
        _paint.Text(cutscene.YouAreText, skin, false, false);
        _paint.Text(cutscene.RoleBlurbText, skin, false, false);
        _paint.Text(cutscene.ImpostorText, skin, false, false);
        _paint.Text(cutscene.ImpostorTitle, skin, false, false);
        _paint.Text(cutscene.ImpostorName, skin, false, false);
    }

    private IntroCutscene Cutscene()
    {
        if (_cut != null && !_cut.gameObject.activeInHierarchy)
            _cut = null;

        if (_cut != null)
            return _cut;

        IntroCutscene found = Live;
        if (found == null)
            found = IntroCutscene.Instance;

        if (found == null && Time.time >= _nextFind)
        {
            _nextFind = Time.time + FindStep;
            found = UnityEngine.Object.FindObjectOfType<IntroCutscene>();
        }

        if (found != null && !found.gameObject.activeInHierarchy)
            found = null;

        _cut = found;
        return _cut;
    }


}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.CoBegin))]
internal static class IntroRoleHook
{
    public static void Prefix(IntroCutscene __instance)
    {
        IntroRole.Live = __instance;
    }
}
