using App2d.Core.Animation;
using App2d.Core.Validation;

namespace App2d.Core.Characters.Attachments;

/// <summary>Per-character playback for worn items. Sampling publishes the pieces it has changed on the character pose.</summary>
public sealed class AttachmentAnimator(Character character)
{
    private readonly Dictionary<string, Dictionary<string, AnimationLayer<Attachment?>>> _playing = [];
    private CharacterPose? _pose;

    /// <summary>
    /// Starts a named clip on a particular worn item, or on every item that defines it.
    /// An interrupted track blends from the geometry currently on screen.
    /// </summary>
    public bool PlayAnimation(string name, string? slot = null, AttachmentPlayMode? mode = null, float blendSeconds = .08f)
    {
        Ensure.NonNegative(blendSeconds);
        if (mode is { } supplied) Ensure.EnumIsDefined(supplied, nameof(mode));
        var started = false;
        var seconds = _pose?.Clock ?? 0;
        foreach (var item in character.Worn)
        {
            if ((slot is not null && item.Name != slot) || item.Animation is not { } animation || !animation.Clips.TryGetValue(name, out var clip)) continue;
            var shown = _pose is not null && _pose.TryGetAttachmentPieces(item.Name, out var pieces)
                ? pieces
                : animation.SamplePieces(_pose?.AttachmentState(item.Name), seconds);
            var playback = clip.CreatePlayback(mode ?? clip.Mode, blendSeconds);
            if (!_playing.TryGetValue(item.Name, out var tracks)) _playing.Add(item.Name, tracks = []);
            foreach (var track in clip.Tracks)
            {
                tracks[track.Piece] = new(playback, seconds, AnimatedAttachment.FindPiece(shown, track.Piece),
                    track.Sample, track.Interpolate ?? Attachment.DefaultBlend);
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

    /// <summary>Releases this slot's tracks immediately or fades its displayed pieces back to the underlying state.</summary>
    public void StopAnimations(string slot, float fadeSeconds = 0)
    {
        Ensure.NonNegative(fadeSeconds);
        if (fadeSeconds == 0 || _pose is null || !_pose.TryGetAttachmentPieces(slot, out var shown))
        {
            _playing.Remove(slot);
            return;
        }

        if (!_playing.TryGetValue(slot, out var tracks)) return;
        foreach (var (name, playing) in tracks)
            playing.Stop(_pose.Clock, AnimatedAttachment.FindPiece(shown, name), fadeSeconds);
    }

    /// <summary>Publishes on the pose, in place, the pieces of every worn item a clip is playing on, at the pose's clock.</summary>
    public CharacterPose Sample(CharacterPose pose)
    {
        _pose = pose;
        pose.ClearAttachmentPieces();
        if (_playing.Count == 0) return pose;

        foreach (var item in character.Worn)
        {
            if (item.Animation is not { } animation || !_playing.TryGetValue(item.Name, out var tracks)) continue;
            foreach (var (name, playing) in tracks)
            {
                if (playing.IsFinished(pose.Clock)) tracks.Remove(name);
            }
            if (tracks.Count == 0)
            {
                _playing.Remove(item.Name);
                continue;
            }

            var state = pose.AttachmentState(item.Name);
            if (state is { Length: 0 }) continue;
            var pieces = animation.SamplePieces(state, pose.Clock);
            foreach (var (name, playing) in tracks)
            {
                var index = AnimatedAttachment.Find(pieces, name);
                var piece = index < 0 ? null : pieces[index];
                pieces = AnimatedAttachment.Set(pieces, index, playing.Sample(piece, pose.Clock));
            }
            pose.SetAttachmentPieces(item.Name, pieces);
        }
        return pose;
    }
}
