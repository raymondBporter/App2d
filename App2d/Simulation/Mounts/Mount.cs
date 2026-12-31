using App2d.Animation;
using App2d.Core.Collision;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Materials;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Simulation.Level;

namespace App2d.Simulation.Mounts;

/// <summary>
/// An animal in the level that the player can ride. Left alone it stands where it is, on a body of its own that only the
/// terrain stops. Ridden, it has no body: it is wherever its rider's feet are, faces the way the rider does, and its gait
/// follows the ground the rider covers. The rider sits at <see cref="Seat"/>, which follows the pose, so the rider rises and
/// falls with the animal's back. Nothing can hurt it.
/// </summary>
public sealed class Mount
{
    public static MaterialProfile Profile => MaterialProfiles.Get(Material.Flesh).Scaled(5);
    /// <summary>The layer of a riderless mount's body: a team lane nothing else uses, so only the terrain meets it.</summary>
    private static readonly CollisionMask BodyLayer = Layers.BodyRole.ForTeam(2);
    private readonly CharacterAnimator _animator;
    private readonly List<CharacterEvent> _scratch = [];
    private readonly float _halfHeight;
    private readonly float _walkStride;
    private readonly float _runStride;
    private Vector2f _feetBefore;
    private bool _enabled = true;
    private readonly Vector2f _home;

    public Mount(MountType type, PhysicsWorld2D physics, Vector2f position, CollisionMask worldLayer)
    {
        Type = type;
        Scale = WorldUnits.WorldUnitsPerAuthoredUnit * type.Size;
        _home = position;
        _animator = new(type.Character);
        _walkStride = MathF.Abs(Character.Clip(CharacterAnimator.Walk)!.Stride(Character.Skeleton).X);
        _runStride = MathF.Abs(Character.Clip(CharacterAnimator.Run)!.Stride(Character.Skeleton).X);
        var movement = ShapeBounds2D.Calculate(type.Character.Movement);
        _halfHeight = movement.Size.Y * Scale / 2;
        Body = physics.AddBody(AxisAlignedRectangle2D.FromSize(movement.Size * Scale), Similarity2D.FromTranslation(position), BodyMotionType2D.Dynamic);
        Body.CollisionLayer = BodyLayer;
        Body.CollisionMask = worldLayer;
        Body.Restitution = 0;
        _feetBefore = Feet;
        Evaluate(0, grounded: true);
    }

    public MountType Type { get; }
    /// <summary>World units per unit of its character.</summary>
    public float Scale { get; }
    public Combatant Character => Type.Character;
    public RigidBody2D Body { get; }
    public Player.Player? Rider { get; private set; }
    public int Facing { get; private set; } = 1;
    /// <summary>Whether it is playing: someone rides it, or the terrain under it is loaded.</summary>
    public bool IsEnabled => _enabled;
    public CharacterPose Pose => _animator.Pose;
    /// <summary>Where its feet are, in world units.</summary>
    public Vector2f Feet => Body.Position - new Vector2f(0, _halfHeight);

    /// <summary>Where a rider's hips rest, in world units, in the pose of the latest tick.</summary>
    public Vector2f Seat
    {
        get
        {
            var pose = _animator.Pose;
            return pose.Place(pose.World[(int)Type.SeatJoint].Translation + Type.Seat) * Scale;
        }
    }

    internal void TakeRider(Player.Player rider)
    {
        Rider = rider;
        _enabled = true;
        Body.IsCollider = false;
        Body.MotionType = BodyMotionType2D.Static;
        Body.LinearVelocity = Vector2f.Zero;
        _animator.Lift();
    }

    /// <summary>The rider gets off. It stays where it is and, in the air, falls.</summary>
    internal void Release()
    {
        Rider = null;
        Body.IsCollider = true;
        Body.MotionType = BodyMotionType2D.Dynamic;
        Body.LinearVelocity = Vector2f.Zero;
    }

    /// <summary>Puts a riderless mount back where the level placed it, for one that fell out of the world.</summary>
    internal void ReturnHome()
    {
        if (Rider is not null) return;
        Body.Position = _home;
        Body.LinearVelocity = Vector2f.Zero;
    }

    /// <summary>A riderless mount stops while the terrain under it is not loaded, or it would fall through the world.</summary>
    internal void SetSimulationEnabled(bool enabled)
    {
        if (Rider is not null || _enabled == enabled) return;
        _enabled = enabled;
        Body.IsCollider = enabled;
        Body.MotionType = enabled ? BodyMotionType2D.Dynamic : BodyMotionType2D.Static;
        Body.LinearVelocity = Vector2f.Zero;
    }

    /// <summary>Poses it where the tick's physics left it, or under its rider.</summary>
    internal void SyncAfterPhysics(float dt)
    {
        if (!_enabled) return;
        if (Rider is { } rider)
        {
            Facing = rider.Facing < 0 ? -1 : 1;
            Body.Position = rider.Feet + new Vector2f(0, _halfHeight);
        }

        Evaluate(dt, Rider?.IsGrounded ?? MathF.Abs(Body.LinearVelocity.Y) < 1f);
    }

    private void Evaluate(float dt, bool grounded)
    {
        var feet = Feet;
        var moved = MathF.Abs(feet.X - _feetBefore.X) / Scale;
        // Planted hooves stay where they were put down, so a body that rose or dropped lets them go.
        if (MathF.Abs(feet.Y - _feetBefore.Y) > .5f)
        {
            _animator.Lift();
        }

        _feetBefore = feet;
        var speed = dt > 0 ? moved / dt : 0;
        var role = speed > Type.RunSpeed ? CharacterAnimator.Run : speed > .1f ? CharacterAnimator.Walk : CharacterAnimator.Idle;
        // Let strides lengthen as speed rises. Both clips follow the same cadence through the gait change.
        var stride = role == CharacterAnimator.Run ? _runStride : _walkStride;
        var cadence = Type.MaximumStridesPerSecond * MathF.Sqrt(MathF.Min(speed / Type.MaximumGaitSpeed, 1f));
        var paced = MathF.Min(moved, stride * cadence * dt);
        // In the air it holds the stride it left the ground with.
        _animator.Step(dt, feet / Scale, Facing, grounded ? role : _animator.Role, grounded ? paced : 0, hold: !grounded, _scratch, planted: grounded && paced == moved);
        _scratch.Clear();
    }
}
