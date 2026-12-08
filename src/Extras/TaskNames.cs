using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Nocturne;

internal static class TaskNames
{
    private const string Green = "#00DD00";

    private static readonly Regex ColorTag = new Regex("</?color[^>]*>", RegexOptions.Compiled);

    internal static string Style(string src, string marker)
    {
        if (!NocturneConfig.TaskListColor.Value || string.IsNullOrEmpty(src))
            return src;

        string[] lines = src.Split('\n');
        var rooms = new Dictionary<string, StringBuilder>(StringComparer.Ordinal);
        var sections = new List<StringBuilder>();
        string place = "#" + ColorUtility.ToHtmlStringRGB(NocturneStyle.Current.Accent);
        string name = TaskColor();
        StringBuilder plain = null;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r');
            string body = ColorTag.Replace(line, "");
            int split = body.IndexOf(": ", StringComparison.Ordinal);
            if (split <= 0)
            {
                if (plain == null)
                {
                    plain = new StringBuilder();
                    sections.Add(plain);
                }

                if (line.Length == 0 || body == "None")
                    plain.Append(line).Append('\n');
                else
                    plain.Append("<color=").Append(name).Append('>').Append(body).Append("</color>\n");
                continue;
            }

            plain = null;
            string room = body.Substring(0, split);
            if (!rooms.TryGetValue(room, out var section))
            {
                section = new StringBuilder();
                section.Append("<size=78%><color=").Append(place).Append("><b>").Append(room).Append("</b></color></size>\n");
                rooms.Add(room, section);
                sections.Add(section);
            }

            section.Append("<color=").Append(name).Append('>').Append(body, split + 2, body.Length - split - 2).Append("</color>");
            if (line.IndexOf(Green, StringComparison.OrdinalIgnoreCase) >= 0)
                section.Append(' ').Append("<color=").Append(Green).Append("><voffset=-0.1em>").Append(marker).Append("</voffset></color>");

            section.Append('\n');
        }

        var sb = new StringBuilder(src.Length + 128);
        foreach (var section in sections)
            sb.Append(section);

        if (sb.Length == 0)
            return src;

        return sb.ToString().TrimEnd('\n');
    }

    internal static Color Tint()
    {
        return Color.HSVToRGB(NocturneConfig.TaskColorH.Value, NocturneConfig.TaskColorS.Value, NocturneConfig.TaskColorV.Value);
    }

    private static string TaskColor()
    {
        return "#" + ColorUtility.ToHtmlStringRGB(Tint());
    }
}

[HarmonyPatch(typeof(TaskPanelBehaviour), nameof(TaskPanelBehaviour.SetTaskText))]
internal static class TaskNamesPatch
{
    private static void Prefix(TaskPanelBehaviour __instance, ref string __0)
    {
        if (NocturneConfig.Vanilla || string.IsNullOrEmpty(__0) || __instance == null)
            return;

        __0 = TaskNames.Style(__0, Marker(__instance));
    }

    private static string Marker(TaskPanelBehaviour panel)
    {
        TextMeshPro text = panel.GetComponentInChildren<TextMeshPro>();
        if (text == null || text.font == null)
            return "+";

        if (text.font.HasCharacter('✓'))
            return "✓";

        if (text.font.HasCharacter('√'))
            return "√";

        return "+";
    }
}
