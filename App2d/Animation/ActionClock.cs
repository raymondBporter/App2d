using App2d.Core.Timing;
using App2d.Core.Validation;

namespace App2d.Animation;

/// <summary>One play of a character action. A copy is a snapshot, so presentation can
/// follow gameplay without advancing it or reporting its events a second time.</summary>
internal struct ActionClock
{
    private bool _fresh;
    private bool _includesStart;

    public ActionTiming Timing { get; private set; }
    public CharacterAction? Action => Timing.Action;
    public int Sequence { get; private set; }
    public double Previous { get; private set; }
    public double Elapsed { get; private set; }
    public bool Complete => Action is not null && Elapsed >= Timing.Duration;
    public double ClipTime => Action is null ? 0 : Timing.ClipTime(Elapsed);
    public double PreviousClipTime => Action is null ? 0 : Timing.ClipTime(Previous);

    public void Start(ActionTiming timing)
    {
        Timing = timing;
        Sequence++;
        Previous = Elapsed = 0;
        _fresh = true;
        _includesStart = false;
    }

    public void Stop()
    {
        this = new ActionClock { Sequence = Sequence };
    }

    public void Advance(float dt)
    {
        Ensure.NonNegative(dt);
        Seek(Elapsed + dt);
    }

    public void Seek(double seconds)
    {
        Previous = Elapsed;
        Elapsed = PlaybackClock.SampleTime(seconds, Timing.Duration, PlaybackEndMode.Hold);
        _includesStart = _fresh;
        _fresh = false;
    }

    // Callers always supply authored times. Compare in gameplay seconds so an exact scaled
    // boundary stays inclusive even if converting it back to clip time would round down.
    public bool Crossed(float clipSeconds)
    {
        var at = Timing.Seconds(clipSeconds);
        return (_includesStart ? at >= Previous : at > Previous) && at <= Elapsed;
    }

    public void ActiveHits(List<HitWindow> open)
    {
        open.Clear();
        if (Action is not { } action) return;
        foreach (var hit in action.Hits)
        {
            if (Overlaps(hit.Window)) open.Add(hit);
        }
    }

    public bool Overlaps(ActionWindow window) => Timing.Window(window).Active(Previous, Elapsed);
}
