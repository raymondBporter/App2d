using App2d.Animation;
using App2d.Core;
using App2d.Core.Animation;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Weapons;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using App2d.Views.Combat;

namespace App2d.Views.Hero;

/// <summary>
/// Dresses the player's current pose and adds facial reactions and blade trails.
/// </summary>
public sealed class HeroView : IDisposable
{
    private readonly Scene2D _scene;
    private readonly CharacterVisual2D _visual;
    /// <summary>What of a rider is drawn behind the mount: the far leg and whatever is worn on it.</summary>
    private readonly CharacterVisual2D _farSide;
    /// <summary>The ghost sheet rendered in place of the hero while dead in ghost mode.</summary>
    private readonly CharacterVisual2D _ghostVisual;
    private readonly CharacterPose _ghostPose = CharacterPose.Rest(GhostRig.Skeleton);
    private readonly BladeSwoosh _swoosh = new();
    private readonly Dictionary<SkeletonClip2D, bool> _backhands = [];
    /// <summary>The swoosh sits just behind the blade so the sword always draws over it.</summary>
    private const float SwooshLayerOffset = .01f;
    private PlayerState _state = PlayerState.Empty;
    private Vector2f _capeAirflow;
    private double _clock;

    internal HeroView(Scene2D scene, HeroDirector director, EquipmentState? equipment = null)
    {
        _scene = scene;
        Presentation = new(director);
        _visual = new()
        {
            Underlay = _swoosh,
            Scale = director.Scale,
            Extent = Rect2f.Create(new(-5, -3), new(5, 7))
        };
        scene.Add(_visual, DrawLayers.Hero);
        _farSide = new() { Scale = director.Scale, Extent = _visual.Extent };
        scene.Add(_farSide, DrawLayers.RiderFarSide);
        _ghostVisual = new()
        {
            Scale = director.Scale,
            Extent = Rect2f.Create(new(-2, -1), new(2, 3)),
            IsVisible = false
        };
        foreach (var part in GhostRig.Body)
        {
            _ghostVisual.Drawn.Add(part);
        }
        scene.Add(_ghostVisual, DrawLayers.Hero);
        Wardrobe = new(director.Moves, equipment);
    }

    /// <summary>The hero as last drawn, or null before the first frame. Hitstop may temporarily substitute a delayed pose.</summary>
    public CharacterPose? Pose => _visual.Pose;
    internal Wardrobe Wardrobe { get; }
    internal HeroPresentation Presentation { get; }

    public void Reset()
    {
        Presentation.Reset();
        _swoosh.Reset();
        _capeAirflow = default;
        _visual.Pose = null;
        _farSide.Pose = null;
        _ghostVisual.Pose = null;
        _ghostVisual.IsVisible = false;
        _visual.VertexEffects = [];
        _farSide.VertexEffects = [];
    }

    public void ApplyStatusTint(EntityId2D playerId, StatusEffectsView? statusEffects)
    {
        _visual.VertexEffects = _farSide.VertexEffects = statusEffects?.EffectsOn(playerId) ?? [];
    }

    public void ApplyState(PlayerState state)
    {
        _state = state;
        Presentation.Apply(state);
        _clock = Presentation.Pose.Clock;
        Update();
    }

    public void Advance(float dt, bool paused = false)
    {
        if (paused) Presentation.AdvancePaused(dt);
        _clock += dt;
        var travel = _state.LinearVelocity - _state.GroundVelocity;
        var airflow = new Vector2f(Math.Clamp(MathF.Abs(travel.X) / 850f, 0, 1), Math.Clamp(travel.Y / 760f, -1, 1));
        _capeAirflow += (airflow - _capeAirflow) * (1f - MathF.Exp(-9f * dt));
        Update();
    }

    public bool Hidden { get; set; }
    private bool Visible() => _state.InvulnerabilitySeconds <= 0 || ((int)(_clock * 20) & 1) == 0 || !_state.IsAlive;

