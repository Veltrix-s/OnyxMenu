namespace Nocturne.Patches;

internal static class ModRegistrationSpoof
{
    private static readonly string[] Guids =
    {
        null,
        "",
        "8e1cb19a-c671-bd46-7470-e047162e87ff",
        "e39ea5e7-0043-598b-b828-3bc27fb9f519",
        "9f21dfdc-1224-4322-af7b-63db54cea706"
    };

    private static string _original;
    private static string _applied;
    private static bool _active;

    internal static string Name(int index)
    {
        return index switch
        {
            1 => NocturneText.T("Без регистрации", "None"),
            2 => "Endless Host Roles",
            3 => "Town of Next",
            4 => "Super New Roles",
            _ => NocturneText.T("Без изменений", "Unchanged")
        };
    }

    internal static void Init()
    {
        NocturneConfig.SpoofModRegistration.SettingChanged += OnChanged;
        NocturneConfig.SpoofModRegistrationEnabled.SettingChanged += OnChanged;
        Apply();
    }

    private static void OnChanged(object sender, System.EventArgs e)
    {
        Apply();
    }

    private static void Apply()
    {
        int index = Ui.Clamp(NocturneConfig.SpoofModRegistration.Value, 0, Guids.Length - 1);
        if (NocturneConfig.SpoofModRegistrationEnabled.Value)
            NocturneConfig.ModProtocol.Value = true;

        if (!NocturneConfig.SpoofModRegistrationEnabled.Value || index == 0)
        {
            Restore();
            return;
        }

        if (!_active)
            _original = CurrentModRegistration.ModRegistrationGuidString;
        _applied = Guids[index];
        CurrentModRegistration.ModRegistrationGuidString = _applied;
        _active = true;
    }

    internal static void Restore()
    {
        if (!_active) return;
        if (CurrentModRegistration.ModRegistrationGuidString == _applied)
            CurrentModRegistration.ModRegistrationGuidString = _original;
        _active = false;
        _original = null;
        _applied = null;
    }
}
