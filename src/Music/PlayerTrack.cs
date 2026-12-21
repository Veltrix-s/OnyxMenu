using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NVorbis;

namespace Nocturne;

internal sealed class PlayerTrack
{
    private const int Lead = 3;

    private static readonly List<float[]> Spare = new List<float[]>();

    internal float[] Samples;
    internal int Channels;
    internal int Frequency;
    internal int Total;
    internal volatile int Ready;
    internal volatile bool Started;
    internal volatile bool Done;
    internal volatile bool Cancelled;
    internal volatile bool Finished;
    internal volatile bool Pinned;
    internal volatile string Error;
    internal volatile PlayerLoud Loud;
    internal readonly string FilePath;
    internal float Gain = 1f;
    internal int Key;
    internal string Info = string.Empty;
    internal bool Retired;
    internal bool FinalLoudApplied;
    internal float ReleaseAt;

    internal bool Failed => Error != null;

    private PlayerTrack(string path) => FilePath = path;

    internal static PlayerTrack Begin(string path, int rate, Action<PlayerTrack, bool> measure)
    {
        var t = new PlayerTrack(path);
        new Thread(() => t.Run(rate, measure))
        {
            IsBackground = true,
            Priority = ThreadPriority.BelowNormal,
            Name = "Nocturne decode",
        }.Start();
        return t;
    }

    internal void Give()
    {
        float[] a = Samples;
        Samples = null;
        Loud = null;
        if (a == null)
            return;
        lock (Spare)
        {
            Spare.Add(a);
            if (Spare.Count > 2)
                Spare.RemoveAt(0);
        }
    }

    private void Run(int rate, Action<PlayerTrack, bool> measure)
    {
        string path = FilePath;
        try
        {
            if (Cancelled)
                return;
            using IDisposable source = path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) ? new VorbisReader(path)
                : path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ? new Mp3FileReader(path) : new WaveFileReader(path);
            ISampleProvider provider;
            double seconds;
            int srcRate;
            if (source is VorbisReader v)
            {
                provider = new VorbisProvider(v);
                seconds = v.TotalTime.TotalSeconds;
                srcRate = v.SampleRate;
                Channels = v.Channels;
            }
            else
            {
                var w = (WaveStream)source;
                provider = w.ToSampleProvider();
                seconds = w.TotalTime.TotalSeconds;
                srcRate = w.WaveFormat.SampleRate;
                Channels = w.WaveFormat.Channels;
            }
            if (seconds > 720)
            {
                Error = "Track too long (max 12 min)";
                return;
            }
            if (!double.IsFinite(seconds) || seconds <= 0 || Channels < 1 || Channels > 8 || srcRate <= 0 || rate <= 0)
            {
                Error = "Empty or invalid track";
                return;
            }
            if (srcRate != rate)
                provider = new WdlResamplingSampleProvider(provider, rate);

            Frequency = rate;
            Total = (int)Math.Ceiling(seconds * rate);
            int limit = (Total + Total / 50 + 8192) * Channels;
            Samples = Rent(limit);

            int at = 0;
            int step = Channels * rate / 10;
            var chunk = new float[step];
            while (!Cancelled)
            {
                int got = provider.Read(chunk, 0, Math.Min(step, limit - at));
                if (got <= 0)
                    break;
                Array.Copy(chunk, 0, Samples, at, got);
                at += got;
                Ready = at / Channels;
                if (!Started && Ready >= rate * Lead)
                {
                    measure?.Invoke(this, false);
                    Started = true;
                }
            }
            if (Cancelled)
                return;
            if (Ready == 0)
            {
                Error = "Track contains no samples";
                return;
            }
            Done = true;
            measure?.Invoke(this, true);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (!Cancelled)
                Error = ex.Message;
        }
        finally
        {
            Started = true;
            Finished = true;
        }
    }

    private static float[] Rent(int length)
    {
        length = (length + 65535) & ~65535;
        lock (Spare)
        {
            int best = -1;
            for (int i = 0; i < Spare.Count; i++)
            {
                int n = Spare[i].Length;
                if (n >= length && n <= length + length / 2 && (best < 0 || n < Spare[best].Length))
                    best = i;
            }
            if (best >= 0)
            {
                float[] a = Spare[best];
                Spare.RemoveAt(best);
                return a;
            }
        }
        return GC.AllocateUninitializedArray<float>(length);
    }

    private sealed class VorbisProvider : ISampleProvider
    {
        private readonly VorbisReader _reader;

        public WaveFormat WaveFormat
        {
            get;
        }

        public VorbisProvider(VorbisReader reader)
        {
            _reader = reader;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(reader.SampleRate, reader.Channels);
        }

        public int Read(float[] buffer, int offset, int count) => _reader.ReadSamples(buffer, offset, count);
    }
}
