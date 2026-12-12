using System.Runtime.InteropServices;

namespace App2d.Animation;

/// <summary>Recent animation samples used by hitstop to hold weapon poses across clip transitions.</summary>
public sealed class HeroFrameHistory
{
    private readonly List<(double Time, CharacterFrame Frame)> _frames = [];
    public void Clear() => _frames.Clear();

    public void Record(double time, CharacterFrame frame)
    {
        // A new authoritative sample can replace frames extrapolated since the previous tick.
        while (_frames.Count > 0 && _frames[^1].Time >= time)
        {
            _frames.RemoveAt(_frames.Count - 1);
        }

        _frames.Add((time, frame));
        while (_frames.Count > 2 && _frames[1].Time < time - 1)
        {
            _frames.RemoveAt(0);
        }
    }

    public CharacterFrame Sample(double time)
    {
        ReadOnlySpan<(double Time, CharacterFrame Frame)> frames = CollectionsMarshal.AsSpan(_frames);
        if (frames.IsEmpty)
        {
            throw new InvalidOperationException("No animation frames recorded.");
        }

        if (time <= frames[0].Time)
        {
            return frames[0].Frame;
        }

        for (var i = 1; i < frames.Length; i++)
        {
            ref readonly var nextFrame = ref frames[i];
            if (nextFrame.Time < time)
            {
                continue;
            }

            if (nextFrame.Time == time)
            {
                return nextFrame.Frame;
            }

            ref readonly var previous = ref frames[i - 1];
            if (previous.Frame.Key != nextFrame.Frame.Key || previous.Frame.Seconds > nextFrame.Frame.Seconds)
            {
                return previous.Frame;
            }

            var t = Interval.InverseLerp(previous.Time, nextFrame.Time, time);
            var overlay = previous.Frame.Overlay;
            if (overlay is { } under && nextFrame.Frame.Overlay is { } next && under.Clip == next.Clip && next.Seconds >= under.Seconds)
            {
                overlay = under with
                {
                    Seconds = Interval.Lerp(under.Seconds, next.Seconds, t)
                };
            }

            return previous.Frame with
            {
                Seconds = Interval.Lerp(previous.Frame.Seconds, nextFrame.Frame.Seconds, t),
                Overlay = overlay
            };
        }
        return frames[^1].Frame;
    }
}
