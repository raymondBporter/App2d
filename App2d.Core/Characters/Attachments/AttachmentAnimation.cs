using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Timing;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Core.Characters.Attachments;

/// <summary>Controls sampling and how long a triggered clip overrides its underlying pieces.</summary>
public enum AttachmentPlayMode
{
    /// <summary>Play once, then blend back to the current base piece and release the override.</summary>
    Once,
    /// <summary>Keep applying the final sample until the track is stopped or replaced.</summary>
    Hold,
    Loop,
    PingPong
}

/// <summary>Samples one named piece. A null result hides it, and a modifier can read the current base piece.</summary>
/// <param name="Piece">The name of the piece this track controls.</param>
/// <param name="Sample">Produces the piece at a clip time, given its current base piece.</param>
/// <param name="Interpolate">The rule for blending into and out of the track. Defaults to <see cref="Attachment.DefaultBlend"/>.</param>
public readonly record struct AttachmentTrack(string Piece, Func<Attachment?, float, Attachment?> Sample,
    Interpolator<Attachment?, float>? Interpolate = null)
{
    public static AttachmentTrack Replace(string piece, Attachment? value) => new(piece, (_, _) => value);

    public static AttachmentTrack Frames(string piece, AnimationClip2D<Attachment> frames) =>
        new(piece, (_, time) => frames[frames.GetFrameIndexAtTime(time)]);

    /// <summary>Modifies a matching mounted shape relative to the geometry supplied by the current state.</summary>
    public static AttachmentTrack ModifyShape<TShape>(string piece, Func<TShape, float, TShape> sample) where TShape : Shape2D =>
        new(piece, (basis, time) =>
        {
            if (basis is not MountedShape { Shape: TShape shape } mounted) return basis;
            var result = sample(shape, time);
            return ReferenceEquals(result, shape) ? mounted : mounted with { Shape = result };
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
        Playback = CreatePlayback(mode, 0);
        if (tracks.Select(track => track.Piece).Distinct().Count() != tracks.Length)
            throw new ArgumentException("An attachment clip needs unique piece names.", nameof(tracks));
    }

    public float Duration { get; }
    public ImmutableArray<AttachmentTrack> Tracks { get; }
    public AttachmentPlayMode Mode { get; }

    internal ClipPlayback Playback { get; }

    internal ClipPlayback CreatePlayback(AttachmentPlayMode mode, float blendSeconds)
    {
        var endMode = mode switch
        {
            AttachmentPlayMode.Once or AttachmentPlayMode.Hold => PlaybackEndMode.Hold,
            AttachmentPlayMode.Loop => PlaybackEndMode.Loop,
            AttachmentPlayMode.PingPong => PlaybackEndMode.PingPong,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        return mode == AttachmentPlayMode.Once
            ? new(Duration, endMode, blendSeconds, releaseStart: Duration, fadeOutSeconds: blendSeconds)
            : new(Duration, endMode, blendSeconds);
    }
}

/// <summary>A set of visible pieces and an optional ambient clip synchronized to the character clock.</summary>
public sealed record AttachmentState(ImmutableArray<Attachment> Pieces, AttachmentAnimation? Ambient = null);

/// <summary>The animation data shared by every wearer of an item.</summary>
public sealed record AnimatedAttachment(string Default, ImmutableDictionary<string, AttachmentState> States,
    ImmutableDictionary<string, AttachmentAnimation> Clips)
{
    public bool HasState(string state) => state.Length == 0 || States.ContainsKey(state);

    public ImmutableArray<Attachment> Sample(string? state, double seconds) => Attachment.Visible(SamplePieces(state, seconds));

    internal ImmutableArray<Attachment> SamplePieces(string? state, double seconds)
    {
        if (state is { Length: 0 }) return [];
        var shown = state is not null && States.TryGetValue(state, out var selected) ? selected : States[Default];
        if (shown.Ambient is not { } ambient) return shown.Pieces;

        var pieces = shown.Pieces;
        var time = (float)ambient.Playback.TimeAt(seconds);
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

    internal static Attachment? FindPiece(ImmutableArray<Attachment> pieces, string name)
    {
        var index = Find(pieces, name);
        return index < 0 ? null : pieces[index];
    }

    internal static ImmutableArray<Attachment> Set(ImmutableArray<Attachment> pieces, int index, Attachment? value)
    {
        if (index < 0) return value is null ? pieces : pieces.Add(value);
        if (value is null) return pieces.RemoveAt(index);
        return ReferenceEquals(value, pieces[index]) ? pieces : pieces.SetItem(index, value);
    }
}
