using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Nocturne;

internal sealed class NotifyItem
{
    internal string Clock;
    internal string Title;
    internal string Detail;
    internal NocturneNotifyKind Kind;
    internal int Count;
    internal GUIContent Head;
    internal GUIContent Body;
    internal GUIContent Pill;

    internal float H;
    internal float TW;
    internal float DW;
    internal float Ofs;
    internal float MeasW = -1f;
    internal float MeasSc = -1f;
    internal int MeasCount = -1;

    internal void Set(string clock, string title, string detail, NocturneNotifyKind kind)
    {
        Clock = clock;
        Title = title;
        Detail = detail;
        Kind = kind;
        Count = 1;

        if (Head == null)
        {
            Head = new GUIContent();
            Body = new GUIContent();
            Pill = new GUIContent();
        }

        Head.text = title;
        Body.text = detail;
        Pill.text = string.Empty;
        MeasW = -1f;
    }

    internal void Repeat(string clock)
    {
        Clock = clock;
        if (Count < 99)
            Count++;

        Pill.text = Count > 1 ? "×" + Count : string.Empty;
        MeasCount = -1;
    }
}

internal static class NotifyLog
{
    internal const int Cap = 300;

    private const float MergeWindow = 4f;
    private const int SpareCap = 48;

    private static readonly List<NotifyItem> Items = new List<NotifyItem>(Cap);
    private static readonly List<NotifyItem> Spare = new List<NotifyItem>(SpareCap);
    private static readonly StringBuilder Copy = new StringBuilder(8192);

    private static string _clock;
    private static int _clockSec = -1;
    private static string _lastTitle;
    private static string _lastDetail;
    private static float _lastAt = -99f;
    private static int _unread;
    private static int _version;

    internal static bool Open;
    internal static List<NotifyItem> All => Items;
    internal static int Count => Items.Count;
    internal static int Version => _version;
    internal static int Unread => _unread;

    internal static void Add(string title, string detail, NocturneNotifyKind kind)
    {
        if (string.IsNullOrEmpty(title))
            return;

        float now = Time.unscaledTime;
        if (Items.Count > 0 && now - _lastAt < MergeWindow && title == _lastTitle && detail == _lastDetail)
        {
            Items[Items.Count - 1].Repeat(Clock());
            _lastAt = now;
            Touch();
            return;
        }

        NotifyItem item;
        int spare = Spare.Count;
        if (spare > 0)
        {
            item = Spare[spare - 1];
            Spare.RemoveAt(spare - 1);
        }
        else
        {
            item = new NotifyItem();
        }

        item.Set(Clock(), title, detail, kind);
        Items.Add(item);

        while (Items.Count > Cap)
        {
            NotifyItem old = Items[0];
            Items.RemoveAt(0);
            if (Spare.Count < SpareCap)
                Spare.Add(old);
        }

        _lastTitle = title;
        _lastDetail = detail;
        _lastAt = now;
        Touch();
    }

    internal static void Clear()
    {
        for (int i = 0; i < Items.Count && Spare.Count < SpareCap; i++)
            Spare.Add(Items[i]);

        Items.Clear();
        _unread = 0;
        _lastTitle = null;
        _lastDetail = null;
        _version++;
    }

    internal static void Read()
    {
        if (_unread == 0)
            return;

        _unread = 0;
        _version++;
    }

    internal static string CopyText()
    {
        Copy.Clear();
        for (int i = 0; i < Items.Count; i++)
        {
            NotifyItem it = Items[i];
            Copy.Append('[').Append(it.Clock).Append("] ").Append(it.Title);
            if (!string.IsNullOrEmpty(it.Detail))
                Copy.Append(" — ").Append(it.Detail);
            if (it.Count > 1)
                Copy.Append(" ×").Append(it.Count);
            Copy.Append('\n');
        }

        return Copy.ToString();
    }

    private static void Touch()
    {
        _version++;
        if (!Open && _unread < 999)
            _unread++;
    }

    private static string Clock()
    {
        DateTime now = DateTime.Now;
        int sec = now.Hour * 3600 + now.Minute * 60 + now.Second;
        if (sec != _clockSec)
        {
            _clockSec = sec;
            _clock = now.ToString("HH:mm:ss");
        }

        return _clock;
    }
}
