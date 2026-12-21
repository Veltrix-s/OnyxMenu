using System;

namespace Nocturne;

internal sealed class Guard
{
    private readonly string _tag;
    private readonly Action[] _steps;
    private readonly int[] _errs;

    internal Guard(string tag, params Action[] steps)
    {
        _tag = tag;
        _steps = steps;
        _errs = new int[steps.Length];
    }

    internal void Run()
    {
        for (int i = 0; i < _steps.Length; i++)
        {
            try
            {
                _steps[i]();
            }
            catch (Exception e)
            {
                int count = _errs[i];
                if (count < int.MaxValue)
                    count = ++_errs[i];
                if ((count & (count - 1)) == 0)
                    NocturnePlugin.Logger.LogWarning($"[{_tag}] Step {i} failed ({count}): {e}");
            }
        }
    }
}
