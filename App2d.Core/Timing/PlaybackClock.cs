using App2d.Core.Validation;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App2d.Core.Timing;

/// <summary>What a finite playback clock does on reaching its end. Duration is one trip for PingPong.</summary>
[JsonConverter(typeof(PlaybackEndModeJsonConverter))]
public enum PlaybackEndMode
{
    Hold,
    Loop,
    PingPong
}

/// <summary>Which end of a finite timeline the first trip starts from.</summary>
[JsonConverter(typeof(PlaybackDirectionJsonConverter))]
public enum PlaybackDirection
{
    Forward,
    Reverse
}

public sealed class PlaybackEndModeJsonConverter() : JsonStringEnumConverter<PlaybackEndMode>(JsonNamingPolicy.KebabCaseLower, allowIntegerValues: false);
public sealed class PlaybackDirectionJsonConverter() : JsonStringEnumConverter<PlaybackDirection>(JsonNamingPolicy.KebabCaseLower, allowIntegerValues: false);

/// <summary>
/// A source-independent playhead driven by supplied delta time. An endless clock has no duration;
/// finite clocks hold their last sample, wrap, or reverse at the end. This owns time, not animation data or events.
/// </summary>
public sealed class PlaybackClock
{
    private double _elapsedSeconds;
    private double _speed = 1;
    private bool _seekedToEnd;

    public PlaybackClock(double? durationSeconds = null, PlaybackEndMode endMode = PlaybackEndMode.Hold,
        PlaybackDirection travelDirection = PlaybackDirection.Forward) =>
        Configure(durationSeconds, endMode, travelDirection);

    public double? DurationSeconds { get; private set; }
    public PlaybackEndMode EndMode { get; private set; }
    public PlaybackDirection TravelDirection { get; private set; }
    public bool IsPlaying { get; private set; }
    public bool IsComplete { get; private set; }

    /// <summary>Time advanced since the last seek or reset, including completed loops.</summary>
    public double ElapsedSeconds => _elapsedSeconds;

    /// <summary>Time within the current trip; this is the time to sample a clip.</summary>
    public double TimeSeconds
    {
        get
        {
            if (DurationSeconds is not { } duration)
            {
                return _elapsedSeconds;
            }

            if (_seekedToEnd)
            {
                return TravelDirection == PlaybackDirection.Forward ? duration : 0;
            }

            return SampleTime(_elapsedSeconds, duration, EndMode, TravelDirection);
        }
    }

