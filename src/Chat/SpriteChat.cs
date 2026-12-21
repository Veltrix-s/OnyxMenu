using System;
using System.Collections.Generic;
using HarmonyLib;
using Hazel;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;

namespace Nocturne;

internal static class SpriteChat
{
    private static readonly string[] AllSheets = { "EmojiOne", "RoleIcons" };
    private static readonly string[][] Defaults =
    {
        new[] { "Smiling face with smiling eyes", "1f60b", "1f60d", "1f60e", "Grinning face", "1f601", "Face with tears of joy", "1f603", "1f604", "1f605", "1f606", "1f609", "1f923", "263a", "2639" },
        new[] { "GuardianAngelRole", "ScientistRole", "PhantomRole", "ShapeshifterRole", "NoisemakerRole", "EngineerRole", "TrackerRole", "DetectiveRole", "ViperRole", "JudgeRole", "SpiritGuideRole" }
    };
    internal static string[] Sheets = { "EmojiOne", "RoleIcons" };
    internal static string[][] Names = { Defaults[0], Defaults[1] };
    internal static string[][] Labels = { Defaults[0], Defaults[1] };
    private static readonly TMP_SpriteAsset[] Assets = new TMP_SpriteAsset[2];
    private static readonly List<(TMP_SpriteAsset owner, TMP_SpriteAsset fallback)> Added = new();
    private static TMP_SpriteAsset _primary;
    private static TMP_SpriteAsset _previousDefault;
    private static bool _applied;
    private static float _nextLoad;
    private static readonly List<ChatBubble> AssignedBubbles = new();

    internal static string Tag(int group, int index) => "<sprite=\"" + Sheets[group] + "\" name=\"" + Names[group][index] + "\">";

    private static void LoadAssets()
    {
        if (Time.realtimeSinceStartup < _nextLoad) return;
        _nextLoad = Time.realtimeSinceStartup + 5f;
        for (int i = 0; i < AllSheets.Length; i++)
        {
            if (Assets[i] != null) continue;
            Assets[i] = Resources.Load<TMP_SpriteAsset>("Sprite Assets/" + AllSheets[i]);
            if (Assets[i] != null) continue;
            var loaded = Resources.FindObjectsOfTypeAll(Il2CppType.From(typeof(TMP_SpriteAsset)));
            foreach (var obj in loaded)
            {
                var asset = obj.TryCast<TMP_SpriteAsset>();
                if (asset != null && asset.name == AllSheets[i])
                {
                    Assets[i] = asset;
                    break;
                }
            }
        }
    }

    internal static void RefreshGroups()
    {
        LoadAssets();
        var sheets = new List<string>();
        var names = new List<string[]>();
        for (int i = 0; i < AllSheets.Length; i++)
        {
            var entries = new List<string>();
            if (Assets[i] != null && Assets[i].spriteCharacterTable != null)
            {
                var iterator = Assets[i].spriteCharacterTable.GetEnumerator();
                while (iterator.MoveNext())
                {
                    var character = iterator.Current;
                    if (character != null && !string.IsNullOrEmpty(character.name) && character.name[0] != '.')
                        entries.Add(character.name);
                }
            }
            sheets.Add(AllSheets[i]);
            names.Add(entries.Count == 0 ? Defaults[i] : entries.ToArray());
        }
        Sheets = sheets.ToArray();
        Names = names.ToArray();
        var labels = new List<string[]>();
        for (int i = 0; i < names.Count; i++)
            labels.Add(Array.ConvertAll(names[i], name => DisplayName(sheets[i], name)));
        Labels = labels.ToArray();
    }

