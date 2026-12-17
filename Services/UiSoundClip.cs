using System.Buffers.Binary;
using NAudio.Wave;

namespace SptLauncher.Services;

internal static class UiSoundClip
{
    internal const int SampleRate = 48000;

    internal static float[] Read(string path)
    {
        using var reader = new WaveFileReader(path);
        var format = reader.WaveFormat;
        if (format.Encoding != WaveFormatEncoding.Pcm || format.BitsPerSample != 16 ||
            format.Channels is < 1 or > 2 || format.SampleRate is < 8000 or > 96000 ||
            reader.Length <= 0 || reader.Length > 8L * format.AverageBytesPerSecond ||
            reader.Length % format.BlockAlign != 0)
            throw new InvalidDataException("Expected short mono or stereo 16-bit PCM.");

        var raw = new byte[(int)reader.Length];
        reader.ReadExactly(raw);
        int frames = raw.Length / format.BlockAlign;
        var samples = new float[raw.Length / 2];
        float peak = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float sample = BinaryPrimitives.ReadInt16LittleEndian(raw.AsSpan(i * 2, 2)) / 32768f;
            samples[i] = sample;
            peak = Math.Max(peak, Math.Abs(sample));
        }
        if (peak == 0) return [];

        // Keep the attack and remove the delay before it. Use the active portion
        // of the sample for the level so longer fades do not inflate the gain.
        float onsetThreshold = Math.Min(peak, Math.Max(.0005f, peak * .018f));
        int firstSample = Array.FindIndex(samples, x => Math.Abs(x) >= onsetThreshold);
        int start = Math.Max(0, firstSample / format.Channels - format.SampleRate / 500);
        float activeThreshold = peak * .10f;
        double squareSum = 0;
        int active = 0;
        for (int i = start * format.Channels; i < samples.Length; i++)
        {
            if (Math.Abs(samples[i]) < activeThreshold) continue;
            squareSum += samples[i] * samples[i];
            active++;
        }
        float gain = (float)(.155 / Math.Sqrt(squareSum / active));
        gain = Math.Clamp(gain, .05f, 10f);

        double ratio = (double)format.SampleRate / SampleRate;
        int outputFrames = (int)Math.Ceiling((frames - start) / ratio);
        var output = new float[outputFrames * 2];
        for (int frame = 0; frame < outputFrames; frame++)
        {
            double position = Math.Min(start + frame * ratio, frames - 1);
            int previous = (int)position;
            int next = Math.Min(previous + 1, frames - 1);
            float mix = (float)(position - previous);
            float envelope = Math.Min(1, frame / 48f) * Math.Min(1, (outputFrames - 1 - frame) / 120f);
            for (int ch = 0; ch < 2; ch++)
            {
                int input = Math.Min(ch, format.Channels - 1);
                float from = samples[previous * format.Channels + input];
                float to = samples[next * format.Channels + input];
                float scaled = (from + (to - from) * mix) * envelope * gain;
                // Leave headroom for four independent voices at maximum volume.
                float above = Math.Max(0, Math.Abs(scaled) - .29f);
                output[frame * 2 + ch] = above == 0 ? scaled :
                    MathF.CopySign(.29f + .10f * above / (.10f + above), scaled);
            }
        }
        return output;
    }
}

