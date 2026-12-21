using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using InnerNet;
using UnityEngine;

namespace Nocturne;

internal static class RegionPing
{
    internal struct Row
    {
        internal IRegionInfo Region;
        internal string Name;
        internal int Ms;
        internal bool Current;
    }

    private static readonly HttpClient Http = Make();
    private static Row[] _rows = new Row[0];
    private static bool _busy;
    private static float _at;

    internal static Row[] Rows => _rows;

    private static HttpClient Make()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
        http.DefaultRequestHeaders.Add("User-Agent", "NocturneMenu");
        return http;
    }

    internal static void Sync()
    {
        ServerManager sm = ServerManager.Instance;

        if (sm == null)
            return;

        IRegionInfo[] regions = sm.AvailableRegions;

        if (regions == null || regions.Length == 0)
            return;

        if (Changed(regions))
            _rows = Build(regions);

        IRegionInfo current = sm.CurrentRegion;

        for (int i = 0; i < _rows.Length; i++)
            _rows[i].Current = ReferenceEquals(_rows[i].Region, current);
    }

    private static bool Changed(IRegionInfo[] regions)
    {
        if (_rows.Length != regions.Length)
            return true;

        for (int i = 0; i < regions.Length; i++)
        {
            if (!ReferenceEquals(_rows[i].Region, regions[i]))
                return true;
        }

        return false;
    }

    private static Row[] Build(IRegionInfo[] regions)
    {
        Row[] rows = new Row[regions.Length];

        for (int i = 0; i < regions.Length; i++)
        {
            rows[i].Region = regions[i];
            rows[i].Name = RegionName(regions[i]);
            rows[i].Ms = Known(rows[i].Name);
        }

        return rows;
    }

    private static int Known(string name)
    {
        for (int i = 0; i < _rows.Length; i++)
        {
            if (_rows[i].Name == name)
                return _rows[i].Ms;
        }

        return -1;
    }

    private static string RegionName(IRegionInfo region)
    {
        if (region == null)
            return "?";

        string name = region.Name;
        return string.IsNullOrEmpty(name) ? region.TranslateName.ToString() : name;
    }

    internal static string Label(Row row)
    {
        string ms = row.Ms < 0 ? "—" : row.Ms + " ms";
        return row.Name + "   " + ms;
    }

    internal static string Status()
    {
        if (_busy && Time.unscaledTime - _at > 20f)
            _busy = false;

        if (_busy)
            return NocturneText.T("Проверяю регионы…", "Pinging regions…");

        int best = -1;
        string name = null;

        for (int i = 0; i < _rows.Length; i++)
        {
            if (_rows[i].Ms < 0)
                continue;

            if (best >= 0 && _rows[i].Ms >= best)
                continue;

            best = _rows[i].Ms;
            name = _rows[i].Name;
        }

        if (best < 0)
            return NocturneText.T("Нажми ПИНГ — покажу задержку до каждого региона.", "Press PING to measure every region.");

        return NocturneText.T("Лучший: ", "Best: ") + name + " · " + best + " ms";
    }

    internal static void Run()
    {
        if (_busy)
            return;

        Sync();

        Row[] rows = _rows;

        if (rows.Length == 0)
            return;

        _at = Time.unscaledTime;
        _busy = true;
        Task.Run(() => Work(rows));
    }

    private static void Work(Row[] rows)
    {
        int[] ms = new int[rows.Length];
        Task[] tasks = new Task[rows.Length];

        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            tasks[i] = Task.Run(() => ms[index] = Measure(rows[index].Region));
        }

        Task.WaitAll(tasks);
        MainThread.Post(() => Apply(rows, ms));
    }

    private static void Apply(Row[] rows, int[] ms)
    {
        for (int i = 0; i < _rows.Length && i < rows.Length; i++)
        {
            if (!ReferenceEquals(_rows[i].Region, rows[i].Region))
                continue;

            _rows[i].Ms = ms[i];
        }

        _busy = false;
    }

    private static int Measure(IRegionInfo region)
    {
        string url = Url(region);

        if (url == null)
            return -1;

        using (HttpResponseMessage warm = Result(Http.GetAsync(url)))
        {
            if (warm == null)
                return -1;
        }

        int best = -1;

        for (int i = 0; i < 2; i++)
        {
            Stopwatch sw = Stopwatch.StartNew();

            using (HttpResponseMessage res = Result(Http.GetAsync(url)))
            {
                if (res == null)
                    return best;

                sw.Stop();
            }

            int ms = (int)sw.ElapsedMilliseconds;

            if (best < 0 || ms < best)
                best = ms;
        }

        return best;
    }

    private static HttpResponseMessage Result(Task<HttpResponseMessage> task)
    {
        Task done = Task.WhenAny(task, Task.Delay(5000)).GetAwaiter().GetResult();

        if (done != task)
            return null;

        if (task.Status != TaskStatus.RanToCompletion)
        {
            _ = task.Exception;
            return null;
        }

        return task.Result;
    }

    private static string Url(IRegionInfo region)
    {
        string ping = region == null ? null : region.PingServer;

        if (string.IsNullOrEmpty(ping))
            return null;

        return ping.Contains("://") ? ping : "https://" + ping;
    }

    internal static void Select(IRegionInfo region)
    {
        ServerManager sm = ServerManager.Instance;

        if (sm == null || region == null)
            return;

        AmongUsClient au = AmongUsClient.Instance;

        if (au != null && (au.isConnecting || Utils.InRoom))
        {
            NocturneToast.Push(NocturneText.T("Регионы", "Regions"), NocturneText.T("Сначала выйди из лобби.", "Leave the lobby first."), 2.5f, NocturneNotifyKind.Warning);
            return;
        }

        sm.SetRegion(region);
        sm.SaveServers();
        Sync();

        NocturneToast.Push(NocturneText.T("Регионы", "Regions"), NocturneText.T("Регион: ", "Region: ") + RegionName(region), 2f, NocturneNotifyKind.Info);
    }
}