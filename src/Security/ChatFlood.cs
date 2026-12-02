using System.Collections.Generic;
using HarmonyLib;
using Hazel;
using InnerNet;
using UnityEngine;

namespace Nocturne;

internal static class ChatFlood
{
    private const float Refill = 3f;
    private const float Burst = 10f;
    private const int PerFrame = 30;

    internal const int MaxLen = 1200;
    internal const int MaxWire = 200;

    private struct Bucket
    {
        public float tokens;
        public float at;
        public int frame;
        public int inFrame;
    }

    private static readonly Dictionary<byte, Bucket> buckets = new Dictionary<byte, Bucket>();

    internal static bool On => NocturneConfig.BlockChatFlood.Value;

    internal static void Reset()
    {
        buckets.Clear();
    }

    internal static bool Allow(PlayerControl src, byte call)
    {
        if (!On) return true;

        PlayerControl me = PlayerControl.LocalPlayer;
        if (me == null || src == null) return true;

        if (src == me && call != (byte)RpcCalls.SendQuickChat)
        {
            Note(true);
            return false;
        }

        int f = Time.frameCount;
        byte id = src.PlayerId;
        buckets.TryGetValue(id, out Bucket b);

        if (b.frame != f)
        {
            b.frame = f;
            b.inFrame = 0;
        }

        if (++b.inFrame > PerFrame)
        {
            buckets[id] = b;
            Note(false);
            return false;
        }

        float now = Time.unscaledTime;
        b.tokens = b.at <= 0f ? Burst : Mathf.Min(Burst, b.tokens + (now - b.at) * Refill);
        b.at = now;

        bool pass = b.tokens >= 1f;
        if (pass) b.tokens -= 1f;
        buckets[id] = b;

        if (!pass) Note(false);
        return pass;
    }

    internal static bool TooLong(MessageReader reader)
    {
        if (reader == null) return false;

        int pos = reader.Position;
        try
        {
            MessageReader copy = MessageReader.Get(reader);
            try
            {
                return copy.ReadString().Length > MaxWire;
            }
            finally { copy.Recycle(); }
        }
        finally
        {
            reader.Position = pos;
        }
    }

    internal static bool IsChat(byte call)
    {
        return call == (byte)RpcCalls.SendChat || call == (byte)RpcCalls.SendQuickChat || call == (byte)RpcCalls.SendChatNote;
    }

    internal static bool Spoofed(MessageReader reader)
    {
        byte tag = reader.Tag;
        if (tag != 5 && tag != 6) return false;
        if (reader.BytesRemaining < 4) return false;

        int pos = reader.Position;
        bool hit = false;
        try
        {
            reader.ReadInt32();
            if (tag == 6) reader.ReadPackedInt32();

            while (reader.BytesRemaining >= 3)
            {
                int len = reader.ReadUInt16();
                byte part = reader.ReadByte();
                int end = reader.Position + len;

                if (part == 2 && len >= 2)
                {
                    uint id = reader.ReadPackedUInt32();
                    byte inner = reader.ReadByte();
                    if (IsChat(inner) && inner != (byte)RpcCalls.SendQuickChat)
                    {
                        PlayerControl me = PlayerControl.LocalPlayer;
                        if (me != null && me.NetId == id)
                        {
                            hit = true;
                            break;
                        }
                    }
                }

                if (end > reader.Length) break;
                reader.Position = end;
            }
        }
        finally
        {
            reader.Position = pos;
        }

        return hit;
    }

    internal static void Note(bool spoofed)
    {
        if (spoofed)
            NocturneSecurityNotify.Once("chat", 2f, "Отбит чат-флуд от твоего имени", "Blocked a chat flood faked as you");
        else
            NocturneSecurityNotify.Once("chat", 2f, "Отсечён чат-флуд", "Trimmed a chat flood");
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
[HarmonyPriority(Priority.High)]
internal static class ChatFloodRpcPatch
{
    public static bool Prefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        if (!ChatFlood.IsChat(callId)) return true;

        if (callId == (byte)RpcCalls.SendChat && ChatFlood.TooLong(reader))
        {
            ChatFlood.Note(false);
            return false;
        }

        return ChatFlood.Allow(__instance, callId);
    }
}

[HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.HandleMessage))]
internal static class ChatFloodPacketPatch
{
    public static bool Prefix([HarmonyArgument(0)] MessageReader reader)
    {
        if (!ChatFlood.On || !ChatFlood.Spoofed(reader)) return true;
        ChatFlood.Note(true);
        return false;
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
[HarmonyPriority(Priority.First)]
internal static class ChatFloodTrimPatch
{
    public static void Prefix(ref string chatText)
    {
        if (!ChatFlood.On || string.IsNullOrEmpty(chatText)) return;
        if (chatText.Length <= ChatFlood.MaxLen) return;
        chatText = chatText.Substring(0, ChatFlood.MaxLen);
    }
}
