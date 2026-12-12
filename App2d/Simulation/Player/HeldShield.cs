using App2d.Animation;
using App2d.Core;
using App2d.Core.Animation;
using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;

namespace App2d.Simulation.Player;

/// <summary>The equipped shield binds its colliders and arm stances to one grip.</summary>
internal sealed class HeldShield
{
    private static readonly PoseOverlay LeftRestMount = CreateRestOverlay(PersonSkeleton.LeftGrip);
    private static readonly PoseOverlay RightRestMount = CreateRestOverlay(PersonSkeleton.RightGrip);

    private readonly PoseOverlay _readyArm;
    private readonly PoseOverlay _restMount;

    public HeldShield(WeaponId weapon, MountId grip, WeaponGuard geometry, Skeleton2D skeleton)
    {
        Weapon = weapon;
        Guard = Bind(geometry.Guard);
        Bash = geometry.Bash is { } bash ? Bind(bash) : null;

        // Carry the shell angled in 3D at the hero's side at rest, and swing it edge-on across the chest while guarding.
        _readyArm = GuardStance(skeleton, grip);
        _restMount = RestOverlay(grip);

        CharacterCollider Bind(ResolvedPartCollider shape) =>
            CharacterCollider.OnMount(shape.Name, shape.Use, shape.Shape, grip, shape.Offset);
    }

    internal static Vector3f GuardTurn(MountId grip) => grip == PersonSkeleton.LeftGrip
        ? new(0f, -1.16f, 0f)
        : new(0f, -1.22f, 0f);

    // The dome points along local -Z. On the far arm turn it away from the viewer
    // while preserving its forward component (sin(yaw)) and the upright rim.
    internal static Vector3f RestTurn(MountId grip) => grip == PersonSkeleton.LeftGrip
        ? new(0.20f, -0.58f, -0.16f)
        : new(-0.14f, -MathF.PI + 0.96f, -0.12f);

    internal static PoseOverlay RestOverlay(MountId grip) =>
        grip == PersonSkeleton.LeftGrip ? LeftRestMount : RightRestMount;

    private static PoseOverlay CreateRestOverlay(MountId grip)
    {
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

    public PoseOverlay? Stance(PlayerState state, CharacterFrame frame) =>
        IsGuardRaised(state, frame) ? _readyArm with { Seconds = frame.Seconds }
        : frame.Gear == Weapon ? null : _restMount;

    private bool IsGuardRaised(PlayerState state, CharacterFrame frame)
    {
        if (!state.IsAlive || !state.IsGuarding || state.IsDrawingBow || frame.Gear == Weapon || frame.Gear == WeaponId.Bow) return false;
        return frame.Key is not (HeroMoves.Hit or HeroMoves.Death or HeroMoves.Celebrate or HeroMoves.Dash
            or HeroMoves.ClimbOn or HeroMoves.Climb or HeroMoves.ClimbOff or HeroMoves.WallGrip
            or HeroMoves.HealGather or HeroCombat.EnergyBlast or HeroMoves.DownAttack
            or HeroMoves.BowShot or HeroMoves.BowWallShot or HeroMoves.BowDraw);
    }
}
