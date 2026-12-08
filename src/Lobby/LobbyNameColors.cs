using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Nocturne;

internal static class LobbyNameColors
{
    internal static readonly (string Ru, string En, Color Tint)[] Palette =
    {
        ("КРАСНЫЙ", "RED", new Color(0.9f, 0.36f, 0.36f)),
        ("ГОЛУБОЙ", "BLUE", new Color(0.55f, 0.7f, 1f)),
        ("ФИОЛЕТОВЫЙ", "PURPLE", new Color(0.78f, 0.42f, 0.95f)),
        ("ЗОЛОТОЙ", "GOLD", new Color(0.95f, 0.78f, 0.3f)),
        ("ОРАНЖЕВЫЙ", "ORANGE", new Color(0.86f, 0.5f, 0.28f)),
        ("РОЗОВЫЙ", "PINK", new Color(1f, 0.57f, 0.82f)),
        ("ЗЕЛЁНЫЙ", "GREEN", new Color(0.36f, 0.86f, 0.48f)),
        ("БИРЮЗОВЫЙ", "CYAN", new Color(0.32f, 0.92f, 0.91f)),
        ("ЛАЙМ", "LIME", new Color(0.74f, 0.96f, 0.35f)),
        ("ЖЁЛТЫЙ", "YELLOW", new Color(1f, 0.94f, 0.54f)),
        ("БЕЛЫЙ", "WHITE", Color.white),
        ("СЕРЕБРО", "SILVER", new Color(0.73f, 0.77f, 0.82f)),
        ("ИНДИГО", "INDIGO", new Color(0.50f, 0.49f, 1f)),
        ("КОРАЛЛ", "CORAL", new Color(1f, 0.55f, 0.48f)),
        ("ЛАВАНДА", "LAVENDER", new Color(0.79f, 0.70f, 1f)),
        ("МЯТНЫЙ", "MINT", new Color(0.60f, 1f, 0.78f)),
        ("ПЕРСИК", "PEACH", new Color(1f, 0.76f, 0.63f)),
        ("БОРДОВЫЙ", "MAROON", new Color(0.72f, 0.27f, 0.40f)),
        ("МОРСКОЙ", "TEAL", new Color(0.20f, 0.70f, 0.64f)),
        ("ФУКСИЯ", "MAGENTA", new Color(1f, 0.32f, 0.87f)),
        ("САПФИР", "SAPPHIRE", new Color(0.30f, 0.53f, 0.95f)),
    };

    private static readonly Dictionary<uint, (PlayerControl Player, string Original, string Colored, Color? Start, Color? End, string Styles)> Colors = new();
    private static readonly char[] Markup = { '<', '>', '\r', '\n' };
    private static LobbyBehaviour _lobby;

    internal static bool CanChange(PlayerControl pc)
    {
        if (!NocturneConfig.ModProtocol.Value) return false;

        var net = AmongUsClient.Instance;
        if (net == null || !net.AmHost || net.IsGameStarted || net.IsGamePublic || LobbyBehaviour.Instance == null)
            return false;

        var gsm = GameStartManager.Instance;
        if (gsm == null || gsm.startState != GameStartManager.StartingStates.NotStarting)
            return false;

        return pc != null && !pc.AmOwner && !pc.isDummy && pc.Data != null && !pc.Data.Disconnected;
    }

