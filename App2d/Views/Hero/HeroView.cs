using App2d.Core;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Cast.Skeletons;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;
using App2d.Views.Combat;

namespace App2d.Views.Hero;

/// <summary>
/// Draws the player as its character. It watches the player's state; <see cref="HeroDirector"/> picks the clip,
/// <see cref="PlantedLimbs"/> keeps planted feet planted while the body moves, and <see cref="Wardrobe"/> decides what
/// is worn and where the sword and bow are. The figure is scaled so its resting height matches the player's collider.
/// </summary>
public sealed class HeroView : IDisposable
{
    private readonly Scene2D _scene;
    private readonly CharacterVisual2D _visual;
    private readonly PlantedLimbs _planted = new();
    private readonly PoseTransition _transition;
    // One pose, sampled into again every frame.
    private readonly CharacterPose _pose;
    private bool _posed;
    private readonly HeroFrameHistory _history = new();
    private readonly HeroHitstop _hitstop = new(Hitstop.Curve);
    private readonly HeroAttachmentReactions _reactions = new();
    private readonly AttachmentAnimator _attachments;
    private readonly BladeSwoosh _swoosh = new();
    private readonly Dictionary<SkeletonClip2D, bool> _backhands = [];
    /// <summary>The swoosh sits just behind the blade so the sword always draws over it.</summary>
    private const float SwooshLayerOffset = .01f;
    /// <summary>Where the blade starts, along the sword from the grip.</summary>
    private const float GuardAlongBlade = .07f;
    private readonly float _halfHeight, _worldUnitsPerModelUnit;
    private PlayerState _state;
    private double _clock, _stateClock = double.NaN, _transitionClock = double.NaN;
    private string _drawnKey = "";
    private SkeletonClip2D? _drawnOverlay;
    private bool _enabled = true;
    public bool Enabled
    {
        get => _enabled; set
        {
            _enabled = value;
            _visual.IsVisible = value && Visible();
        }
    }

    public HeroView(Scene2D scene, HeroMoves moves, Traversal traversal)
    {
        _scene = scene;
        _transition = new(moves.Hero.Skeleton);
        _attachments = new(moves.Hero);
        _pose = CharacterPose.Rest(moves.Hero.Skeleton);
        _halfHeight = traversal.PlayerColliderSize.Y / 2;
        _worldUnitsPerModelUnit = traversal.PlayerColliderSize.Y / moves.Hero.Height;
        Director = new(moves, _worldUnitsPerModelUnit)
        {
            HardLandingSpeed = traversal.HardLandingSpeed
        };
        _visual = new()
        {
            Swoosh = _swoosh,
            Scale = _worldUnitsPerModelUnit,
            Extent = Rect2f.Create(new(-5, -3), new(5, 7))
        };
        scene.Add(_visual, DrawLayers.Hero);
        Wardrobe = new(moves);
    }

    public HeroDirector Director { get; }
    /// <summary>The hero as last drawn, or null before the first frame. It is the same pose every frame, sampled again in place.</summary>
    public CharacterPose? Pose => _posed ? _pose : null;
    internal Wardrobe Wardrobe { get; }

    public void PresentContact(CombatDamage damage, EntityId2D playerId, long tick) => _hitstop.Present(damage, playerId, tick / 120.0);
    public void ResetContact()
    {
        _hitstop.Reset();
        _history.Clear();
    }
    public void PlayHit()
    {
        _hitstop.Reset();
        Director.PlayHit();
        _reactions.Hit();
        PlayAnimation("wince", PersonFace.Slot);
    }
    public bool PlayAnimation(string name, string? slot = null, AttachmentPlayMode? mode = null, float blendSeconds = .08f) =>
        _attachments.PlayAnimation(name, slot, mode, blendSeconds);

    public void PlayLanding() => _reactions.Land();
    public void PlayCelebrate()
    {
        Director.PlayCelebrate();
        _reactions.Celebrate();
    }
    public void PlayDeath()
    {
        _hitstop.Reset();
        Director.PlayDeath();
        _attachments.StopAnimations(PersonFace.Slot);
    }
    public void Reset()
    {
        ResetContact();
        Director.Reset();
        _planted.Clear();
        _transition.Clear();
        _reactions.Reset();
        _attachments.Reset();
        _swoosh.Reset();
        _drawnKey = "";
        _drawnOverlay = null;
        _stateClock = double.NaN;
        _transitionClock = double.NaN;
        _posed = false;
    }

