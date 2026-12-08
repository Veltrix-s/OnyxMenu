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
        if (reader == null) return true;

        int pos = reader.Position;
        try
        {
            if (!ReadPacked(reader, reader.Length, out uint size) ||
                size > MaxWire * 3 || size > reader.BytesRemaining)
                return true;

            reader.Position = pos;
            return reader.ReadString().Length > MaxWire;
        }
        finally
        {
            reader.Position = pos;
        }
    }

    private static bool ReadPacked(MessageReader reader, int end, out uint value)
    {
        value = 0;
        for (int shift = 0; shift < 35; shift += 7)
        {
            if (reader.Position >= end) return false;
            byte b = reader.ReadByte();
            if (shift == 28 && b > 15) return false;
            value |= (uint)(b & 0x7F) << shift;
            if ((b & 0x80) == 0) return true;
        }
        return false;
    }

    internal static bool IsChat(byte call)
    {
        return call == (byte)RpcCalls.SendChat || call == (byte)RpcCalls.SendQuickChat || call == (byte)RpcCalls.SendChatNote;
    }

    internal static bool ShouldDrop(MessageReader reader, out bool spoofed)
    {
        spoofed = false;
        if (reader == null) return false;
        byte tag = reader.Tag;
        if (tag != 5 && tag != 6) return false;
        if (reader.BytesRemaining < 4) return true;

        int pos = reader.Position;
        try
        {
            reader.ReadInt32();
            if (tag == 6 && !ReadPacked(reader, reader.Length, out _)) return true;

            while (reader.BytesRemaining >= 3)
            {
                int len = reader.ReadUInt16();
                byte part = reader.ReadByte();
                if (len > reader.BytesRemaining) return true;
                int end = reader.Position + len;

                if (part == 2)
                {
                    if (!ReadPacked(reader, end, out uint id) || reader.Position >= end) return true;
                    byte inner = reader.ReadByte();
                    if (IsChat(inner) && inner != (byte)RpcCalls.SendQuickChat)
                    {
                        PlayerControl me = PlayerControl.LocalPlayer;
                        if (me != null && me.NetId == id)
                        {
                            spoofed = true;
                            return true;
                        }
                    }
                }

                reader.Position = end;
            }
            return reader.BytesRemaining != 0;
        }
        finally
        {
            reader.Position = pos;
        }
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
        if (!ChatFlood.Allow(__instance, callId)) return false;

        if (callId == (byte)RpcCalls.SendChat && ChatFlood.TooLong(reader))
        {
            ChatFlood.Note(false);
            return false;
        }

        return true;
    }
}

[HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.HandleMessage))]
internal static class ChatFloodPacketPatch
{
    public static bool Prefix([HarmonyArgument(0)] MessageReader reader)
    {
        if (!ChatFlood.On || !ChatFlood.ShouldDrop(reader, out bool spoofed)) return true;
        ChatFlood.Note(spoofed);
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