    internal static void ApplyCommand(PlayerControl sender, string arg)
    {
        if (!CanChange(sender) || NocturneMuteList.Hides(sender)) return;

        if (arg == "reset" || arg == "сброс")
        {
            Reset(sender);
            return;
        }

        string[] parts = arg.Split(' ', 7, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return;

        Color? start = null, end = null;
        int i = 0;
        if (parts[0] == "gradient" || parts[0] == "градиент")
        {
            if (parts.Length < 3 || !TryColor(parts[1], out Color a) || !TryColor(parts[2], out Color b)) return;
            start = a;
            end = b;
            i = 3;
        }
        else if (TryColor(parts[0], out Color color))
        {
            start = color;
            i = 1;
        }

        string styles = string.Empty;
        for (; i < parts.Length; i++)
        {
            char tag = parts[i] switch
            {
                "bold" or "жирный" => 'b',
                "italic" or "курсив" => 'i',
                "underline" or "подчерк" or "подчёрк" => 'u',
                "strike" or "зачерк" or "зачёрк" => 's',
                _ => '\0',
            };
            if (tag == '\0' || styles.IndexOf(tag) >= 0) return;
            styles += tag;
        }

        Set(sender, start, end, styles);
    }

    private static bool TryColor(string arg, out Color color)
    {
        if (arg.Length == 7 && arg[0] == '#'
            && uint.TryParse(arg.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint rgb))
        {
            color = new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
            return true;
        }

        if (arg == "зеленый") arg = "зелёный";
        if (arg == "желтый") arg = "жёлтый";
        foreach (var (ru, en, tint) in Palette)
        {
            if (string.Equals(arg, en, StringComparison.OrdinalIgnoreCase) || string.Equals(arg, ru, StringComparison.OrdinalIgnoreCase))
            {
                color = tint;
                return true;
            }
        }

        color = default;
        return false;
    }

    internal static bool IsApplied(PlayerControl pc, string name)
    {
        return Colors.Count != 0 && _lobby != null && _lobby == LobbyBehaviour.Instance
            && Colors.TryGetValue(pc.NetId, out var entry) && entry.Player == pc
            && string.Equals(entry.Colored, name, StringComparison.Ordinal);
    }

    internal static void Set(PlayerControl pc, Color color) => Set(pc, color, null, string.Empty);

    private static void Set(PlayerControl pc, Color? start, Color? end, string addedStyles)
    {
        if (!CanChange(pc)) return;

        var lobby = LobbyBehaviour.Instance;
        if (_lobby != lobby)
        {
            Colors.Clear();
            _lobby = lobby;
        }

        string current = pc.Data.PlayerName;
        string original = current;
        string styles = string.Empty;
        if (Colors.TryGetValue(pc.NetId, out var entry) && entry.Player == pc
            && (string.Equals(entry.Colored, current, StringComparison.Ordinal)
                || string.Equals(entry.Original, current, StringComparison.Ordinal)))
        {
            original = entry.Original;
            styles = entry.Styles;
            if (!start.HasValue)
            {
                start = entry.Start;
                end = entry.End;
            }
        }

        if (string.IsNullOrWhiteSpace(original) || original.IndexOfAny(Markup) >= 0) return;

        foreach (char tag in addedStyles)
            if (styles.IndexOf(tag) < 0)
                styles += tag;

        var text = new StringBuilder(original.Length + 48);
        foreach (char tag in styles)
            text.Append('<').Append(tag).Append('>');

        if (start is Color a && end is Color b && !a.Equals(b))
        {
            int[] offsets = StringInfo.ParseCombiningCharacters(original);
            for (int i = 0; i < offsets.Length; i++)
            {
                int offset = offsets[i];
                int length = (i + 1 < offsets.Length ? offsets[i + 1] : original.Length) - offset;
                if (length == 1 && original[offset] == ' ')
                {
                    text.Append(' ');
                    continue;
                }

                float pos = offsets.Length == 1 ? 0.5f : (float)i / (offsets.Length - 1);
                text.Append("<#").Append(ColorUtility.ToHtmlStringRGB(Color.Lerp(a, b, pos))).Append('>');
                text.Append(original, offset, length).Append("</color>");
            }
        }
        else if (start is Color solid)
        {
            text.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(solid)).Append('>');
            text.Append(original).Append("</color>");
        }
        else
        {
            text.Append(original);
        }

        for (int i = styles.Length - 1; i >= 0; i--)
            text.Append("</").Append(styles[i]).Append('>');

        string colored = text.ToString();
        if (!string.Equals(current, colored, StringComparison.Ordinal))
            pc.RpcSetName(colored);
        Colors[pc.NetId] = (pc, original, colored, start, end, styles);
    }

    internal static void Reset(PlayerControl pc)
    {
        if (!CanChange(pc) || _lobby != LobbyBehaviour.Instance
            || !Colors.TryGetValue(pc.NetId, out var entry) || entry.Player != pc)
            return;

        Restore(pc, entry.Original, entry.Colored);
        Colors.Remove(pc.NetId);
    }

    private static void Restore(PlayerControl pc, string original, string colored)
    {
        if (pc != null && pc.Data != null && !pc.Data.Disconnected
            && (string.Equals(pc.Data.PlayerName, colored, StringComparison.Ordinal)
                || string.Equals(pc.Data.PlayerName, original, StringComparison.Ordinal)))
            pc.RpcSetName(original);
    }

    internal static void ResetIfProtocolOff()
    {
        if (Colors.Count != 0 && !NocturneConfig.ModProtocol.Value)
            ResetAll();
    }

    internal static void ResetAll()
    {
        if (Colors.Count == 0) return;

        var net = AmongUsClient.Instance;
        if (_lobby != null && _lobby == LobbyBehaviour.Instance && net != null && net.AmHost)
        {
            foreach (var entry in Colors.Values)
                Restore(entry.Player, entry.Original, entry.Colored);
            net.SendAllStreamedObjects();
        }
        Colors.Clear();
        _lobby = null;
    }

    internal static void Forget(LobbyBehaviour lobby)
    {
        if (_lobby != lobby) return;

        Colors.Clear();
        _lobby = null;
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.StartGame))]
internal static class RestoreNamesBeforeStartPatch
{
    public static void Prefix() => LobbyNameColors.ResetAll();
}

[HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.ChangeGamePublic))]
internal static class RestoreNamesBeforePublicPatch
{
    public static void Prefix(bool __0)
    {
        if (__0)
            LobbyNameColors.ResetAll();
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.OnDestroy))]
internal static class ForgetLobbyNameColorsPatch
{
    public static void Prefix(LobbyBehaviour __instance) => LobbyNameColors.Forget(__instance);
}
