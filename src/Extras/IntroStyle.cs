using System.Collections.Generic;
using AmongUs.GameOptions;
using BepInEx.Configuration;

namespace Nocturne;

internal static class IntroStyle
{
    internal sealed class Skin
    {
        internal string Ru;
        internal string En;
        internal RoleTypes Role;
        internal ConfigEntry<float> TextH;
        internal ConfigEntry<float> TextS;
        internal ConfigEntry<float> TextV;
        internal ConfigEntry<float> BgH;
        internal ConfigEntry<float> BgS;
        internal ConfigEntry<float> BgV;
    }

    internal static readonly List<Skin> All = new List<Skin>();

    internal static int Pick
    {
        get
        {
            return NocturneConfig.IntroRolePick.Value;
        }
        set
        {
            NocturneConfig.IntroRolePick.Value = All.Count == 0 ? 0 : Ui.Clamp(value, 0, All.Count - 1);
        }
    }

    internal static Skin Get(RoleTypes role)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (All[i].Role == role)
                return All[i];
        }

        return null;
    }

    internal static Skin Current()
    {
        if (All.Count == 0)
            return null;

        return All[Ui.Clamp(Pick, 0, All.Count - 1)];
    }

    internal static string Name(Skin skin)
    {
        if (skin == null)
            return "";

        return NocturneText.T(skin.Ru, skin.En);
    }

    internal static RoleTypes LocalRole()
    {
        PlayerControl pc = PlayerControl.LocalPlayer;
        if (pc == null || pc.Data == null)
            return RoleTypes.Crewmate;

        RoleBehaviour role = pc.Data.Role;
        if (role != null)
            return Ghost(role.Role);

        return Ghost(pc.Data.RoleType);
    }

    private static RoleTypes Ghost(RoleTypes role)
    {
        if (role == RoleTypes.CrewmateGhost)
            return RoleTypes.Crewmate;

        if (role == RoleTypes.ImpostorGhost)
            return RoleTypes.Impostor;

        return role;
    }

    internal static void Bind(ConfigFile config)
    {
        float th = NocturneConfig.IntroRoleAH.Value;
        float ts = NocturneConfig.IntroRoleAS.Value;
        float tv = NocturneConfig.IntroRoleAV.Value;
        float bh = NocturneConfig.IntroRoleBH.Value;
        float bs = (NocturneConfig.IntroRoleBS.Value + NocturneConfig.IntroRoleAS.Value) * 0.5f;
        float bv = (NocturneConfig.IntroRoleBV.Value + NocturneConfig.IntroRoleAV.Value) * 0.31f;

        for (int i = 1; i < NocturneForceRoles.Roles.Length; i++)
        {
            (string Ru, string En, RoleTypes Role) item = NocturneForceRoles.Roles[i];
            string key = item.Role.ToString();
            var skin = new Skin { Ru = item.Ru, En = item.En, Role = item.Role };

            skin.TextH = config.Bind("Visual", "IntroTextH_" + key, th, "Intro role name, " + item.En + ": hue (0..1).");
            skin.TextS = config.Bind("Visual", "IntroTextS_" + key, ts, "Intro role name, " + item.En + ": saturation (0..1).");
            skin.TextV = config.Bind("Visual", "IntroTextV_" + key, tv, "Intro role name, " + item.En + ": brightness (0..1).");
            skin.BgH = config.Bind("Visual", "IntroBgH_" + key, bh, "Intro background, " + item.En + ": hue (0..1).");
            skin.BgS = config.Bind("Visual", "IntroBgS_" + key, bs, "Intro background, " + item.En + ": saturation (0..1).");
            skin.BgV = config.Bind("Visual", "IntroBgV_" + key, bv, "Intro background, " + item.En + ": brightness (0..1).");

            skin.TextH.Value = Ui.Clamp01(skin.TextH.Value);
            skin.TextS.Value = Ui.Clamp01(skin.TextS.Value);
            skin.TextV.Value = Ui.Clamp01(skin.TextV.Value);
            skin.BgH.Value = Ui.Clamp01(skin.BgH.Value);
            skin.BgS.Value = Ui.Clamp01(skin.BgS.Value);
            skin.BgV.Value = Ui.Clamp01(skin.BgV.Value);

            All.Add(skin);
        }

        NocturneConfig.IntroRolePick.Value = Ui.Clamp(NocturneConfig.IntroRolePick.Value, 0, All.Count - 1);
    }
}
