using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Simulation.Level;

namespace App2d.Simulation.Mounts;

/// <summary>
/// An animal in the level that the player can ride. Left alone it stands where it is, parked firmly on flat ground or slopes
/// without sliding, and falls straight down when released in the air. Ridden, it has no body: it is wherever its rider's feet
/// are, faces the way the rider does, pitches and conforms its hooves to the terrain under it, and adapts its posture and gait
/// to uphill and downhill slopes. The rider sits at <see cref="Seat"/>, which follows the pose, so the rider rises and falls
/// with the animal's back. Nothing can hurt it.
/// </summary>
public sealed class Mount
{
    /// <summary>The layer of a riderless mount's body: a team lane nothing else uses, so only the terrain meets it.</summary>
    private static readonly CollisionMask BodyLayer = Layers.BodyRole.ForTeam(2);
    private readonly QuadrupedGrounding _grounding;
    private readonly PhysicsWorld2D _physics;
    private readonly CharacterAnimator _animator;
    private readonly List<CharacterEvent> _scratch = [];
    private readonly Func<RigidBody2D, bool> _canStandOn;
    private readonly float _halfHeight;
    private readonly float _walkStride;
    private readonly float _runStride;
    private readonly Vector2f _home;
    private Vector2f _feetBefore;
    private bool _enabled = true;
    private bool _parked;
    private float _lockedX;

    public Mount(MountType type, PhysicsWorld2D physics, Vector2f position, CollisionMask worldLayer)
    {
        Type = type;
        Scale = WorldUnits.WorldUnitsPerAuthoredUnit * type.Size;
        _physics = physics;
        _home = position;
        _lockedX = position.X;
        _canStandOn = CanStandOn;
        _animator = new(type.Character);
        _walkStride = MathF.Abs(Character.Clip(CharacterAnimator.Walk)!.Stride(Character.Skeleton).X);
        _runStride = MathF.Abs(Character.Clip(CharacterAnimator.Run)!.Stride(Character.Skeleton).X);

        var movement = ShapeBounds2D.Calculate(type.Character.Movement);
        _halfHeight = movement.Size.Y * Scale / 2;
        Body = physics.AddBody(AxisAlignedRectangle2D.FromSize(movement.Size * Scale), Similarity2D.FromTranslation(position), BodyMotionType2D.Dynamic);
        Body.CollisionLayer = BodyLayer;
        Body.CollisionMask = worldLayer;
        Body.Restitution = 0;
        _grounding = new(_animator, new TerrainSampler(physics, Body, worldLayer), Scale);

        var grounded = TryParkOnGround(maxDistance: 8f);
        _feetBefore = Feet;
        var hasTerrain = _grounding.SampleTerrain(Feet, Facing, out var terrainY, out var terrainPitch, out _);
        Evaluate(0, grounded, hasTerrain, terrainY, terrainPitch);
    }

