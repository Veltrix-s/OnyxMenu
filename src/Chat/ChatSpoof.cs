using System;
using HarmonyLib;
using Hazel;
using InnerNet;

namespace Nocturne;

internal static class ChatSpoof
{
    internal static bool Allowed =>
        Utils.Host && NocturneConfig.ModProtocol.Value && AmongUsClient.Instance != null;

    internal static bool Send(PlayerControl target, string text)
    {
        AmongUsClient net = AmongUsClient.Instance;
        if (!Allowed || target == null || target.Data == null || string.IsNullOrWhiteSpace(text))
            return false;

        string msg = text.Trim();
        if (msg.Length > ChatFlood.MaxWire)
            msg = msg.Substring(0, ChatFlood.MaxWire);

        MessageWriter packet = MessageWriter.Get(SendOption.Reliable);
        packet.StartMessage(6);
        packet.Write(net.GameId);
        packet.WritePacked(target.OwnerId);
        packet.StartMessage(2);
        packet.WritePacked(target.NetId);
        packet.Write((byte)RpcCalls.SendChat);
        packet.Write(msg);
        packet.EndMessage();
        packet.EndMessage();
        net.SendOrDisconnect(packet);
        packet.Recycle();

        if (HudManager.Instance != null && HudManager.Instance.Chat != null)
            HudManager.Instance.Chat.AddChat(target, msg);
        return true;
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSendChat))]
internal static class ChatSpoofRpcPatch
{
    public static bool Prefix(PlayerControl __instance, [HarmonyArgument(0)] string chatText)
    {
        if (__instance != PlayerControl.LocalPlayer || string.IsNullOrEmpty(chatText))
            return true;
        if (!chatText.StartsWith("/as ", StringComparison.Ordinal))
            return true;

        int split = chatText.IndexOf(' ', 4);
        if (split > 4 && byte.TryParse(chatText.Substring(4, split - 4), out byte pid)
            && ChatSpoof.Send(Utils.ById(pid), chatText.Substring(split + 1).Trim()))
            return false;

        NocturneToast.Push(NocturneText.T("Чат", "Chat"),
            NocturneText.T("Нужен хост с «Мод протокол +25» и ID игрока: /as 3 текст", "Host with Mod Protocol +25 and player id: /as 3 text"),
            2.5f, NocturneNotifyKind.Warning);
        return false;
    }
}
