using System.Media;

namespace RoboPath.UI;

/// <summary>
/// Generates and plays subtle, soft in-memory PCM chimes for robot events
/// (paint, wall/boundary crash, goal reached). Muted by default.
/// </summary>
internal static class SoundCues
{
    private const int SampleRate = 22050;

    private static readonly Lazy<byte[]> PaintWav = new(() => BuildChime(new[] { (784.0, 0.045, 0.14), (1046.5, 0.055, 0.12) }));
    private static readonly Lazy<byte[]> CrashWav = new(() => BuildSweep(180.0, 95.0, 0.18, 0.22));
    private static readonly Lazy<byte[]> GoalWav = new(() => BuildChime(new[] { (523.25, 0.075, 0.15), (659.25, 0.075, 0.15), (783.99, 0.085, 0.16), (1046.5, 0.14, 0.15) }));

    public static bool Enabled { get; set; }

    public static void PlayPaint() => PlayBytes(PaintWav);
    public static void PlayCrash() => PlayBytes(CrashWav);
    public static void PlayGoal() => PlayBytes(GoalWav);

    private static void PlayBytes(Lazy<byte[]> wavFactory)
    {
        if (!Enabled) return;
        try
        {
            var data = wavFactory.Value;
            // Play asynchronously on a thread-pool task so UI animation stays silky smooth
            _ = Task.Run(() =>
            {
                try
                {
                    using var ms = new MemoryStream(data, writable: false);
                    using var player = new SoundPlayer(ms);
                    player.PlaySync();
                }
                catch
                {
                    // Ignore audio device errors
                }
            });
        }
        catch
        {
            // Ignore in headless/no-audio environments
        }
    }

    private static byte[] BuildChime((double Freq, double Seconds, double Gain)[] notes)
    {
        int totalSamples = notes.Sum(n => (int)(SampleRate * n.Seconds));
        var pcm = new short[totalSamples];
        int offset = 0;

        foreach (var (freq, seconds, gain) in notes)
        {
            int count = (int)(SampleRate * seconds);
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)SampleRate;
                double attack = Math.Min(1.0, i / 120.0);
                double decay = Math.Exp(-4.2 * i / Math.Max(1, count));
                double sample = Math.Sin(2.0 * Math.PI * freq * t) * gain * attack * decay;
                pcm[offset + i] = (short)Math.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue);
            }
            offset += count;
        }

        return EncodeWav(pcm);
    }

    private static byte[] BuildSweep(double startFreq, double endFreq, double seconds, double gain)
    {
        int count = (int)(SampleRate * seconds);
        var pcm = new short[count];
        double phase = 0.0;

        for (int i = 0; i < count; i++)
        {
            double frac = i / (double)Math.Max(1, count);
            double freq = startFreq + (endFreq - startFreq) * frac;
            phase += 2.0 * Math.PI * freq / SampleRate;

            double attack = Math.Min(1.0, i / 90.0);
            double decay = Math.Exp(-3.0 * frac);
            double raw = (Math.Sin(phase) + 0.3 * Math.Sin(phase * 2.0)) * 0.77;
            double sample = raw * gain * attack * decay;
            pcm[i] = (short)Math.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue);
        }

        return EncodeWav(pcm);
    }

    private static byte[] EncodeWav(short[] pcm)
    {
        int dataLen = pcm.Length * 2;
        using var ms = new MemoryStream(44 + dataLen);
        using var bw = new BinaryWriter(ms);

        bw.Write("RIFF"u8);
        bw.Write(36 + dataLen);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);                // PCM chunk size
        bw.Write((short)1);          // PCM format
        bw.Write((short)1);          // mono
        bw.Write(SampleRate);
        bw.Write(SampleRate * 2);    // byte rate
        bw.Write((short)2);          // block align
        bw.Write((short)16);         // bits per sample
        bw.Write("data"u8);
        bw.Write(dataLen);

        foreach (short s in pcm)
        {
            bw.Write(s);
        }

        return ms.ToArray();
    }
}
