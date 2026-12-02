using System;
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
        StringBuilder sb = new StringBuilder(src.Length + 128);
        string place = "#" + ColorUtility.ToHtmlStringRGB(NocturneStyle.Current.Accent);
        string name = TaskColor();
        string last = null;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r');
            if (line.Length == 0)
            {
                sb.Append('\n');
                continue;
            }

            string body = ColorTag.Replace(line, "");
            if (body == "None")
            {
                sb.Append(line).Append('\n');
                continue;
            }

            int split = body.IndexOf(": ", StringComparison.Ordinal);
            if (split <= 0)
            {
                sb.Append("<color=").Append(name).Append('>').Append(body).Append("</color>\n");
                continue;
            }

            string room = body.Substring(0, split);
            string task = body.Substring(split + 2);
            if (room != last)
            {
                sb.Append("<size=78%><color=").Append(place).Append("><b>").Append(room).Append("</b></color></size>\n");
                last = room;
            }

            sb.Append("<color=").Append(name).Append('>').Append(task).Append("</color>");
            if (line.IndexOf(Green, StringComparison.OrdinalIgnoreCase) >= 0)
                sb.Append(' ').Append("<color=").Append(Green).Append("><voffset=-0.1em>").Append(marker).Append("</voffset></color>");

            sb.Append('\n');
        }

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
