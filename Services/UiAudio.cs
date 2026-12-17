using System.Diagnostics;

namespace SptLauncher.Services;

internal sealed class UiAudio(IEnumerable<string> clips, string directory, Func<IUiAudioOutput>? createOutput = null) : IDisposable
{
    private readonly HashSet<string> _names = new(clips.Where(n => n.Length > 0), StringComparer.Ordinal);
    private readonly object _gate = new();
    private readonly Dictionary<string, long> _nextAllowed = new(StringComparer.Ordinal);
    private readonly record struct Cue(string Name, bool Hover, long At);
    private readonly Queue<Cue> _hovers = new(HoverCapacity);
    private Cue? _click;
    private bool HasPending => _click != null || _hovers.Count > 0;
    private Thread? _worker;
    private bool _disposed, _reset, _volumeChanged;
    private bool _warm;
    private long _nextWarm;
    private int _volume;
    private long _retryAt;
    private const int MaxAgeMs = 120;
    private const int HoverCapacity = 8;
    private const int IdleMs = 15000;

    internal void Prepare()
    {
        lock (_gate)
        {
            if (_disposed || _worker != null || _volume == 0 || !OperatingSystem.IsWindows()) return;
            _worker = new Thread(Run) { IsBackground = true, Name = "Echo UI effects" };
            _worker.Start();
        }
    }

    // Opening a sleeping endpoint can take longer than the sound itself.
    // Use real pointer activity to wake it before the first button press.
    internal void Warm()
    {
        lock (_gate)
        {
            long now = Environment.TickCount64;
            if (_disposed || _volume == 0 || _worker == null || now < _nextWarm || now < _retryAt) return;
            _nextWarm = now + IdleMs / 2;
            _warm = true;
            Monitor.Pulse(_gate);
        }
    }

    internal void Play(string name, bool hover, bool warning = false)
    {
        lock (_gate)
        {
            long now = Environment.TickCount64;
            if (_disposed || _volume == 0 || !_names.Contains(name) || now < _retryAt) return;
            if (hover)
            {
                // The pointer handler already emits one event per visit.
                // Different controls can share a clip and still play independently.
                if (_hovers.Count == HoverCapacity) _hovers.Dequeue();
                _hovers.Enqueue(new(name, true, now));
            }
            else
            {
                long allowed = _nextAllowed.GetValueOrDefault(name);
                _nextAllowed[name] = now + (warning ? 1200 : 55);
                if (now < allowed) return;
                _click = new(name, false, now);
            }
            Prepare();
            Monitor.Pulse(_gate);
        }
    }

    internal void SetVolume(int volume)
    {
        lock (_gate)
        {
            volume = Math.Clamp(volume, 0, 100);
            if (_disposed || _volume == volume) return;
            _volume = volume;
            _volumeChanged = true;
            if (volume == 0)
            {
                _reset = true;
                _warm = false;
                _nextWarm = 0;
                ClearPending();
                _nextAllowed.Clear();
            }
            Monitor.Pulse(_gate);
        }
    }

    private void ClearPending()
    {
        _click = null;
        _hovers.Clear();
    }

    private void Run()
    {
        var bank = new Dictionary<string, float[]>(StringComparer.Ordinal);
        foreach (var name in _names)
        {
            lock (_gate) if (_disposed) return;
            try
            {
                string file = Path.Combine(directory, name);
                if (!File.Exists(file)) continue;
                var samples = UiSoundClip.Read(file);
                if (samples.Length > 0) bank.Add(name, samples);
            }
            catch (Exception ex) { Trace.WriteLine($"Echo sound {name}: {ex.Message}"); }
        }

        // Decoding never opens a device. Wait for user interaction.
        IUiAudioOutput? output = null;
        void CloseDevice()
        {
            try { output?.Dispose(); }
            catch (Exception ex) { Trace.WriteLine($"Echo sound close: {ex.Message}"); }
            output = null;
        }

        long closeAt = 0;
        try
        {
            while (true)
            {
                bool reset, warm, volumeChanged;
                int volume;
                lock (_gate)
                {
                    while (!_disposed && !_reset && !_warm && !_volumeChanged && !HasPending)
                    {
                        if (output == null) Monitor.Wait(_gate);
                        else
                        {
                            long left = closeAt - Environment.TickCount64;
                            if (left <= 0) break;
                            Monitor.Wait(_gate, (int)left);
                        }
                    }
                    if (_disposed) return;
                    warm = _warm && bank.Count != 0;
                    reset = _reset || (!warm && Environment.TickCount64 >= closeAt && !HasPending);
                    volumeChanged = _volumeChanged;
                    _warm = _reset = _volumeChanged = false;
                    volume = _volume;
                    if (_click is {} p && (!bank.ContainsKey(p.Name) ||
                        Environment.TickCount64 - p.At > MaxAgeMs)) _click = null;
                    while (_hovers.TryPeek(out var hover) && (!bank.ContainsKey(hover.Name) ||
                        Environment.TickCount64 - hover.At > MaxAgeMs)) _hovers.Dequeue();
                    if (!warm && !HasPending && output == null) continue;
                }

                try
                {
                    if (reset) CloseDevice();
                    if (volume == 0) continue;
                    bool opened = output == null;
                    if (output == null)
                    {
                        lock (_gate) if (_disposed || _reset || (!warm && !HasPending)) continue;
                        output = createOutput?.Invoke() ?? new UiAudioOutput();
                        closeAt = Environment.TickCount64 + IdleMs;
                    }
                    if (warm) closeAt = Environment.TickCount64 + IdleMs;

                    // Give clicks priority without dropping recent hover events.
                    Cue? cue;
                    lock (_gate)
                    {
                        if (_disposed || _reset || _volume == 0) continue;
                        volume = _volume;
                        cue = _click;
                        _click = null;
                        if (cue == null && _hovers.TryDequeue(out var hover)) cue = hover;
                        volumeChanged = _volumeChanged || volumeChanged;
                        _volumeChanged = false;
                    }
                    if (volumeChanged || opened) output!.SetVolume(volume);
                    if (cue is {} request && Environment.TickCount64 - request.At <= MaxAgeMs &&
                        bank.TryGetValue(request.Name, out var samples) && output!.TryPlay(samples, request.Hover))
                        closeAt = Environment.TickCount64 + IdleMs;
                }
                catch (Exception ex)
                {
                    Trace.WriteLine($"Echo sound output: {ex.Message}");
                    CloseDevice();
                    lock (_gate)
                    {
                        _retryAt = Environment.TickCount64 + 1000;
                        ClearPending();
                    }
                }
            }
        }
        finally { CloseDevice(); }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            ClearPending();
            Monitor.Pulse(_gate);
        }
        _worker?.Join(250);
    }
}
