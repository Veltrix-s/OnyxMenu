using UnityEngine;

namespace Nocturne;

public sealed class EndRole : MonoBehaviour
{
    private const float FindStep = 0.5f;

    private readonly RolePainter _paint = new RolePainter();
    private float _nextFind;
    private EndGameManager _end;

    public void LateUpdate()
    {
        if (NocturneConfig.Vanilla || !NocturneConfig.EndRoleColor.Value)
        {
            _paint.RestoreText();
            _paint.RestoreBar();
            return;
        }

        EndGameManager end = Target();
        if (end == null)
        {
            _paint.RestoreText();
            _paint.RestoreBar();
            return;
        }

        IntroStyle.Skin skin = IntroStyle.Get(IntroStyle.LocalRole());
        _paint.Text(end.WinText, skin, true, true);
        _paint.Bar(end.BackgroundBar, skin);
    }

    private EndGameManager Target()
    {
        if (_end != null && !_end.gameObject.activeInHierarchy)
            _end = null;

        if (_end != null)
            return _end;

        EndGameManager found = Patches.EndScreen.Live;
        if (found == null && Time.time >= _nextFind)
        {
            _nextFind = Time.time + FindStep;
            found = UnityEngine.Object.FindObjectOfType<EndGameManager>();
        }

        if (found != null && !found.gameObject.activeInHierarchy)
            found = null;

        _end = found;
        return _end;
    }
}