    private static string DisplayName(string sheet, string name)
    {
        if (sheet == "EmojiOne")
        {
            switch (name)
            {
                case "Smiling face with smiling eyes": return NocturneText.T("Улыбка", "Smile");
                case "1f60b": return NocturneText.T("Вкусно", "Yummy");
                case "1f60d": return NocturneText.T("Влюблён", "Love");
                case "1f60e": return NocturneText.T("Крутой", "Cool");
                case "Grinning face": return NocturneText.T("Ухмылка", "Grin");
                case "1f601": return NocturneText.T("Радость", "Happy");
                case "Face with tears of joy": return NocturneText.T("До слёз", "Joy");
                case "1f603": return NocturneText.T("Весёлый", "Glad");
                case "1f604": return NocturneText.T("Смеётся", "Laugh");
                case "1f605": return NocturneText.T("Неловко", "Sweat");
                case "1f606": return NocturneText.T("Хохот", "Laughing");
                case "1f609": return NocturneText.T("Подмигнул", "Wink");
                case "1f923": return NocturneText.T("Смех", "LOL");
                case "263a": return NocturneText.T("Доволен", "Pleased");
                case "2639": return NocturneText.T("Грусть", "Sad");
            }
        }
        else if (sheet == "RoleIcons")
        {
            switch (name)
            {
                case "GuardianAngelRole": return NocturneText.T("Ангел", "Guardian Angel");
                case "ScientistRole": return NocturneText.T("Учёный", "Scientist");
                case "PhantomRole": return NocturneText.T("Фантом", "Phantom");
                case "ShapeshifterRole": return NocturneText.T("Оборотень", "Shapeshifter");
                case "NoisemakerRole": return NocturneText.T("Паникёр", "Noisemaker");
                case "EngineerRole": return NocturneText.T("Инженер", "Engineer");
                case "TrackerRole": return NocturneText.T("Следопыт", "Tracker");
                case "DetectiveRole": return NocturneText.T("Детектив", "Detective");
                case "ViperRole": return NocturneText.T("Гадюка", "Viper");
                case "JudgeRole": return NocturneText.T("Судья", "Judge");
                case "SpiritGuideRole": return NocturneText.T("Инфлюэнсер", "Spirit Guide");
            }
        }
        return name.Length > 10 ? name.Substring(0, 9) + "…" : name;
    }

    private static void ApplySheets()
    {
        if (_applied) return;
        LoadAssets();
        _primary = Assets[0] != null ? Assets[0] : Assets[1];
        if (_primary == null) return;
        var settings = TMP_Settings.instance;
        if (settings == null) return;
        foreach (var asset in Assets)
        {
            if (asset == null || asset == _primary) continue;
            if (_primary.fallbackSpriteAssets == null)
                _primary.fallbackSpriteAssets = new Il2CppSystem.Collections.Generic.List<TMP_SpriteAsset>();
            if (!_primary.fallbackSpriteAssets.Contains(asset))
            {
                _primary.fallbackSpriteAssets.Add(asset);
                Added.Add((_primary, asset));
            }
        }
        _previousDefault = settings.m_defaultSpriteAsset;
        settings.m_defaultSpriteAsset = _primary;
        _applied = true;
    }

    internal static void Restore()
    {
        var settings = TMP_Settings.instance;
        if (_applied && settings != null && settings.m_defaultSpriteAsset == _primary)
            settings.m_defaultSpriteAsset = _previousDefault;
        foreach (var (owner, fallback) in Added)
        {
            if (owner != null && owner.fallbackSpriteAssets != null && fallback != null)
                owner.fallbackSpriteAssets.Remove(fallback);
        }
        Added.Clear();
        foreach (var bubble in AssignedBubbles)
        {
            if (bubble != null && bubble.TextArea != null && bubble.TextArea.spriteAsset == _primary)
                bubble.TextArea.spriteAsset = null;
        }
        AssignedBubbles.Clear();
        _previousDefault = null;
        _primary = null;
        _applied = false;
        _nextLoad = 0f;
    }

    internal static bool Send(string text)
    {
        if (!NocturneConfig.ModProtocol.Value) return false;
        PlayerControl me = PlayerControl.LocalPlayer;
        AmongUsClient net = AmongUsClient.Instance;
        HudManager hud = HudManager.Instance;
        if (me == null || net == null || net.GameId == 0 || hud == null || hud.Chat == null || string.IsNullOrEmpty(text))
            return false;
        if (text.Length > 100) text = text.Substring(0, 100);
        ApplySheets();
        hud.Chat.AddChat(me, text, false);
        MessageWriter writer = MessageWriter.Get(SendOption.Reliable);
        try
        {
            writer.StartMessage(InnerNet.Tags.GameData);
            writer.Write(net.GameId);
            writer.StartMessage(2);
            writer.WritePacked(me.NetId);
            writer.Write((byte)RpcCalls.SendChat);
            writer.Write(text);
            writer.EndMessage();
            writer.EndMessage();
            net.SendOrDisconnect(writer);
        }
        finally { writer.Recycle(); }
        NocturneChatSender.NoteChatSent();
        return true;
    }

    [HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetText))]
    private static class BubblePatch
    {
        private static void Prefix(ChatBubble __instance)
        {
            if (__instance == null || __instance.TextArea == null) return;
            ApplySheets();
            if (__instance.TextArea.spriteAsset == null && _primary != null)
            {
                __instance.TextArea.spriteAsset = _primary;
                AssignedBubbles.RemoveAll(bubble => bubble == null);
                if (!AssignedBubbles.Contains(__instance))
                    AssignedBubbles.Add(__instance);
            }
        }
    }
}
