using Vortice.Multimedia;
using Vortice.XAudio2;

namespace SptLauncher.Services;

internal interface IUiAudioOutput : IDisposable
{
    void SetVolume(int percent);
    bool TryPlay(float[] samples, bool hover);
}

// All native objects belong to the audio worker. XAudio2 consumes complete
// non-looping buffers even if the launcher or the managed GC is paused.
internal sealed class UiAudioOutput : IUiAudioOutput
{
    private readonly IXAudio2 _engine = XAudio2.XAudio2Create(registerCallback: false);
    private readonly IXAudio2MasteringVoice? _master;
    private readonly List<IXAudio2SourceVoice> _clickVoices = new(4);
    private readonly List<IXAudio2SourceVoice> _hoverVoices = new(8);
    private readonly Dictionary<float[], AudioBuffer> _buffers = new();
    private readonly WaveFormat _format = WaveFormat.CreateIeeeFloatWaveFormat(UiSoundClip.SampleRate, 2);

    internal UiAudioOutput()
    {
        try { _master = _engine.CreateMasteringVoice(); }
        catch { _engine.Dispose(); throw; }
    }

    public void SetVolume(int percent) =>
        _master!.SetVolume(.50f * MathF.Pow(Math.Clamp(percent, 0, 100) / 100f, 1.4f)).CheckError();

    public bool TryPlay(float[] samples, bool hover)
    {
        // Hover effects can overlap freely within their pool. Clicks always
        // have their own channels. Never queue extra clips behind an active voice.
        var voices = hover ? _hoverVoices : _clickVoices;
        int limit = hover ? 8 : 4;
        var voice = voices.Find(v => v.StateNoSamplesPlayed.BuffersQueued == 0);
        if (voice == null)
        {
            if (voices.Count >= limit) return false;
            voice = _engine.CreateSourceVoice(_format, enableCallbackEvents: false);
            voices.Add(voice);
            voice.Start().CheckError();
        }
        if (!_buffers.TryGetValue(samples, out var buffer))
        {
            buffer = AudioBuffer.Create(samples, BufferFlags.EndOfStream);
            buffer.LoopCount = 0;
            _buffers.Add(samples, buffer);
        }
        if (hover)
        {
            // Keep a single hover audible. Attenuate the group only when
            // several samples overlap, leaving headroom for all four clicks.
            var active = voices.Where(v => v == voice || v.StateNoSamplesPlayed.BuffersQueued != 0).ToArray();
            float gain = Math.Min(.40f, 1.10f / active.Length);
            foreach (var channel in active) channel.SetVolume(gain).CheckError();
        }
        voice.SubmitSourceBuffer(buffer, null).CheckError();
        return true;
    }

    public void Dispose()
    {
        _engine.StopEngine();
        foreach (var voice in _hoverVoices.Concat(_clickVoices))
        {
            voice.DestroyVoice();
            voice.Dispose();
        }
        _master!.DestroyVoice();
        _master.Dispose();
        _engine.Dispose();
        // Only free the PCM after every native reader has been destroyed.
        foreach (var buffer in _buffers.Values) buffer.Dispose();
    }
}