    public void ApplyState(PlayerState state, long tick, HeroFrame? animationSample = null)
    {
        // Planted feet stand on the ground, so they ride a moving platform instead of staying where it was.
        var elapsed = double.IsNaN(_stateClock) ? 0 : (float)Math.Clamp(tick / 120.0 - _stateClock, 0, .1);
        if (state.IsGrounded && state.GroundVelocity != Vector2f.Zero)
        {
            _planted.Shift(state.GroundVelocity * (float)elapsed / _worldUnitsPerModelUnit);
        }

        _state = state;
        _clock = _stateClock = tick / 120.0;
        Director.ApplyState(state, Feet(state) / _worldUnitsPerModelUnit, _clock);
        Update(animationSample);
    }

    public void Advance(float dt)
    {
        _clock += dt;
        Director.Advance(dt);
        _reactions.Update(_state, dt);
        Update();
    }

    private Vector2f Feet(PlayerState state) => state.Position - new Vector2f(0, _halfHeight);

    private bool Visible() => _state.InvulnerabilitySeconds <= 0 || ((int)(_clock * 20) & 1) == 0 || !_state.IsAlive;

    private void Update(HeroFrame? animationSample = null)
    {
        var s = _state;
        _reactions.Update(s, 0);
        var frame = animationSample ?? Director.Frame();
        PoseTransition? transition = null;
        if (animationSample is null)
        {
            _history.Record(_clock, frame);
            frame = _hitstop.Sample(_history, _clock, frame);
            transition = _transition;
            var dt = double.IsNaN(_transitionClock) ? 0f : (float)Math.Max(0, _clock - _transitionClock);
            _transitionClock = double.IsNaN(_transitionClock) ? _clock : Math.Max(_transitionClock, _clock);
            var overlayClip = frame.Overlay?.Clip;
            // A new clip starts with nothing planted; feet are planted again from its first pose, while the jump eases out.
            if (frame.Key != _drawnKey)
            {
                if (_posed) _transition.Begin(BlendDuration(frame));
                _drawnKey = frame.Key;
                _drawnOverlay = overlayClip;
                _planted.Clear();
            }
            else if (overlayClip != _drawnOverlay)
            {
                if (_posed) _transition.Begin(BlendDuration(frame));
                _drawnOverlay = overlayClip;
            }
            _transition.Advance(dt);
        }
        else if (frame.Key != _drawnKey)
        {
            _drawnKey = frame.Key;
            _drawnOverlay = frame.Overlay?.Clip;
            _planted.Clear();
        }
        var facing = s.Facing < 0 ? -1 : 1;
        var pose = _planted.Sample(_pose, frame.Clip, Math.Max(0, frame.Seconds), frame.Repeat, Feet(s) / _worldUnitsPerModelUnit, facing, frame.Overlay, hold: frame.Planted, transition: transition)
            .SetAttachmentState(PersonFace.Slot, _reactions.State);
        pose.Clock = _clock;
        _attachments.Sample(pose);
        _posed = true;
        var seconds = (float)Math.Min(frame.PropSeconds, frame.PropClip.Duration);
        _visual.Pose = pose;
        Wardrobe.Dress(_visual.Drawn, pose, frame.PropClip, seconds, frame.Gear);
        RecordSwoosh(frame, seconds, pose);
        _visual.Position = Feet(s);
        _visual.IsVisible = _enabled && Visible();
    }

    private static float BlendDuration(HeroFrame frame) => frame.PropClip.Duration <= .3f ? .04f : .085f;

    /// <summary>The held sword's blade, guard to tip, in the character's own space: along the sword's own axis from the hand.</summary>
    private static (Vector3f Guard, Vector3f Tip) Blade(CharacterPose pose, int mount, float reach)
    {
        var hand = pose.MountFrame(mount);
        return (hand.TransformPoint(new(GuardAlongBlade, 0, 0)), hand.TransformPoint(new(reach, 0, 0)));
    }

    /// <summary>
    /// Whether a clip's first swoosh is a backhand: the blade turning round the body the opposite way to a forehand, which
    /// crosses from the far side toward the viewer. Read from the clip, finely sampled over the swoosh; false when it has none.
    /// </summary>
    private bool Backhand(SkeletonClip2D clip, int mount)
    {
        // Measured in a method of its own: its query captures a local, and here that would allocate on every frame of a swing.
        if (!_backhands.TryGetValue(clip, out var known))
        {
            _backhands[clip] = known = MeasureBackhand(clip, mount);
        }

        return known;
    }

    private bool MeasureBackhand(SkeletonClip2D clip, int mount)
    {
        var yaw = 0f;
        if (clip.Marker(ClipMarkers.Swoosh) is { } start)
        {
            var end = clip.Markers.Where(m => m.Name == ClipMarkers.SwooshEnd && m.Time > start).Select(m => (float?)m.Time).FirstOrDefault() ?? clip.Duration;
            Vector3f? last = null;
            for (var time = start; time <= end + 1e-4f; time += 1 / 240f)
            {
                var (guard, tip) = Blade(CharacterPose.Sample(Director.Moves.Skeleton, clip, time), mount, PersonWardrobe.SwordTip.X);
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