    /// <summary>Pure playhead mapping for seeking and sampling; does not advance a clock or dispatch events.</summary>
    public static double SampleTime(double seconds, double duration, PlaybackEndMode mode,
        PlaybackDirection direction = PlaybackDirection.Forward)
    {
        Ensure.NonNegative(seconds);
        Ensure.Positive(duration);
        var forward = IsForward(direction);
        return mode switch
        {
            PlaybackEndMode.Hold => forward
                ? Math.Min(seconds, duration)
                : duration - Math.Min(seconds, duration),
            PlaybackEndMode.Loop => forward
                ? seconds % duration
                : duration - seconds % duration,
            PlaybackEndMode.PingPong => (Math.Floor(seconds / duration) % 2 == 0) == forward
                ? seconds % duration
                : duration - seconds % duration,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
    }

    /// <summary>Instantaneous playhead rate d(SampleTime)/d(seconds): +1 advancing, -1 reversing, or 0 once Hold has completed.</summary>
    public static int SampleRate(double seconds, double duration, PlaybackEndMode mode,
        PlaybackDirection direction = PlaybackDirection.Forward)
    {
        Ensure.NonNegative(seconds);
        Ensure.Positive(duration);
        var forward = IsForward(direction);
        return mode switch
        {
            PlaybackEndMode.Hold => seconds >= duration ? 0 : (forward ? 1 : -1),
            PlaybackEndMode.Loop => forward ? 1 : -1,
            PlaybackEndMode.PingPong => (Math.Floor(seconds / duration) % 2 == 0) == forward ? 1 : -1,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
    }

    private static bool IsForward(PlaybackDirection direction) => direction switch
    {
        PlaybackDirection.Forward => true,
        PlaybackDirection.Reverse => false,
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };

    private static bool IsForwardLeg(double seconds, double duration, PlaybackDirection direction) =>
        (Math.Floor(seconds / duration) % 2 == 0) == IsForward(direction);

    /// <summary>Completed loops, or completed round trips for PingPong.</summary>
    public long Cycles
    {
        get
        {
            if (DurationSeconds is not { } duration || EndMode == PlaybackEndMode.Hold || _seekedToEnd)
            {
                return 0;
            }

            var cycles = Math.Floor(_elapsedSeconds / duration / (EndMode == PlaybackEndMode.PingPong ? 2 : 1));
            return cycles >= long.MaxValue ? long.MaxValue : (long)cycles;
        }
    }

    /// <summary>Direction along the trip. A ping pong clock reverses at the far end.</summary>
    public int Direction
    {
        get
        {
            if (DurationSeconds is not { } duration)
            {
                return 1;
            }

            if (EndMode == PlaybackEndMode.PingPong)
            {
                return IsForwardLeg(_elapsedSeconds, duration, TravelDirection) ? 1 : -1;
            }

            return TravelDirection == PlaybackDirection.Forward ? 1 : -1;
        }
    }

    public double Speed
    {
        get => _speed;
        set
        {
            Ensure.NonNegative(value);
            _speed = value;
        }
    }

    /// <summary>Changes the timeline while keeping the current sampled time and play state.</summary>
    public void Configure(double? durationSeconds, PlaybackEndMode endMode,
        PlaybackDirection travelDirection = PlaybackDirection.Forward)
    {
        if (durationSeconds is { } duration)
        {
            Ensure.Positive(duration);
        }

        Ensure.EnumIsDefined(endMode, nameof(endMode));
        Ensure.EnumIsDefined(travelDirection, nameof(travelDirection));

        if (durationSeconds is null && (endMode != PlaybackEndMode.Hold || travelDirection != PlaybackDirection.Forward))
        {
            throw new ArgumentException("Loop, ping pong, and reverse playback require a finite duration.", nameof(endMode));
        }

        if (DurationSeconds == durationSeconds && EndMode == endMode && TravelDirection == travelDirection)
        {
            return;
        }

        var hadTimeline = DurationSeconds is not null || _elapsedSeconds > 0;
        var time = TimeSeconds;
        DurationSeconds = durationSeconds;
        EndMode = endMode;
        TravelDirection = travelDirection;
        if (!hadTimeline)
        {
            _elapsedSeconds = 0;
            _seekedToEnd = false;
        }
        else if (durationSeconds is { } limit)
        {
            var clamped = Math.Clamp(time, 0, limit);
            _elapsedSeconds = travelDirection == PlaybackDirection.Forward ? clamped : limit - clamped;
            _seekedToEnd = _elapsedSeconds >= limit;
        }
        else
        {
            _elapsedSeconds = time;
            _seekedToEnd = false;
        }
        IsComplete = endMode == PlaybackEndMode.Hold && durationSeconds is { } end && _elapsedSeconds >= end;
        if (IsComplete)
        {
            IsPlaying = false;
        }
    }

    public void Play()
    {
        if (!IsComplete)
        {
            IsPlaying = true;
        }
    }
    public void Pause() => IsPlaying = false;
    public void Restart()
    {
        Stop();
        Play();
    }

    /// <summary>Stops playback. Keeping the position allows a later Play to resume from it.</summary>
    public void Stop(bool resetToStart = true)
    {
        IsPlaying = false;
        IsComplete = false;
        if (resetToStart)
        {
            _elapsedSeconds = 0;
            _seekedToEnd = false;
        }
    }

    /// <summary>Seeks within the first trip and discards completed cycles. The exact end remains sampleable.</summary>
    public void Seek(double seconds)
    {
        Ensure.NonNegative(seconds);
        _elapsedSeconds = DurationSeconds is { } duration ? Math.Min(seconds, duration) : seconds;
        _seekedToEnd = DurationSeconds is { } end && seconds >= end;
        IsComplete = false;
    }

    public void Advance(double deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        if (!IsPlaying || deltaSeconds == 0 || Speed == 0)
        {
            return;
        }

        _elapsedSeconds = Ensure.Finite(_elapsedSeconds + deltaSeconds * Speed, nameof(deltaSeconds));
        _seekedToEnd = false;
        if (EndMode == PlaybackEndMode.Hold && DurationSeconds is { } duration && _elapsedSeconds >= duration)
        {
            _elapsedSeconds = duration;
            IsPlaying = false;
            IsComplete = true;
        }
    }
}
