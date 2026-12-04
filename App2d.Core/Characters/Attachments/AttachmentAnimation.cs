using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Timing;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Core.Characters.Attachments;

public enum AttachmentPlayMode
{
    Once,
    Hold,
    Loop,
    PingPong
}

/// <summary>Samples one named piece. A null result hides it, and a modifier can read the current base piece.</summary>
public readonly record struct AttachmentTrack(string Piece, Func<Attachment?, float, Attachment?> Sample,
    Func<Attachment?, Attachment?, float, Attachment?>? Interpolate = null)
{
    public static AttachmentTrack Replace(string piece, Attachment? value) => new(piece, (_, _) => value);

    public static AttachmentTrack Frames(string piece, AnimationClip2D<Attachment> frames) =>
        new(piece, (_, time) => frames[frames.GetFrameIndexAtTime(time)]);

    public static AttachmentTrack ScaleEllipse(string piece, Track<Vector2f> scale) => new(piece, (basis, time) =>
    {
        if (basis is not MountedShape { Shape: Ellipse2D ellipse } shape) return basis;
        var factor = scale.Sample(time);
        return Vector2f.DistanceSquared(factor, Vector2f.One) <= 1e-12f
            ? shape
            : shape with { Shape = ellipse with { Radii = ellipse.Radii * factor } };
    });
}

/// <summary>A timed set of tracks on one worn item. Every track owns a different piece.</summary>
public sealed class AttachmentAnimation
{
    public AttachmentAnimation(float duration, ImmutableArray<AttachmentTrack> tracks, AttachmentPlayMode mode = AttachmentPlayMode.Once)
    {
        Duration = Ensure.Positive(duration);
        Tracks = tracks;
        Mode = mode;
        if (tracks.Select(track => track.Piece).Distinct().Count() != tracks.Length)
            throw new ArgumentException("An attachment clip needs unique piece names.", nameof(tracks));
    }

    public float Duration { get; }
    public ImmutableArray<AttachmentTrack> Tracks { get; }
    public AttachmentPlayMode Mode { get; }

    internal float Time(double elapsed, AttachmentPlayMode mode) => (float)PlaybackClock.SampleTime(elapsed, Duration, mode switch
    {
        AttachmentPlayMode.Once or AttachmentPlayMode.Hold => PlaybackEndMode.Hold,
        AttachmentPlayMode.Loop => PlaybackEndMode.Loop,
        AttachmentPlayMode.PingPong => PlaybackEndMode.PingPong,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    });
}

/// <summary>A set of visible pieces and an optional ambient clip synchronized to the character clock.</summary>
public sealed record AttachmentState(ImmutableArray<Attachment> Pieces, AttachmentAnimation? Ambient = null);

/// <summary>The animation data shared by every wearer of an item.</summary>
public sealed record AnimatedAttachment(string Default, ImmutableDictionary<string, AttachmentState> States,
    ImmutableDictionary<string, AttachmentAnimation> Clips)
{
    public bool HasState(string state) => state.Length == 0 || States.ContainsKey(state);

    public ImmutableArray<Attachment> Sample(string? state, double seconds) => Visible(SamplePieces(state, seconds));

    internal ImmutableArray<Attachment> SamplePieces(string? state, double seconds)
    {
        if (state is { Length: 0 }) return [];
        var shown = state is not null && States.TryGetValue(state, out var selected) ? selected : States[Default];
        if (shown.Ambient is not { } ambient) return shown.Pieces;

        var pieces = shown.Pieces;
        var time = ambient.Time(seconds, ambient.Mode);
        foreach (var track in ambient.Tracks)
        {
            var index = Find(pieces, track.Piece);
            pieces = Set(pieces, index, track.Sample(index < 0 ? null : pieces[index], time));
        }
        return pieces;
    }

    internal static int Find(ImmutableArray<Attachment> pieces, string name)
    {
        for (var i = 0; i < pieces.Length; i++)
        {
            if (pieces[i].Name == name) return i;
        }
        return -1;
    }

    internal static ImmutableArray<Attachment> Set(ImmutableArray<Attachment> pieces, int index, Attachment? value)
    {
        if (index < 0) return value is null ? pieces : pieces.Add(value);
        if (value is null) return pieces.RemoveAt(index);
        return ReferenceEquals(value, pieces[index]) ? pieces : pieces.SetItem(index, value);
    }

    internal static ImmutableArray<Attachment> Visible(ImmutableArray<Attachment> pieces) =>
        pieces.RemoveAll(static piece => piece is MountedShape { Shape: Ellipse2D ellipse } && (ellipse.Radii.X <= 0 || ellipse.Radii.Y <= 0));
}
