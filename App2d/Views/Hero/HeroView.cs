using App2d.Animation;
using App2d.Core;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Cast.Skeletons;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Simulation.Player;
using App2d.Core.Kinematics;

namespace App2d.Views.Hero;

/// <summary>
/// Dresses the player's current pose and adds facial reactions and blade trails.
/// </summary>
public sealed class HeroView : IDisposable
{
    private readonly Scene2D _scene;
    private readonly CharacterVisual2D _visual;
    private readonly HeroAnimator _animator;
    private readonly HeroAttachmentReactions _reactions = new();
    private readonly BladeSwoosh _swoosh = new();
    private readonly Dictionary<SkeletonClip2D, bool> _backhands = [];
    /// <summary>The swoosh sits just behind the blade so the sword always draws over it.</summary>
    private const float SwooshLayerOffset = .01f;
    /// <summary>Where the blade starts, along the sword from the grip.</summary>
    private const float GuardAlongBlade = .07f;
    private PlayerState _state;
    private double _clock;
    private bool _enabled = true;
    public bool Enabled
    {
        get => _enabled; set
        {
            _enabled = value;
            _visual.IsVisible = value && Visible();
        }
    }

    internal HeroView(Scene2D scene, HeroAnimator animator)
    {
        _scene = scene;
        _animator = animator;
        _visual = new()
        {
            Swoosh = _swoosh,
            Scale = animator.Scale,
            Extent = Rect2f.Create(new(-5, -3), new(5, 7))
        };
        scene.Add(_visual, DrawLayers.Hero);
        Wardrobe = new(animator.Moves);
    }

    /// <summary>The hero as last drawn, or null before the first frame. It is the same pose every frame, sampled again in place.</summary>
    public CharacterPose? Pose => _visual.Pose;
    internal Wardrobe Wardrobe { get; }

    public void PlayHit() => _reactions.Hit();
    public void PlayLanding() => _reactions.Land();
    public void PlayCelebrate() => _reactions.Celebrate();

    public void Reset()
    {
        _reactions.Reset();
        _swoosh.Reset();
        _visual.Pose = null;
    }

    public void ApplyState(PlayerState state)
    {
        _state = state;
        _clock = _animator.Pose.Clock;
        Update(0);
    }

    public void Advance(float dt)
    {
        _clock += dt;
        Update(dt);
    }

    private bool Visible() => _state.InvulnerabilitySeconds <= 0 || ((int)(_clock * 20) & 1) == 0 || !_state.IsAlive;

    private void Update(float dt)
    {
        _reactions.Update(_state, dt);
        var frame = _animator.Frame;
        if (frame.Clip is null)
        {
            _visual.Pose = null;
            return;
        }
        var pose = _animator.Pose.SetAttachmentState(PersonFace.Slot, _reactions.State);
        var seconds = (float)Math.Min(frame.PropSeconds, frame.PropClip.Duration);
        _visual.Pose = pose;
        Wardrobe.Dress(_visual.Drawn, pose, frame.PropClip, seconds, frame.Gear);
        RecordSwoosh(frame, seconds, pose);
        _visual.IsVisible = _enabled && Visible();
    }

    /// <summary>The held sword's blade, guard to tip, in the character's own space: along the sword's own axis from the hand.</summary>
    private static (Vector3f Guard, Vector3f Tip) Blade(CharacterPose pose, MountId mount, float reach)
    {
        var hand = pose.MountFrame(mount);
        return (hand.TransformPoint(new(GuardAlongBlade, 0, 0)), hand.TransformPoint(new(reach, 0, 0)));
    }

    /// <summary>
    /// Whether a clip's first swoosh is a backhand: the blade turning round the body the opposite way to a forehand, which
    /// crosses from the far side toward the viewer. Read from the clip, finely sampled over the swoosh; false when it has none.
    /// </summary>
    private bool Backhand(SkeletonClip2D clip, MountId mount)
    {
        // Measured in a method of its own: its query captures a local, and here that would allocate on every frame of a swing.
        if (!_backhands.TryGetValue(clip, out var known))
        {
            _backhands[clip] = known = MeasureBackhand(clip, mount);
        }

        return known;
    }

    private bool MeasureBackhand(SkeletonClip2D clip, MountId mount)
    {
        var yaw = 0f;
        if (clip.Marker(ClipMarkers.Swoosh) is { } start)
        {
            var end = clip.Markers.Where(m => m.Name == ClipMarkers.SwooshEnd && m.Time > start).Select(m => (float?)m.Time).FirstOrDefault() ?? clip.Duration;
            Vector3f? last = null;
            for (var time = start; time <= end + 1e-4f; time += 1 / 240f)
            {
                var (guard, tip) = Blade(CharacterPose.Sample(_animator.Moves.Skeleton, clip, time), mount, PersonWardrobe.SwordTip.X);
                var direction = Vector3f.Normalize(tip - guard);
                if (last is { } before) yaw += Vector3f.Cross(before, direction).Y;
                last = direction;
            }
        }
        return yaw < 0;
    }

    /// <summary>
    /// Feeds the swoosh the held blade while the clip's swoosh markers say it is swinging. A backhand takes the follow-up
    /// mark and turns the other way round.
    /// </summary>
    private void RecordSwoosh(HeroFrame frame, float seconds, CharacterPose pose)
    {
        var clip = frame.PropClip;
        if (WeaponCatalog.Get(frame.Gear).Style != SwingStyle.Slash || !clip.SwordInHand(seconds))
        {
            _swoosh.Record((float)_clock, default, default, false);
            return;
        }
        var mount = _state.Weapons.Left == frame.Gear ? PersonSkeleton.LeftWeaponHand : PersonSkeleton.SwordHand;
        var backhand = Backhand(clip, mount);
        _swoosh.Sweep = backhand ? 1 : -1;
        _swoosh.Style = backhand ? SwooshStyle.FollowUp : SwooshStyle.Primary;
        var (guard, tip) = Blade(pose, mount, WeaponCatalog.Get(frame.Gear).Tip.X);
        _swoosh.Record((float)_clock, guard, tip, clip.Swooshing(seconds), pose.Posed.MountLayer(mount) + SwooshLayerOffset);
    }

    public void Dispose() => _scene.Remove(_visual);
}
