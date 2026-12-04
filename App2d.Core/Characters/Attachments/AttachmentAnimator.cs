using App2d.Core.Geometry.Shapes;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Core.Characters.Attachments;

/// <summary>Per-character playback for worn items. Sampling publishes immutable pieces on the character pose.</summary>
public sealed class AttachmentAnimator(Character character)
{
    private readonly Dictionary<string, Dictionary<string, Playing>> _playing = [];
    private CharacterPose? _pose;

    /// <summary>
    /// Starts a named clip on a particular worn item, or on every item that defines it.
    /// An interrupted track blends from the geometry currently on screen.
    /// </summary>
    public bool PlayAnimation(string name, string? slot = null, AttachmentPlayMode? mode = null, float blendSeconds = .08f)
    {
        Ensure.NonNegative(blendSeconds);
        if (mode is { } supplied && !Enum.IsDefined(supplied)) throw new ArgumentOutOfRangeException(nameof(mode));
        var started = false;
        var seconds = _pose?.Clock ?? 0;
        foreach (var item in character.Worn)
        {
            if ((slot is not null && item.Name != slot) || item.Animation is not { } animation || !animation.Clips.TryGetValue(name, out var clip)) continue;
            var shown = _pose?.AttachmentPieces.TryGetValue(item.Name, out var pieces) == true
                ? pieces
                : animation.SamplePieces(_pose?.AttachmentStates.GetValueOrDefault(item.Name), seconds);
            if (!_playing.TryGetValue(item.Name, out var tracks)) _playing.Add(item.Name, tracks = []);
            foreach (var track in clip.Tracks)
            {
                var index = AnimatedAttachment.Find(shown, track.Piece);
                tracks[track.Piece] = new(clip, track, mode ?? clip.Mode, seconds, blendSeconds, index < 0 ? null : shown[index]);
            }
            started = true;
        }
        return started;
    }

    public void Reset()
    {
        _playing.Clear();
        _pose = null;
    }

    public void StopAnimations(string slot) => _playing.Remove(slot);

    public CharacterPose Sample(CharacterPose pose)
    {
        var drawn = ImmutableDictionary<string, ImmutableArray<Attachment>>.Empty;
        if (_playing.Count == 0) return _pose = pose.AttachmentPieces.IsEmpty ? pose : pose.WithAttachmentPieces(drawn);

        foreach (var item in character.Worn)
        {
            if (item.Animation is not { } animation || !_playing.TryGetValue(item.Name, out var tracks)) continue;
            foreach (var (name, playing) in tracks)
            {
                if (playing.Finished(pose.Clock)) tracks.Remove(name);
            }
            if (tracks.Count == 0)
            {
                _playing.Remove(item.Name);
                continue;
            }

            var state = pose.AttachmentStates.GetValueOrDefault(item.Name);
            if (state is { Length: 0 }) continue;
            var pieces = animation.SamplePieces(state, pose.Clock);
            foreach (var (name, playing) in tracks)
            {
                var index = AnimatedAttachment.Find(pieces, name);
                var piece = index < 0 ? null : pieces[index];
                pieces = AnimatedAttachment.Set(pieces, index, playing.Sample(piece, pose.Clock));
            }
            drawn = drawn.Add(item.Name, pieces);
        }
        return _pose = pose.WithAttachmentPieces(drawn);
    }

    private readonly record struct Playing(AttachmentAnimation Clip, AttachmentTrack Track, AttachmentPlayMode Mode,
        double Start, float BlendSeconds, Attachment? From)
    {
        public bool Finished(double seconds) => Mode == AttachmentPlayMode.Once && seconds - Start >= (double)Clip.Duration + BlendSeconds;

        public Attachment? Sample(Attachment? basis, double seconds)
        {
            var elapsed = Math.Max(0, seconds - Start);
            var target = Track.Sample(basis, Clip.Time(elapsed, Mode));
            if (BlendSeconds == 0) return target;
            if (Mode == AttachmentPlayMode.Once && elapsed > Clip.Duration)
            {
                var end = Blend(From, target, Math.Min(1, Clip.Duration / BlendSeconds), Track.Interpolate);
                return Blend(end, basis, (float)((elapsed - Clip.Duration) / BlendSeconds), Track.Interpolate);
            }
            return Blend(From, target, (float)Math.Min(1, elapsed / BlendSeconds), Track.Interpolate);
        }
    }

    private static Attachment? Blend(Attachment? from, Attachment? to, float amount,
        Func<Attachment?, Attachment?, float, Attachment?>? interpolate)
    {
        if (amount <= 0 || ReferenceEquals(from, to)) return from;
        if (amount >= 1) return to;
        if (interpolate is not null) return interpolate(from, to, amount);
        switch (from, to)
        {
            case (MountedShape { Shape: Ellipse2D a } first, MountedShape { Shape: Ellipse2D b } second) when first.Mount == second.Mount:
                var shape = amount < .5f ? first : second;
                return shape with { Shape = Ellipse2D.Lerp(a, b, amount), Layer = float.Lerp(first.Layer, second.Layer, amount) };
            case (MountedPath first, MountedPath second) when first.Mount == second.Mount && first.Points.Length == second.Points.Length:
                var points = ImmutableArray.CreateBuilder<Vector2f>(first.Points.Length);
                for (var i = 0; i < first.Points.Length; i++) points.Add(Vector2f.Lerp(first.Points[i], second.Points[i], amount));
                var path = amount < .5f ? first : second;
                return path with { Points = points.MoveToImmutable(), Layer = float.Lerp(first.Layer, second.Layer, amount) };
            default:
                return amount < .5f ? from : to;
        }
    }
}
