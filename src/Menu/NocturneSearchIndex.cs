using System.Collections.Generic;

namespace Nocturne;

internal sealed class SearchCard
{
    internal int Tab;
    internal int Grp;
    internal string Title;
}

internal sealed class SearchFeat
{
    internal string Key;
    internal int Kind;
    internal string Label;
    internal float Min;
    internal float Max;
    internal string Fmt;
    internal string[] Vals;
    internal string[] Disp;
}

internal static class NocturneSearchIndex
{
    private static readonly List<SearchCard> _cards = new List<SearchCard>();
    private static readonly Dictionary<int, Dictionary<string, SearchCard>> _byTab = new Dictionary<int, Dictionary<string, SearchCard>>();
    private static readonly Dictionary<string, SearchFeat> _feats = new Dictionary<string, SearchFeat>();
    private static bool _loaded;
    private static bool _ru;
    private static int _revision;

    internal static int Revision
    {
        get
        {
            Load();
            return _revision;
        }
    }

    internal static Dictionary<string, SearchFeat>.ValueCollection Feats
    {
        get
        {
            Load();
            return _feats.Values;
        }
    }

    internal static SearchFeat Find(string key)
    {
        Load();
        return _feats.TryGetValue(key, out SearchFeat f) ? f : null;
    }

    internal static void Note(int tab, int grp, string title)
    {
        Load();
        SeedCard(tab, grp, title);
    }

    internal static void SeedCard(int tab, int grp, string title)
    {
        if (string.IsNullOrEmpty(title))
            return;
        if (!_byTab.TryGetValue(tab, out Dictionary<string, SearchCard> titles))
        {
            titles = new Dictionary<string, SearchCard>();
            _byTab[tab] = titles;
        }
        if (titles.TryGetValue(title, out SearchCard card))
        {
            if (card.Grp == grp)
                return;
            card.Grp = grp;
        }
        else
        {
            card = new SearchCard { Tab = tab, Grp = grp, Title = title };
            titles[title] = card;
            _cards.Add(card);
        }
        _revision++;
    }

    internal static void NoteFeat(string key, int kind, string label, float min, float max, string fmt, string[] vals, string[] disp)
    {
        Load();
        SeedFeat(key, kind, label, min, max, fmt, vals, disp);
    }

    internal static void SeedFeat(string key, int kind, string label, float min, float max, string fmt, string[] vals, string[] disp)
    {
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(label))
            return;
        if (_feats.TryGetValue(key, out SearchFeat f)
            && f.Kind == kind && f.Label == label && f.Fmt == fmt
            && f.Min == min && f.Max == max
            && Same(f.Vals, vals) && Same(f.Disp, disp))
            return;

        _feats[key] = new SearchFeat
        {
            Key = key,
            Kind = kind,
            Label = label,
            Min = min,
            Max = max,
            Fmt = fmt,
            Vals = vals != null ? (string[])vals.Clone() : null,
            Disp = disp != null ? (string[])disp.Clone() : null,
        };
        _revision++;
    }

    internal static void Collect(string q, List<SearchCard> into)
    {
        Load();
        if (string.IsNullOrEmpty(q))
            return;
        for (int i = 0; i < _cards.Count; i++)
            if (_cards[i].Title.IndexOf(q, System.StringComparison.OrdinalIgnoreCase) >= 0)
                into.Add(_cards[i]);
    }

    private static void Load()
    {
        bool ru = NocturneText.IsRussian;
        if (_loaded && ru == _ru)
            return;

        _loaded = true;
        _ru = ru;
        _cards.Clear();
        _byTab.Clear();
        _feats.Clear();
        SearchCatalog.Load(ru);
        _revision++;
    }

    private static bool Same(string[] a, string[] b)
    {
        if (ReferenceEquals(a, b))
            return true;
        if (a == null || b == null || a.Length != b.Length)
            return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i])
                return false;
        return true;
    }
}
