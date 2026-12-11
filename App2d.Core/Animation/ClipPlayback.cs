using App2d.Core.Timing;
using App2d.Core.Validation;

namespace App2d.Core.Animation;

/// <summary>Maps elapsed seconds to a clip time and its influence over the underlying animation.</summary>
public readonly record struct ClipPlayback
{
    /// <param name="duration">Seconds for one trip through the clip.</param>
    /// <param name="endMode">How the playhead samples after that trip.</param>
    /// <param name="fadeInSeconds">Time to blend into the clip.</param>
    /// <param name="releaseStart">Elapsed seconds when the clip starts yielding to the base. Null keeps the layer active.</param>
    /// <param name="fadeOutSeconds">Time from the start of release until the layer is finished.</param>
    public ClipPlayback(float duration, PlaybackEndMode endMode, float fadeInSeconds = 0, double? releaseStart = null, float fadeOutSeconds = 0)
    {
        Duration = Ensure.Positive(duration);
        Ensure.EnumIsDefined(endMode);
        EndMode = endMode;
        FadeInSeconds = Ensure.NonNegative(fadeInSeconds);
        ReleaseStart = releaseStart is { } start ? Ensure.Finite(start) : null;
        FadeOutSeconds = Ensure.NonNegative(fadeOutSeconds);
    }

    public float Duration { get; }
    public PlaybackEndMode EndMode { get; }
    public float FadeInSeconds { get; }
    public double? ReleaseStart { get; }
    public float FadeOutSeconds { get; }

    public double TimeAt(double elapsed) => PlaybackClock.SampleTime(elapsed, Duration, EndMode);

    public bool IsReleased(double elapsed) => ReleaseStart is { } start && elapsed >= start + FadeOutSeconds;

    internal static float FadeProgress(double elapsed, double duration)
    {
        if (elapsed < 0) return 0f;
        return duration == 0 ? 1f : (float)Math.Min(1, elapsed / duration);
    }

    internal float ReleaseProgress(double elapsed) =>
        ReleaseStart is { } start ? FadeProgress(elapsed - start, FadeOutSeconds) : 0f;

    internal float EntryProgress(double elapsed) => FadeInSeconds == 0 ? 1f : FadeProgress(elapsed, FadeInSeconds);

    /// <summary>The weight of a clip over a live base. When fades overlap, the lower of the two ramps sets the weight.</summary>
    public float WeightAt(double elapsed) => Math.Min(EntryProgress(elapsed), 1f - ReleaseProgress(elapsed));
}
