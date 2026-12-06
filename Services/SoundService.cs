using System.IO;
using System.Media;

namespace WinSnow.Services;

public static class SoundService
{
    private static readonly byte[] JingleBellsWav = BuildJingleBellsWav();
    private static readonly byte[] PresentBlastWav = BuildPresentBlastWav();

    public static void PlayJingleBells(bool enabled)
    {
        if (!enabled) return;
        PlayAsync(JingleBellsWav);
    }

    public static void PlayPresentBlast(bool enabled)
    {
        if (!enabled) return;
        PlayAsync(PresentBlastWav);
    }

    private static void PlayAsync(byte[] wavBytes)
    {
        Task.Run(() =>
        {
            try
            {
                using var ms = new MemoryStream(wavBytes, writable: false);
                using var player = new SoundPlayer(ms);
                player.PlaySync();
            }
            catch
            {
                // Ignore audio device errors
            }
        });
    }

    private static byte[] BuildJingleBellsWav()
    {
        // Notes: E5, E5, E5 | E5, E5, E5 | E5, G5, C5, D5, E5
        (double freq, double dur)[] notes =
        [
            (659.25, 0.16), (659.25, 0.16), (659.25, 0.30),
            (659.25, 0.16), (659.25, 0.16), (659.25, 0.30),
            (659.25, 0.16), (783.99, 0.16), (523.25, 0.22), (587.33, 0.12), (659.25, 0.40)
        ];

        const int sampleRate = 22050;
        double totalSec = notes.Sum(n => n.dur) + 0.15;
        int totalSamples = (int)(totalSec * sampleRate);
        var samples = new short[totalSamples];

        int offset = 0;
        var rng = new Random(42);
        foreach (var (freq, dur) in notes)
        {
            int count = (int)(dur * sampleRate);
            for (int i = 0; i < count && offset + i < totalSamples; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-t * 8.5) * Math.Min(1.0, t / 0.008);
                // Bell-like overtone + subtle sleigh-bell shimmer
                double wave = Math.Sin(2 * Math.PI * freq * t) * 0.55
                            + Math.Sin(2 * Math.PI * freq * 2.0 * t) * 0.22
                            + Math.Sin(2 * Math.PI * freq * 3.0 * t) * 0.10
                            + (rng.NextDouble() - 0.5) * 0.05 * Math.Exp(-t * 24.0);
                samples[offset + i] = (short)Math.Clamp(wave * env * 9500, short.MinValue, short.MaxValue);
            }
            offset += count;
        }

        return EncodePcm16Wav(samples, sampleRate);
    }

    private static byte[] BuildPresentBlastWav()
    {
        const int sampleRate = 22050;
        int totalSamples = (int)(0.35 * sampleRate);
        var samples = new short[totalSamples];
        var rng = new Random(7);

        for (int i = 0; i < totalSamples; i++)
        {
            double t = (double)i / sampleRate;
            double popEnv = Math.Exp(-t * 16.0);
            double bass = Math.Sin(2 * Math.PI * (180.0 * Math.Exp(-t * 8.0) + 50.0) * t) * 0.65;
            double snowBurst = (rng.NextDouble() * 2.0 - 1.0) * 0.45 * Math.Exp(-t * 11.0);
            double sparkle = Math.Sin(2 * Math.PI * 1320.0 * t) * 0.20 * Math.Exp(-t * 14.0);
            samples[i] = (short)Math.Clamp((bass + snowBurst + sparkle) * popEnv * 11000, short.MinValue, short.MaxValue);
        }

        return EncodePcm16Wav(samples, sampleRate);
    }

    private static byte[] EncodePcm16Wav(short[] samples, int sampleRate)
    {
        using var ms = new MemoryStream(44 + samples.Length * 2);
        using var bw = new BinaryWriter(ms);

        bw.Write("RIFF"u8);
        bw.Write(36 + samples.Length * 2);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);
        bw.Write((short)1); // PCM
        bw.Write((short)1); // Mono
        bw.Write(sampleRate);
        bw.Write(sampleRate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write("data"u8);
        bw.Write(samples.Length * 2);

        for (int i = 0; i < samples.Length; i++)
            bw.Write(samples[i]);

        return ms.ToArray();
    }
}
