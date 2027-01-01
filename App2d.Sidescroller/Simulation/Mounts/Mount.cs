using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Core.Collision.Queries;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Core.Physics.Queries;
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
    /// <summary>Maximum slope pitch (45°, matching a 1:1 tile slope).</summary>
    private const float MaxPitch = MathF.PI / 4f;
    private const float PitchSmoothRate = 18f;
    private const float GroundOffsetSmoothRate = 24f;
    private const float PostureSmoothRate = 10f;
    private const float AirPitchSmoothRate = 6f;
    private const float GroundProbeUpUnits = 1.25f;
    private const float GroundProbeDownUnits = 1.6f;
    private const float MaxHoofConformUnits = 0.35f;

    private readonly PhysicsWorld2D _physics;
    private readonly PlatformRules _platformRules;
    private readonly CollisionMask _worldLayer;
    private readonly CharacterAnimator _animator;
    private readonly List<CharacterEvent> _scratch = [];
    private readonly RaycastHit2D<RigidBody2D>[] _rayHits = new RaycastHit2D<RigidBody2D>[8];
    private readonly Func<RigidBody2D, bool> _canStandOn;
    private readonly float _halfHeight;
    private readonly float _walkStride;
    private readonly float _runStride;
    private readonly float _hindLocalX;
    private readonly float _frontLocalX;
    private readonly float _originChordT;
    private readonly bool _isQuadruped;
    private readonly Vector2f _home;
    private Vector2f _feetBefore;
    private bool _enabled = true;
    private bool _parked;
    private bool _hasGroundPitch;
    private float _lockedX;
    private float _pitch;
    private float _postureSlope;
    private float _groundOffsetY;

    public Mount(MountType type, PhysicsWorld2D physics, Vector2f position, CollisionMask worldLayer)
    {
        Type = type;
        Scale = WorldUnits.WorldUnitsPerAuthoredUnit * type.Size;
        _physics = physics;
        _platformRules = PlatformRules.Attach(physics);
        _worldLayer = worldLayer;
        _home = position;
        _lockedX = position.X;
        _canStandOn = CanStandOn;
        _animator = new(type.Character);
        _walkStride = MathF.Abs(Character.Clip(CharacterAnimator.Walk)!.Stride(Character.Skeleton).X);
        _runStride = MathF.Abs(Character.Clip(CharacterAnimator.Run)!.Stride(Character.Skeleton).X);

        var skeleton = Character.Skeleton;
        _isQuadruped = skeleton.Limbs.Length == 4 && skeleton.Count > (int)QuadrupedSkeleton.NearFrontFoot;
        if (_isQuadruped)
        {
            _hindLocalX = (skeleton.RestWorld[(int)QuadrupedSkeleton.FarHindFoot].Translation.X +
                skeleton.RestWorld[(int)QuadrupedSkeleton.NearHindFoot].Translation.X) * 0.5f;
            _frontLocalX = (skeleton.RestWorld[(int)QuadrupedSkeleton.FarFrontFoot].Translation.X +
                skeleton.RestWorld[(int)QuadrupedSkeleton.NearFrontFoot].Translation.X) * 0.5f;
            _originChordT = -_hindLocalX / (_frontLocalX - _hindLocalX);
        }
        else
        {
            _hindLocalX = -0.5f;
            _frontLocalX = 0.5f;
            _originChordT = 0.5f;
        }

        var movement = ShapeBounds2D.Calculate(type.Character.Movement);
        _halfHeight = movement.Size.Y * Scale / 2;
        Body = physics.AddBody(AxisAlignedRectangle2D.FromSize(movement.Size * Scale), Similarity2D.FromTranslation(position), BodyMotionType2D.Dynamic);
        Body.CollisionLayer = BodyLayer;
        Body.CollisionMask = worldLayer;
        Body.Restitution = 0;

        var grounded = TryParkOnGround(maxDistance: 8f);
        _feetBefore = Feet;
        var hasTerrain = SampleTerrain(Feet, _pitch, out var terrainY, out var terrainPitch, out _);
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
    public float Pitch => _pitch;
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
            var uphill = Math.Clamp(_postureSlope / MaxPitch, 0f, 1f);
            var downhill = Math.Clamp(-_postureSlope / MaxPitch, 0f, 1f);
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
        _hasGroundPitch = false;
        _pitch = 0f;
        _postureSlope = 0f;
        _groundOffsetY = 0f;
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
            hasTerrain = grounded && SampleTerrain(Feet, _pitch, out terrainY, out terrainPitch, out _);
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
        if (!SampleTerrain(probeFeet, _pitch, out var groundY, out _, out _))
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
            hasTerrain = SampleTerrain(new(_lockedX, previousFeet.Y), _pitch, out terrainY, out terrainPitch, out var supportVelocity);
            if (hasTerrain && MathF.Abs(terrainY - previousFeet.Y) <= 16f)
            {
                if (supportVelocity != Vector2f.Zero && dt > 0f)
                {
                    _lockedX += supportVelocity.X * dt;
                    // Re-sample at the carried horizontal position if the supporting platform moved sideways.
                    if (MathF.Abs(supportVelocity.X) > 1e-4f &&
                        SampleTerrain(new(_lockedX, previousFeet.Y), _pitch, out var carriedY, out var carriedPitch, out _))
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
        hasTerrain = SampleTerrain(Feet, _pitch, out terrainY, out terrainPitch, out _);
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
        UpdateOrientation(dt, grounded, hasTerrain, feet, terrainY, terrainPitch);

        var delta = feet - _feetBefore;
        var moved = delta.Length() / Scale;
        // Planted hooves follow smooth slope travel; only release them on an abrupt drop/jump or when airborne.
        if (!grounded || MathF.Abs(delta.Y) > MathF.Abs(delta.X) * 1.5f + 4f)
        {
            _animator.Lift();
        }

        _feetBefore = feet;
        var speed = dt > 0 ? moved / dt : 0;
        var uphill = Math.Clamp(_postureSlope / MaxPitch, 0f, 1f);
        var downhill = Math.Clamp(-_postureSlope / MaxPitch, 0f, 1f);
        // On steep descents prefer a controlled braking gait rather than a full head-down rush.
        var runThreshold = Type.RunSpeed * (1f + 0.9f * downhill);
        var role = speed > runThreshold ? CharacterAnimator.Run : speed > .1f ? CharacterAnimator.Walk : CharacterAnimator.Idle;
        // Shorter, more deliberate steps when climbing uphill or braking downhill; unchanged on flat ground.
        var slopeStepFactor = 1f + 0.2f * uphill + 0.16f * downhill;
        var stride = role == CharacterAnimator.Run ? _runStride : _walkStride;
        var cadence = Type.MaximumStridesPerSecond * MathF.Sqrt(MathF.Min(speed / Type.MaximumGaitSpeed, 1f));
        var paced = MathF.Min(moved * slopeStepFactor, stride * cadence * dt);
        var poseOrigin = new Vector2f(feet.X, feet.Y + _groundOffsetY);

        // In the air it holds the stride it left the ground with.
        _animator.Step(dt, poseOrigin / Scale, Facing, grounded ? role : _animator.Role, grounded ? paced : 0,
            hold: !grounded, _scratch, planted: grounded && paced == moved * slopeStepFactor, rotation: _pitch);
        _scratch.Clear();

        if (_isQuadruped && (MathF.Abs(_postureSlope) > 1e-4f || MathF.Abs(_pitch) > 1e-4f || (grounded && hasTerrain)))
        {
            ApplySlopePosture(grounded, hasTerrain, feet, terrainY, speed, uphill, downhill);
        }
    }

    private void UpdateOrientation(float dt, bool grounded, bool hasTerrain, Vector2f feet, float terrainY, float terrainPitch)
    {
        if (grounded && hasTerrain)
        {
            var desiredOffsetY = terrainY - feet.Y;
            var desiredPostureSlope = terrainPitch * Facing;
            if (!_hasGroundPitch || dt <= 0f)
            {
                _pitch = terrainPitch;
                _groundOffsetY = desiredOffsetY;
                _postureSlope = desiredPostureSlope;
                _hasGroundPitch = true;
                return;
            }

            _pitch += Angles.WrapSigned(terrainPitch - _pitch) * (1f - MathF.Exp(-PitchSmoothRate * dt));
            _groundOffsetY += (desiredOffsetY - _groundOffsetY) * (1f - MathF.Exp(-GroundOffsetSmoothRate * dt));
            _postureSlope += (_pitch * Facing - _postureSlope) * (1f - MathF.Exp(-PostureSmoothRate * dt));
            return;
        }

        // Gentle pitch following the jump/fall arc in midair.
        var velocityY = Rider?.Body.LinearVelocity.Y ?? Body.LinearVelocity.Y;
        var airPitch = Math.Clamp(velocityY / 900f, -0.22f, 0.28f) * Facing;
        if (dt <= 0f)
        {
            _pitch = airPitch;
            _groundOffsetY = 0f;
            _postureSlope = 0f;
            return;
        }

        _pitch += Angles.WrapSigned(airPitch - _pitch) * (1f - MathF.Exp(-AirPitchSmoothRate * dt));
        _groundOffsetY *= MathF.Exp(-14f * dt);
        _postureSlope *= MathF.Exp(-8f * dt);
    }

    private void ApplySlopePosture(bool grounded, bool hasTerrain, Vector2f feet, float centerTerrainY, float speed, float uphill, float downhill)
    {
        var clip = Character.Clip(_animator.Role);
        var phase = clip is { Duration: > 1e-4f } ? (float)(_animator.RoleTime / clip.Duration % 1.0) : 0f;
        var moving = Math.Clamp(speed / MathF.Max(Type.RunSpeed, 0.1f), 0f, 1f);
        var state = new SlopePostureState(this, grounded && hasTerrain, feet.X, centerTerrainY, _postureSlope, uphill, downhill, moving, phase);
        _animator.Pose.Adjust(ref state, static (ref SlopePostureState s, scoped Span<RigidTransform2D> local, scoped Span<LimbGoal2D> goals) =>
        {
            var mount = s.Mount;
            var skeleton = mount.Character.Skeleton;
            var pose = mount.Pose;

            var cycleWave = MathF.Sin(s.Phase * MathF.PI * 4f);
            var cycleCos = MathF.Cos(s.Phase * MathF.PI * 4f);

            // 1. Torso: lean forward and heave uphill; sit back and settle slightly onto haunches downhill.
            var body = local[(int)QuadrupedSkeleton.Body];
            var bodyMove = new Vector2f(
                0.04f * s.Uphill - 0.05f * s.Downhill,
                -0.03f * s.Uphill - 0.045f * s.Downhill + 0.024f * s.Uphill * s.Moving * cycleWave);
            var bodyTurn = 0.045f * s.Uphill * s.Moving * cycleCos + 0.05f * s.Downhill;
            local[(int)QuadrupedSkeleton.Body] = new(body.Translation + bodyMove, body.Rotation + bodyTurn);

            // 2. Head & neck: tuck slightly inward so the neck seam stays hidden while counter-rotating naturally.
            var head = local[(int)QuadrupedSkeleton.Head];
            var headMove = new Vector2f(
                -0.045f * s.Uphill - 0.04f * s.Downhill,
                -0.015f * s.Uphill + 0.03f * s.Downhill);
            var headTurn = s.SignedSlope >= 0f
                ? -0.36f * s.SignedSlope - 0.08f * s.Uphill * s.Moving - 0.07f * s.Uphill * s.Moving * cycleWave
                : -0.58f * s.SignedSlope + 0.06f * s.Downhill * s.Moving;
            local[(int)QuadrupedSkeleton.Head] = new(head.Translation + headMove, head.Rotation + headTurn);

            // 3. Tail: counter-rotate toward gravity so it hangs naturally on steep hills.
            var tail = local[(int)QuadrupedSkeleton.Tail];
            var tailTurn = -0.45f * s.SignedSlope - 0.06f * s.Uphill * s.Moving * cycleWave;
            local[(int)QuadrupedSkeleton.Tail] = tail with { Rotation = tail.Rotation + tailTurn };

            // 4. Per-hoof slope gait adjustments and individual terrain ground contact.
            for (var i = 0; i < goals.Length; i++)
            {
                var limb = skeleton.Limbs[i];
                var restY = skeleton.RestWorld[(int)limb.End].Translation.Y;
                var target = goals[i].Target.Translation;
                var clipLift = MathF.Max(0f, target.Y - restY);
                var swingFactor = Math.Clamp(clipLift / 0.12f, 0f, 1f);
                var isFront = i == (int)QuadrupedSkeleton.FarFront || i == (int)QuadrupedSkeleton.NearFront;

                float adjustX;
                float adjustLift;
                if (isFront)
                {
                    // Uphill: reach up-slope with higher knee action. Downhill: reach forward to brake with lower steps.
                    adjustX = 0.03f * s.Uphill + 0.05f * s.Downhill;
                    adjustLift = 0.13f * s.Uphill * swingFactor - 0.04f * s.Downhill * swingFactor;
                }
                else
                {
                    // Uphill: push cleanly from athletic hind legs. Downhill: tuck hindquarters underneath to brake.
                    adjustX = 0.02f * s.Uphill + 0.08f * s.Downhill;
                    adjustLift = 0.04f * s.Uphill * swingFactor;
                }

                var newX = target.X + adjustX;
                var finalLift = MathF.Max(0f, clipLift + adjustLift);
                var newY = restY + finalLift;

                if (s.ConformToTerrain)
                {
                    var soleWorld = pose.Place(new Vector2f(newX, 0f)) * mount.Scale;
                    if (mount.TryProbeHoofGround(soleWorld.X, soleWorld.Y, s.CenterX, s.CenterTerrainY, out var hoofTerrainY))
                    {
                        var groundLocal = pose.ToLocal(new Vector2f(soleWorld.X, hoofTerrainY) / mount.Scale);
                        var clampedY = Math.Clamp(groundLocal.Y, -MaxHoofConformUnits, MaxHoofConformUnits);
                        var scale = MathF.Abs(groundLocal.Y) > 1e-5f ? clampedY / groundLocal.Y : 1f;
                        newX = float.Lerp(newX, groundLocal.X, scale);
                        newY = clampedY + restY + finalLift;
                    }
                }

                goals[i] = goals[i] with { Target = goals[i].Target with { Translation = new(newX, newY) } };
            }
        });
    }

    private readonly struct SlopePostureState(
        Mount mount, bool conformToTerrain, float centerX, float centerTerrainY,
        float signedSlope, float uphill, float downhill, float moving, float phase)
    {
        public readonly Mount Mount = mount;
        public readonly bool ConformToTerrain = conformToTerrain;
        public readonly float CenterX = centerX;
        public readonly float CenterTerrainY = centerTerrainY;
        public readonly float SignedSlope = signedSlope;
        public readonly float Uphill = uphill;
        public readonly float Downhill = downhill;
        public readonly float Moving = moving;
        public readonly float Phase = phase;
    }

    private bool SampleTerrain(Vector2f feet, float referencePitch, out float groundY, out float slopeAngle, out Vector2f supportVelocity)
    {
        var cos = MathF.Cos(referencePitch);
        var centerX = feet.X;
        var hindX = feet.X + Facing * _hindLocalX * cos * Scale;
        var frontX = feet.X + Facing * _frontLocalX * cos * Scale;
        var probeUp = GroundProbeUpUnits * Scale;
        var probeDown = GroundProbeDownUnits * Scale;

        var hasCenter = TryProbeGround(centerX, feet.Y, probeUp, probeDown, out var centerHit);
        var hasHind = TryProbeGround(hindX, feet.Y, probeUp, probeDown, out var hindHit);
        var hasFront = TryProbeGround(frontX, feet.Y, probeUp, probeDown, out var frontHit);

        if (hasCenter)
        {
            if (hasHind && !IsPlausibleGround(hindHit, hindX, centerHit, centerX)) hasHind = false;
            if (hasFront && !IsPlausibleGround(frontHit, frontX, centerHit, centerX)) hasFront = false;
        }

        if (hasHind && hasFront)
        {
            var (leftX, leftY, rightX, rightY) = hindX < frontX
                ? (hindX, hindHit.Point.Y, frontX, frontHit.Point.Y)
                : (frontX, frontHit.Point.Y, hindX, hindHit.Point.Y);
            slopeAngle = Math.Clamp(MathF.Atan2(rightY - leftY, rightX - leftX), -MaxPitch, MaxPitch);
            groundY = float.Lerp(hindHit.Point.Y, frontHit.Point.Y, _originChordT);
            supportVelocity = hasCenter ? centerHit.Item.LinearVelocity
                : hindHit.Item.LinearVelocity.Y >= frontHit.Item.LinearVelocity.Y ? hindHit.Item.LinearVelocity : frontHit.Item.LinearVelocity;
            return true;
        }

        if (hasCenter && (hasHind || hasFront))
        {
            var (endX, endHit) = hasFront ? (frontX, frontHit) : (hindX, hindHit);
            var (leftX, leftY, rightX, rightY) = centerX < endX
                ? (centerX, centerHit.Point.Y, endX, endHit.Point.Y)
                : (endX, endHit.Point.Y, centerX, centerHit.Point.Y);
            slopeAngle = Math.Clamp(MathF.Atan2(rightY - leftY, rightX - leftX), -MaxPitch, MaxPitch);
            groundY = centerHit.Point.Y;
            supportVelocity = centerHit.Item.LinearVelocity;
            return true;
        }

        if (hasCenter)
        {
            slopeAngle = Math.Clamp(MathF.Atan2(-centerHit.Normal.X, centerHit.Normal.Y), -MaxPitch, MaxPitch);
            groundY = centerHit.Point.Y;
            supportVelocity = centerHit.Item.LinearVelocity;
            return true;
        }

        if (hasFront || hasHind)
        {
            var fallback = hasFront ? frontHit : hindHit;
            if (MathF.Abs(fallback.Point.Y - feet.Y) <= 24f)
            {
                slopeAngle = Math.Clamp(MathF.Atan2(-fallback.Normal.X, fallback.Normal.Y), -MaxPitch, MaxPitch);
                groundY = fallback.Point.Y;
                supportVelocity = fallback.Item.LinearVelocity;
                return true;
            }
        }

        groundY = feet.Y;
        slopeAngle = 0f;
        supportVelocity = Vector2f.Zero;
        return false;
    }

    private bool TryProbeHoofGround(float hoofX, float soleWorldY, float centerX, float centerTerrainY, out float groundY)
    {
        var probe = 0.7f * Scale;
        if (!TryProbeGround(hoofX, soleWorldY, probe, probe, out var hit))
        {
            groundY = soleWorldY;
            return false;
        }

        var dx = MathF.Abs(hoofX - centerX);
        var dy = MathF.Abs(hit.Point.Y - centerTerrainY);
        if (dy > dx * 1.15f + 8f)
        {
            groundY = soleWorldY;
            return false;
        }

        groundY = hit.Point.Y;
        return true;
    }

    private bool TryProbeGround(float worldX, float referenceY, float probeUp, float probeDown, out RaycastHit2D<RigidBody2D> hit)
    {
        var ray = Ray2D.Create(new(worldX, referenceY + probeUp), -Vector2f.UnitY);
        var count = _physics.RaycastAll(ray, probeUp + probeDown, _rayHits, _worldLayer, includeSensors: false);
        for (var i = 0; i < count; i++)
        {
            var candidate = _rayHits[i];
            var other = candidate.Item;
            if (ReferenceEquals(other, Body) || other.IsSensor || other.MotionType == BodyMotionType2D.Dynamic)
            {
                continue;
            }

            if (candidate.Normal.Y < GroundSupport.MinimumNormalY)
            {
                continue;
            }

            // Do not snap upward onto an overhead one-way platform above the horse's feet.
            if (_platformRules.Surface(other).OneWaySurfaceNormal is not null && candidate.Point.Y > referenceY + 6f)
            {
                continue;
            }

            hit = candidate;
            return true;
        }

        hit = default;
        return false;
    }

    private static bool IsPlausibleGround(RaycastHit2D<RigidBody2D> candidate, float candidateX, RaycastHit2D<RigidBody2D> center, float centerX)
    {
        var dx = MathF.Abs(candidateX - centerX);
        var dy = MathF.Abs(candidate.Point.Y - center.Point.Y);
        if (dy > dx * 1.15f + 6f)
        {
            return false;
        }

        // Ignore sheer flat block walls/steps beside flat ground when neither surface is sloped.
        if (dy > 16f && candidate.Normal.Y > 0.99f && center.Normal.Y > 0.99f)
        {
            return false;
        }

        return true;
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
