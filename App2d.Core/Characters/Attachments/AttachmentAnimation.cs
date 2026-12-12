using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Timing;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Core.Characters.Attachments;

/// <summary>Samples one named piece. A null result hides it, and a modifier can read the current base piece.</summary>
/// <param name="Piece">The name of the piece this track controls.</param>
/// <param name="Sample">Produces the piece at a clip time, given its current base piece.</param>
public readonly record struct AttachmentTrack(string Piece, Func<Attachment?, float, Attachment?> Sample)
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
    public AttachmentAnimation(
        float duration,
        ImmutableArray<AttachmentTrack> tracks,
        PlaybackEndMode endMode = PlaybackEndMode.Loop,
        PlaybackDirection direction = PlaybackDirection.Forward)
    {
        Duration = Ensure.Positive(duration);
        Ensure.EnumIsDefined(endMode);
        Ensure.EnumIsDefined(direction);
        Tracks = tracks;
        EndMode = endMode;
        Direction = direction;
        if (tracks.Select(track => track.Piece).Distinct().Count() != tracks.Length)
            throw new ArgumentException("An attachment clip needs unique piece names.", nameof(tracks));
    }

    public float Duration { get; }
    public ImmutableArray<AttachmentTrack> Tracks { get; }
    public PlaybackEndMode EndMode { get; }
    public PlaybackDirection Direction { get; }

    internal float TimeAt(double seconds) => (float)PlaybackClock.SampleTime(Math.Max(0, seconds), Duration, EndMode, Direction);
}

/// <summary>A set of visible pieces and an optional ambient clip synchronized to the character clock.</summary>
public sealed record AttachmentState(ImmutableArray<Attachment> Pieces, AttachmentAnimation? Ambient = null);

/// <summary>The animation data shared by every wearer of an item.</summary>
public sealed record AnimatedAttachment(string Default, ImmutableDictionary<string, AttachmentState> States)
{
    public bool HasState(string state) => state.Length == 0 || States.ContainsKey(state);

    public ImmutableArray<Attachment> Sample(string? state, double seconds) => Attachment.Visible(SamplePieces(state, seconds));

    internal void AppendSample(List<Attachment> drawn, string? state, double seconds)
    {
        if (state is { Length: 0 }) return;
        var shown = state is not null && States.TryGetValue(state, out var selected) ? selected : States[Default];
        if (shown.Ambient is not { } ambient)
        {
            drawn.AddRange(shown.Pieces.AsSpan());
            return;
        }

        var time = ambient.TimeAt(seconds);
        foreach (var piece in shown.Pieces)
        {
            Attachment? current = piece;
            foreach (var track in ambient.Tracks)
            {
                if (track.Piece == piece.Name)
                {
                    current = track.Sample(current, time);
                    break;
                }
            }
            if (current is not null && Attachment.IsVisible(current)) drawn.Add(current);
        }
        foreach (var track in ambient.Tracks)
        {
            if (Find(shown.Pieces, track.Piece) >= 0) continue;
            var added = track.Sample(null, time);
            if (added is not null && Attachment.IsVisible(added)) drawn.Add(added);
        }
    }

    internal ImmutableArray<Attachment> SamplePieces(string? state, double seconds)
    {
        if (state is { Length: 0 }) return [];
        var shown = state is not null && States.TryGetValue(state, out var selected) ? selected : States[Default];
        if (shown.Ambient is not { } ambient) return shown.Pieces;

        var pieces = shown.Pieces;
        var time = ambient.TimeAt(seconds);
        foreach (var track in ambient.Tracks)
        {
            var index = Find(pieces, track.Piece);
            pieces = Set(pieces, index, track.Sample(index < 0 ? null : pieces[index], time));
        }
        return pieces;
    }

    private static int Find(ImmutableArray<Attachment> pieces, string name)
    {
        for (var i = 0; i < pieces.Length; i++)
        {
            if (pieces[i].Name == name) return i;
        }
        return -1;
    }

    private static ImmutableArray<Attachment> Set(ImmutableArray<Attachment> pieces, int index, Attachment? value)
    {
        if (index < 0) return value is null ? pieces : pieces.Add(value);
        if (value is null) return pieces.RemoveAt(index);
        return ReferenceEquals(value, pieces[index]) ? pieces : pieces.SetItem(index, value);
    }
}