    private void Update()
    {
        if (_state.IsGhost)
        {
            _visual.IsVisible = false;
            _farSide.IsVisible = false;
            _swoosh.Record((float)_clock, default, default, false);
            _ghostPose.Resample(GhostRig.Float, _clock, repeat: true);
            _ghostPose.Clock = _clock;
            _ghostPose.At(Presentation.Pose.Position, _state.Facing < 0f);
            _ghostVisual.Pose = _ghostPose;
            _ghostVisual.IsVisible = !Hidden;
            return;
        }

        _ghostVisual.IsVisible = false;
        var frame = Presentation.Frame;
        if (frame.Clip is null)
        {
            _visual.Pose = null;
            _farSide.Pose = null;
            return;
        }
        var pose = Presentation.Pose;
        var seconds = (float)Math.Min(frame.PropSeconds, frame.PropClip.Duration);
        _visual.Pose = pose;
        Wardrobe.Dress(_visual.Drawn, pose, frame.PropClip, seconds, frame.Gear, _capeAirflow);
        RecordSwoosh(frame, seconds, pose);
        _visual.IsVisible = !Hidden && Visible();
        StraddleMount(pose);
    }

    /// <summary>
    /// A character is drawn in one pass of its own, so a rider would sit wholly in front of the mount. While riding, the far
    /// leg and what is worn on it move to a second drawing behind the mount, which puts the mount between the legs.
    /// </summary>
    private void StraddleMount(CharacterPose pose)
    {
        _farSide.Drawn.Clear();
        _farSide.Pose = pose;
        _farSide.IsVisible = _visual.IsVisible && _state.IsMounted;
        if (!_state.IsMounted) return;
        var drawn = _visual.Drawn;
        for (var i = 0; i < drawn.Count; i++)
        {
            if (drawn[i].Mount is PersonSkeleton.RightThighArt or PersonSkeleton.RightShinArt or PersonSkeleton.RightFootArt)
            {
                _farSide.Drawn.Add(drawn[i]);
                drawn.RemoveAt(i--);
            }
        }
    }

    /// <summary>The held weapon's blade segment, guard to tip, in the character's 3D model space.</summary>
    private static (Vector3f Guard, Vector3f Tip) Blade(CharacterPose pose, MountId mount, Vector2f guard, Vector2f tip) =>
        (pose.MountPoint3D(mount, guard), pose.MountPoint3D(mount, new(tip.X, 0)));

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
        if (clip.Marker(WeaponMarkers.Swoosh) is { } start)
        {
            var end = clip.Markers.Where(m => m.Name == WeaponMarkers.SwooshEnd && m.Time > start).Select(m => (float?)m.Time).FirstOrDefault() ?? clip.Duration;
            Vector3f? last = null;
            for (var time = start; time <= end + 1e-4f; time += 1 / 240f)
            {
                var (guard, tip) = Blade(CharacterPose.Sample(Wardrobe.Moves.Skeleton, clip, time), mount, WeaponShapes.SwordGuard, WeaponShapes.SwordTip);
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
    private void RecordSwoosh(CharacterFrame frame, float seconds, CharacterPose pose)
    {
        var clip = frame.PropClip;
        var weapon = WeaponCatalog.Get(frame.Gear);
        if (!weapon.Rig.BladeTrail || (weapon.Rig.Presence == WeaponPresence.Sheathed && !clip.SwordInHand(seconds)))
        {
            _swoosh.Record((float)_clock, default, default, false);
            return;
        }
        var hand = _state.Weapons.Left == frame.Gear ? WeaponHand.Left : WeaponHand.Right;
        var mount = weapon.HandMount(hand);
        var backhand = Backhand(clip, mount);
        _swoosh.Sweep = backhand ? 1 : -1;
        _swoosh.Style = backhand ? SwooshStyle.FollowUp : SwooshStyle.Primary;
        var (guard, tip) = Blade(pose, mount, weapon.Guard, weapon.Tip);
        _swoosh.Record((float)_clock, guard, tip, clip.Swooshing(seconds), pose.Posed.MountLayer(mount) + SwooshLayerOffset);
    }

    public void Dispose()
    {
        _scene.Remove(_visual);
        _scene.Remove(_farSide);
        _scene.Remove(_ghostVisual);
    }
}
