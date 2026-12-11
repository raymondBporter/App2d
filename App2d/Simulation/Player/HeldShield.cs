using App2d.Core;
using App2d.Core.Animation;
using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Simulation.Combat;
using App2d.Views.Combat;
using App2d.Views.Hero;

namespace App2d.Simulation.Player;

/// <summary>The equipped shield's combat and drawing pose, sampled once on the simulation tick.</summary>
internal sealed class HeldShield
{
    private static readonly PoseOverlay LeftRestMount = RestOverlay(PersonSkeleton.LeftGrip);
    private static readonly PoseOverlay RightRestMount = RestOverlay(PersonSkeleton.RightGrip);

    private readonly HeroCombat _hero;
    private readonly PoseOverlay _readyArm;
    private readonly PoseOverlay _restMount;
    private readonly HeroFrameHistory _history = new();
    private readonly HeroHitstop _hitstop = new(Hitstop.Curve);
    private double _clock;

    public HeldShield(WeaponId weapon, MountId grip, WeaponGuard geometry, HeroCombat hero, float hardLandingSpeed)
    {
        Weapon = weapon;
        Guard = Bind(geometry.Guard);
        Bash = geometry.Bash is { } bash ? Bind(bash) : null;
        _hero = hero;
        Director = new(new(hero.Character), hero.WorldUnitsPerModelUnit) { HardLandingSpeed = hardLandingSpeed };
        Body = new(hero.Character.Skeleton);

        // Carry the shell angled in 3D at the hero's side at rest, and swing it edge-on across the chest while guarding.
        _readyArm = GuardStance(hero.Character.Skeleton, grip);
        _restMount = RestOverlay(grip);

        CharacterCollider Bind(ResolvedPartCollider shape) =>
            CharacterCollider.OnMount(shape.Name, shape.Use, shape.Shape, grip, shape.Offset);
    }

    internal static Vector3f GuardTurn(MountId grip) => grip == PersonSkeleton.LeftGrip
        ? new(0f, -1.16f, 0f)
        : new(0f, -1.22f, 0f);

    internal static Vector3f RestTurn(MountId grip) => grip == PersonSkeleton.LeftGrip
        ? new(0.20f, -0.58f, -0.16f)
        : new(-0.14f, -0.96f, -0.12f);

    internal static PoseOverlay RestOverlay(MountId grip)
    {
        if (grip == PersonSkeleton.LeftGrip && LeftRestMount.Clip is not null) return LeftRestMount;
        if (grip == PersonSkeleton.RightGrip && RightRestMount.Clip is not null) return RightRestMount;
        var clip = new SkeletonClip2D(grip == PersonSkeleton.LeftGrip ? "shield-rest-left" : "shield-rest-right", 1f, loop: true)
        {
            Mounts = [new(grip, Track.Constant(RestTurn(grip)))]
        };
        return new(clip, 0, new([], [], [grip]));
    }

    /// <summary>Builds a single-arm guard overlay that keeps the 3D shield raised and angled forward in front of the chest.</summary>
    internal static PoseOverlay GuardStance(Skeleton2D skeleton, MountId grip)
    {
        var left = grip == PersonSkeleton.LeftGrip;
        var arm = left ? PersonSkeleton.LeftArm : PersonSkeleton.RightArm;
        var shoulder = left ? PersonSkeleton.LeftShoulder : PersonSkeleton.RightShoulder;
        var shoulderShift = skeleton.Joints[(int)PersonSkeleton.LeftShoulder].Rest.Translation.X - skeleton.Joints[(int)shoulder].Rest.Translation.X;
        var idle = EnemyClips.ShieldDefenderIdle;
        var authored = idle.Limbs.First(track => track.Limb == PersonSkeleton.LeftArm);
        var shiftedTarget = new Track<Vector2f>(authored.Target!.Rule,
            [.. authored.Target.Keys.Select(k => k with { Value = k.Value + new Vector2f(shoulderShift, 0) })]);
        var stance = new SkeletonClip2D(idle.Name, idle.Duration, idle.Loop)
        {
            Joints = [new(shoulder, Move: Track.Constant(Vector2f.Zero))],
            Limbs = [new(arm, Target: shiftedTarget)],
            Mounts = [new(grip, Track.Constant(GuardTurn(grip)))]
        };
        return new(stance, 0, new([shoulder], [arm], [grip]));
    }

    public WeaponId Weapon { get; }
    public CharacterCollider Guard { get; }
    public CharacterCollider? Bash { get; }
    public HeroDirector Director { get; }
    public HeroBodyPose Body { get; }
    public bool HasPose { get; private set; }

    public void Sample(PlayerState state, float deltaSeconds)
    {
        _clock += deltaSeconds;
        var feet = _hero.Feet(state.Position);
        if (state.IsGrounded && state.GroundVelocity != Vector2f.Zero)
            Body.ShiftGround(state.GroundVelocity * deltaSeconds / _hero.WorldUnitsPerModelUnit);
        Director.ApplyState(state, feet, _clock);
        var frame = Director.Frame();
        _history.Record(_clock, frame);
        frame = _hitstop.Sample(_history, _clock, frame);
        var guardRaised = IsGuardRaised(state, frame);
        PoseOverlay? stance = guardRaised
            ? _readyArm with { Seconds = frame.Seconds }
            : frame.Gear == Weapon ? null : _restMount;
        Body.Sample(frame, feet, state.Facing, _clock, stance: stance);
        HasPose = true;
    }

    private bool IsGuardRaised(PlayerState state, HeroFrame frame)
    {
        if (!state.IsAlive || !state.IsGuarding || state.IsDrawingBow || frame.Gear == Weapon || frame.Gear == WeaponId.Bow) return false;
        return frame.Key is not (HeroMoves.Hit or HeroMoves.Death or HeroMoves.Celebrate or HeroMoves.Dash
            or HeroMoves.ClimbOn or HeroMoves.Climb or HeroMoves.ClimbOff or HeroMoves.WallGrip
            or HeroMoves.HealGather or HeroCombat.EnergyBlast or HeroMoves.DownAttack
            or HeroMoves.BowShot or HeroMoves.BowWallShot or HeroMoves.BowDraw);
    }

    public void PresentContact(CombatDamage damage, EntityId2D playerId) => _hitstop.Present(damage, playerId, _clock);

    public void ResetContact() => _hitstop.Reset();

    public void PlayHit()
    {
        _hitstop.Reset();
        Director.PlayHit();
    }

    public void Reset()
    {
        _clock = 0;
        HasPose = false;
        Director.Reset();
        Body.Clear();
        _hitstop.Reset();
        _history.Clear();
    }
}
