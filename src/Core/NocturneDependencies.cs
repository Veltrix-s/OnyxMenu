using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Nocturne;

internal static class NocturneDependencies
{
    private static readonly string[] Libs = { "NAudio", "NAudio.Core", "NAudio.WinMM", "NAudio.Wasapi", "NVorbis", "WinRT.Runtime", "NocturneWinRT" };
    private static string _pluginDir;
    private static readonly List<string> _pendingInfo = new List<string>(8);
    private static readonly List<string> _pendingWarn = new List<string>(8);

    internal static void Setup()
    {
        {
            _pluginDir = ResolvePluginDir();
            ExtractAll();
            AppDomain.CurrentDomain.AssemblyResolve += OnResolve;
        }    }

    internal static void FlushLog()
    {
        var log = NocturnePlugin.Logger;
        if (log == null)
            return;
        for (int i = 0; i < _pendingInfo.Count; i++)
            log.LogInfo(_pendingInfo[i]);
        for (int i = 0; i < _pendingWarn.Count; i++)
            log.LogWarning(_pendingWarn[i]);
        _pendingInfo.Clear();
        _pendingWarn.Clear();
    }

    private static string ResolvePluginDir()
    {
        {
            string loc = typeof(NocturneDependencies).Assembly.Location;
            if (!string.IsNullOrEmpty(loc))
            {
                string dir = Path.GetDirectoryName(loc);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    return dir;
            }
        }

        {
            string bepPlugins = BepInEx.Paths.PluginPath;
            if (!string.IsNullOrEmpty(bepPlugins) && Directory.Exists(bepPlugins)) return bepPlugins;
        }

#pragma warning disable SYSLIB0012
        {
            string code = typeof(NocturneDependencies).Assembly.CodeBase;
            if (!string.IsNullOrEmpty(code))
            {
                if (code.StartsWith("file:///", StringComparison.OrdinalIgnoreCase))
                    code = code.Substring(8).Replace('/', Path.DirectorySeparatorChar);
                string dir = Path.GetDirectoryName(code);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    return dir;
            }
        }
#pragma warning restore SYSLIB0012

        return Environment.CurrentDirectory;
    }

    private static void ExtractAll()
    {
        if (string.IsNullOrEmpty(_pluginDir))
        {
            _pendingWarn.Add("NocturneDependencies: plugin directory unresolved, skipping extraction.");
            return;
        }

        Assembly self = typeof(NocturneDependencies).Assembly;
        foreach (string lib in Libs)
        {
            string dest = Path.Combine(_pluginDir, lib + ".dll");
            bool audio = lib.StartsWith("NAudio", StringComparison.Ordinal);
            bool exists = File.Exists(dest);
            if (exists && !audio && new FileInfo(dest).Length > 0)
                continue;

            using Stream stream = self.GetManifestResourceStream($"Nocturne.libs.{lib}.dll");
            if (stream == null)
            {
                _pendingWarn.Add($"Embedded resource Nocturne.libs.{lib}.dll not found.");
                continue;
            }

            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            byte[] bytes = buffer.ToArray();
            if (exists && File.ReadAllBytes(dest).AsSpan().SequenceEqual(bytes))
                continue;

            string temp = dest + ".tmp";
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, dest, true);
            _pendingInfo.Add($"Extracted {lib}.dll to {dest}.");
        }
    }

    private static Assembly OnResolve(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        foreach (string lib in Libs)
        {
            if (!string.Equals(lib, name, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrEmpty(_pluginDir))
            {
                string path = Path.Combine(_pluginDir, lib + ".dll");
                if (File.Exists(path))
                {
                    {
                        return Assembly.LoadFile(path);
                    }
                }
            }
            {
                using Stream stream = typeof(NocturneDependencies).Assembly.GetManifestResourceStream($"Nocturne.libs.{lib}.dll");
                if (stream == null)
                    return null;
                byte[] bytes = new byte[stream.Length];
                _ = stream.Read(bytes, 0, bytes.Length);
                return Assembly.Load(bytes);
            }        }
        return null;
    }
}