    public MountType Type { get; }
    /// <summary>World units per unit of its character.</summary>
    public float Scale { get; }
    public Combatant Character => Type.Character;
    public RigidBody2D Body { get; }
    public Player.Player? Rider { get; private set; }
    public int Facing { get; private set; } = 1;
    /// <summary>Counter-clockwise world pitch in radians (positive rises left-to-right).</summary>
    public float Pitch => _grounding.Pitch;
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
            var uphill = _grounding.Uphill;
            var downhill = _grounding.Downhill;
            // Keep the rider balanced over the withers on steep climbs and settled into the saddle on descents.
            var seatOffset = Type.Seat + new Vector2f(0.12f * uphill - 0.06f * downhill, -0.02f * uphill);
            return pose.Place(pose.World[(int)Type.SeatJoint].TransformPoint(seatOffset)) * Scale;
        }
    }

    internal void TakeRider(Player.Player rider)
    {
        Rider = rider;
        _parked = false;
        _enabled = true;
        Body.IsCollider = false;
        Body.MotionType = BodyMotionType2D.Static;
        Body.LinearVelocity = Vector2f.Zero;
        Body.GravityScale = 1f;
        _animator.Lift();
    }

    /// <summary>The rider gets off. On ground it stays parked where it is; in the air it falls straight down and parks on landing.</summary>
    internal void Release()
    {
        var wasGrounded = Rider?.IsGrounded ?? false;
        Rider = null;
        _lockedX = Body.Position.X;
        Body.LinearVelocity = Vector2f.Zero;
        if (!TryParkOnGround(wasGrounded ? 26f : 6f))
        {
            _parked = false;
            Body.IsCollider = true;
            Body.MotionType = BodyMotionType2D.Dynamic;
            Body.GravityScale = 1f;
        }

        _feetBefore = Feet;
    }

    /// <summary>Puts a riderless mount back where the level placed it, for one that fell out of the world.</summary>
    internal void ReturnHome()
    {
        if (Rider is not null) return;
        _parked = false;
        _grounding.Reset();
        _lockedX = _home.X;
        Body.Position = _home;
        Body.LinearVelocity = Vector2f.Zero;
        if (_enabled)
        {
            Body.IsCollider = true;
            Body.MotionType = BodyMotionType2D.Dynamic;
            Body.GravityScale = 1f;
        }
    }

    /// <summary>A riderless mount stops while the terrain under it is not loaded, or it would fall through the world.</summary>
    internal void SetSimulationEnabled(bool enabled)
    {
        if (Rider is not null || _enabled == enabled) return;
        _enabled = enabled;
        if (!enabled)
        {
            Body.IsCollider = false;
            Body.MotionType = BodyMotionType2D.Static;
            Body.LinearVelocity = Vector2f.Zero;
            return;
        }

        if (_parked)
        {
            Body.IsCollider = false;
            Body.MotionType = BodyMotionType2D.Static;
            Body.GravityScale = 0f;
            Body.LinearVelocity = Vector2f.Zero;
        }
        else
        {
            _lockedX = Body.Position.X;
            Body.IsCollider = true;
            Body.MotionType = BodyMotionType2D.Dynamic;
            Body.GravityScale = 1f;
            Body.LinearVelocity = Vector2f.Zero;
        }
    }

    /// <summary>Poses it where the tick's physics left it, or under its rider.</summary>
    internal void SyncAfterPhysics(float dt)
    {
        if (!_enabled) return;

        bool grounded;
        bool hasTerrain;
        var terrainY = 0f;
        var terrainPitch = 0f;

        if (Rider is { } rider)
        {
            Facing = rider.Facing < 0 ? -1 : 1;
            Body.Position = rider.Feet + new Vector2f(0, _halfHeight);
            grounded = rider.IsGrounded;
            hasTerrain = grounded && _grounding.SampleTerrain(Feet, Facing, out terrainY, out terrainPitch, out _);
        }
        else
        {
            grounded = UpdateRiderless(dt, out hasTerrain, out terrainY, out terrainPitch);
        }

        Evaluate(dt, grounded, hasTerrain, terrainY, terrainPitch);
    }

    private bool TryParkOnGround(float maxDistance)
    {
        var probeFeet = new Vector2f(_lockedX, Feet.Y);
        if (!_grounding.SampleTerrain(probeFeet, Facing, out var groundY, out _, out _))
        {
            return false;
        }

        var drop = Feet.Y - groundY;
        if (drop < -12f || drop > maxDistance)
        {
            return false;
        }

        ParkAt(_lockedX, groundY);
        return true;
    }

    private void ParkAt(float worldX, float groundY)
    {
        _parked = true;
        _lockedX = worldX;
        Body.Position = new(worldX, groundY + _halfHeight);
        Body.LinearVelocity = Vector2f.Zero;
        Body.GravityScale = 0f;
        Body.MotionType = BodyMotionType2D.Static;
        Body.IsCollider = false;
    }

    private bool UpdateRiderless(float dt, out bool hasTerrain, out float terrainY, out float terrainPitch)
    {
        if (_parked)
        {
            var previousFeet = Feet;
            hasTerrain = _grounding.SampleTerrain(new(_lockedX, previousFeet.Y), Facing, out terrainY, out terrainPitch, out var supportVelocity);
            if (hasTerrain && MathF.Abs(terrainY - previousFeet.Y) <= 16f)
            {
                if (supportVelocity != Vector2f.Zero && dt > 0f)
                {
                    _lockedX += supportVelocity.X * dt;
                    // Re-sample at the carried horizontal position if the supporting platform moved sideways.
                    if (MathF.Abs(supportVelocity.X) > 1e-4f &&
                        _grounding.SampleTerrain(new(_lockedX, previousFeet.Y), Facing, out var carriedY, out var carriedPitch, out _))
                    {
                        terrainY = carriedY;
                        terrainPitch = carriedPitch;
                    }

                    _animator.Carry(new Vector2f(_lockedX - previousFeet.X, terrainY - previousFeet.Y) / Scale);
                }

                ParkAt(_lockedX, terrainY);
                return true;
            }

            // The ground underneath was removed or moved away: let gravity take over.
            _parked = false;
            _lockedX = Body.Position.X;
            Body.MotionType = BodyMotionType2D.Dynamic;
            Body.IsCollider = true;
            Body.GravityScale = 1f;
            Body.LinearVelocity = Vector2f.Zero;
            hasTerrain = false;
            terrainY = Feet.Y;
            terrainPitch = 0f;
            return false;
        }

        // Keep a falling riderless mount falling straight down so glancing a slope never pushes it sideways.
        Body.Position = new(_lockedX, Body.Position.Y);
        Body.LinearVelocity = new(0f, Body.LinearVelocity.Y);
        var touchedGround = HasSupportingContact();
        hasTerrain = _grounding.SampleTerrain(Feet, Facing, out terrainY, out terrainPitch, out _);
        if (hasTerrain && (touchedGround || (Body.LinearVelocity.Y <= 1f && Feet.Y <= terrainY + 4f && Feet.Y >= terrainY - 24f)))
        {
            ParkAt(_lockedX, terrainY);
            return true;
        }

        return touchedGround;
    }

    private void Evaluate(float dt, bool grounded, bool hasTerrain, float terrainY, float terrainPitch)
    {
        var feet = Feet;
        var poseOrigin = _grounding.Orient(dt, Facing, feet, grounded && hasTerrain, terrainY, terrainPitch,
            Rider?.Body.LinearVelocity.Y ?? Body.LinearVelocity.Y);

        var delta = feet - _feetBefore;
        var moved = delta.Length() / Scale;
        // Planted hooves follow smooth slope travel; only release them on an abrupt drop/jump or when airborne.
        if (!grounded || MathF.Abs(delta.Y) > MathF.Abs(delta.X) * 1.5f + 4f)
        {
            _animator.Lift();
        }

        _feetBefore = feet;
        var speed = dt > 0 ? moved / dt : 0;
        var uphill = _grounding.Uphill;
        var downhill = _grounding.Downhill;
        // On steep descents prefer a controlled braking gait rather than a full head-down rush.
        var runThreshold = Type.RunSpeed * (1f + 0.9f * downhill);
        var role = speed > runThreshold ? CharacterAnimator.Run : speed > .1f ? CharacterAnimator.Walk : CharacterAnimator.Idle;
        // Shorter, more deliberate steps when climbing uphill or braking downhill; unchanged on flat ground.
        var slopeStepFactor = 1f + 0.2f * uphill + 0.16f * downhill;
        var stride = role == CharacterAnimator.Run ? _runStride : _walkStride;
        var cadence = Type.MaximumStridesPerSecond * MathF.Sqrt(MathF.Min(speed / Type.MaximumGaitSpeed, 1f));
        var paced = MathF.Min(moved * slopeStepFactor, stride * cadence * dt);

        // In the air it holds the stride it left the ground with.
        _animator.Step(dt, poseOrigin / Scale, Facing, grounded ? role : _animator.Role, grounded ? paced : 0,
            hold: !grounded, _scratch, planted: grounded && paced == moved * slopeStepFactor, rotation: _grounding.Pitch);
        _scratch.Clear();

        _grounding.ApplyPosture(grounded && hasTerrain, feet, terrainY, speed / MathF.Max(Type.RunSpeed, 0.1f));
    }

    private bool HasSupportingContact()
    {
        var contacts = _physics.LastContacts;
        for (var i = 0; i < contacts.Count; i++)
        {
            var other = GroundSupport.SupportingBody(contacts[i], Body);
            if (other is not null && _canStandOn(other))
            {
                return true;
            }
        }

        return false;
    }

    private bool CanStandOn(RigidBody2D other) =>
        other.MotionType != BodyMotionType2D.Dynamic && !other.IsSensor && _physics.CanCollide(Body, other);
}
