using App2d.Core.Validation;

namespace App2d.Core.Animation;

/// <summary>
/// One playing track over a live base value. A clip may replace the base or sample relative to it.
/// Starting from the last displayed value lets an interrupted transition continue smoothly.
/// </summary>
public sealed class AnimationLayer<T>
{
    private readonly ClipPlayback _playback;
    private readonly double _start;
    private readonly bool _hasFrom;
    private readonly T _from = default!;
    private readonly Func<T, float, T> _sample;
    private readonly Interpolator<T, float> _interpolation;
    private (double Start, double Duration, T From)? _stop;

    /// <summary>Blends the two values sampled this frame, so the underlying animation keeps moving during a transition.</summary>
    public AnimationLayer(ClipPlayback playback, double start, Func<T, float, T> sample, Interpolator<T, float> interpolation)
    {
        Ensure.Positive(playback.Duration);
        Ensure.NotNull(sample);
        Ensure.ThrowIf(!interpolation.IsInitialized, "A layer needs a blend rule.", nameof(interpolation));
        _playback = playback;
        _start = Ensure.Finite(start);
        _sample = sample;
        _interpolation = interpolation;
    }

    /// <summary>Blends in from a snapshot of an interrupted layer, then releases to the live base.</summary>
    public AnimationLayer(ClipPlayback playback, double start, T from, Func<T, float, T> sample, Interpolator<T, float> interpolation)
        : this(playback, start, sample, interpolation)
    {
        _from = from;
        _hasFrom = true;
    }

    public bool IsFinished(double now) => _stop is { } stop
        ? now - stop.Start >= stop.Duration
        : _playback.IsReleased(now - _start);

    /// <summary>Interrupts the layer and releases the displayed value to the live base over the given time.</summary>
    public void Stop(double now, T displayed, float fadeSeconds = 0)
    {
        Ensure.Finite(now);
        Ensure.NonNegative(fadeSeconds);
        if (IsFinished(now)) return;
        var duration = (double)fadeSeconds;
        if (_stop is { } stop && duration >= stop.Duration - (now - stop.Start)) return;
        if (_playback.ReleaseStart is { } release)
            duration = Math.Min(duration, release + _playback.FadeOutSeconds - (now - _start));
        _stop = (now, duration, displayed);
    }

    /// <summary>Samples at an absolute clock time. Each call receives the base as it looks at that time.</summary>
    public T Sample(T basis, double now)
    {
        if (IsFinished(now)) return basis;
        if (_stop is { } stop) return Blend(stop.From, basis, ClipPlayback.FadeProgress(now - stop.Start, stop.Duration));

        var elapsed = Math.Max(0, now - _start);
        var target = _sample(basis, (float)_playback.TimeAt(elapsed));
        if (!_hasFrom) return Blend(basis, target, _playback.WeightAt(elapsed));

        // A short clip may start releasing before its entry blend has reached the target.
        var entryTime = Math.Min(elapsed, _playback.ReleaseStart ?? elapsed);
        var shown = Blend(_from, target, _playback.EntryProgress(entryTime));
        return Blend(shown, basis, _playback.ReleaseProgress(elapsed));
    }

    private T Blend(T from, T to, float amount)
    {
        if (amount <= 0) return from;
        if (amount >= 1) return to;
        if (!typeof(T).IsValueType && ReferenceEquals(from, to)) return from;
        return _interpolation.Evaluate(from, to, amount);
    }
}
