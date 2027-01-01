using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

/// <summary>
/// Shared humanoid simulation. Input, AI, rendering, audio, respawning, and
/// encounter policy live outside this type.
/// </summary>
public sealed class Player : ICombatant
{
    private const float FootstepSpeedThreshold = 65f;
    private const float FootstepIntervalSeconds = 0.29f;
    private const float DefaultDamageKnockbackX = 220f;
    private const float DefaultDamageKnockbackY = 170f;

    private readonly PlayerLocomotion _motor;
    private Arsenal? _actions;
    private PlayerCommand _previousCommand;
    private float _footstepSeconds;
    private readonly float _halfHeight;

    public Player(
        EntityId2D id,
        CollisionSystem2D collision,
        PhysicsWorld2D physics,
        Traversal traversal,
        Vector2f spawnPoint,
        CollisionMask bodyLayer,
        CollisionMask bodyMask,
        Faction faction,
        int maximumHealth = 5,
        float mass = 1f,
        IChunkedTileMap2D? tileMap = null)
    {
        Ensure.NotNull(collision);
        Ensure.NotNull(physics);
        Ensure.NotNull(traversal);
        Ensure.Finite(spawnPoint);
        Ensure.Positive(maximumHealth);
        Ensure.Positive(mass);
        Ensure.ThrowIf(!id.IsValid, "A person requires a valid entity ID.", nameof(id));
        Id = id;
        _halfHeight = traversal.PlayerColliderSize.Y / 2f;

        Body = physics.AddBody(
            AxisAlignedRectangle2D.FromSize(traversal.PlayerColliderSize, new Vector2f(traversal.PlayerColliderCenterOffsetX, 0f)),
            Similarity2D.FromTranslation(spawnPoint),
            BodyMotionType2D.Dynamic);
        Body.Restitution = 0f;
        Body.Mass = mass;
        Body.CollisionLayer = bodyLayer;
        Body.CollisionMask = bodyMask;
        Body.EntityId = Id;
        Health = new Health(maximumHealth);
        Faction = faction;

        _motor = new PlayerLocomotion(collision, physics, Body, traversal, tileMap);
        _motor.JumpStarted += () => JumpStarted?.Invoke();
        _motor.AirJumpStarted += () => AirJumpStarted?.Invoke();
        _motor.Landed += speed =>
        {
            LandingSpeedThisFrame = speed;
            Landed?.Invoke(speed);
            _footstepSeconds = FootstepIntervalSeconds * 0.5f;
        };
    }

    public EntityId2D Id { get; }
    public RigidBody2D Body { get; }
    public Health Health { get; }
    public Faction Faction { get; }
    public Vector2f Position => Body.Position;
    /// <summary>Where its feet are: the bottom of its body.</summary>
    public Vector2f Feet => Body.Position - new Vector2f(0f, _halfHeight);
    /// <summary>The animal it is riding, or null on foot.</summary>
    public Mounts.Mount? Mount { get; private set; }
    public float Facing { get; private set; } = 1f;
    public float InvulnerabilitySeconds { get; private set; }
    public float LandingSpeedThisFrame { get; private set; }
    public bool DownAttackBouncedThisFrame { get; private set; }
    public bool IsGrounded => _motor.IsGrounded;
    public int BalanceDirection => IsAlive ? _motor.BalanceDirection : 0;
    public bool IsWallGripping => _motor.IsWallGripping;
    public bool IsDashing => _motor.IsDashing;
    public bool IsClimbingLadder => _motor.IsClimbingLadder;
    public bool IsSustainingJump => _motor.IsSustainingJump;
    public float JumpPower => _motor.JumpPower;
    public bool IsAlive => Health.IsAlive;
    /// <summary>Whether this player died into ghost form and can roam to a resurrect shrine without fighting or taking hits.</summary>
    public bool IsGhost { get; private set; }

    public PlayerState CaptureState() => CaptureState(_actions?.CaptureSpellState() ?? SpellState.Empty);

    // Pose selection only needs the current cast. Leave projectile snapshots for observers of the completed tick.
    internal PlayerState CapturePoseState() => CaptureState(_actions?.CaptureCastState() ?? SpellState.Empty);

    private PlayerState CaptureState(SpellState spells) => new(
        Position, Body.LinearVelocity, Facing, Health.Current, Health.Maximum,
        InvulnerabilitySeconds, LandingSpeedThisFrame, BalanceDirection,
        IsGrounded, IsWallGripping, IsDashing, IsClimbingLadder,
        IsSustainingJump, JumpPower, _actions?.IsDrawingBow == true)
    {
        Action = _actions?.CaptureActionState() ?? default,
        Weapons = _actions?.Weapons ?? default,
        DrawingWeapon = _actions?.DrawingWeapon ?? default,
        DrawProgress = _actions?.DrawProgress ?? 0f,
        GroundVelocity = _motor.GroundVelocity,
        Spells = spells,
        IsGuarding = _actions?.IsGuarding == true,
        IsMounted = Mount is not null,
        IsGhost = IsGhost,
        Seat = Mount?.Seat ?? default
    };

    public event Action? JumpStarted;
    public event Action? AirJumpStarted;
    public event Action<float>? Landed;
    public event Action? Footstep;
    public event Action? Damaged;
    public event Action? Died;
    public event Action<Vector2f>? Blocked;

    public bool GuardFaces(Vector2f from) => IsAlive && !IsDashing && (from.X - Body.Position.X) * Facing > 0;
    public void OnBlocked(Vector2f position) => Blocked?.Invoke(position);

    public void BeginFrame(float deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        LandingSpeedThisFrame = 0f;
        DownAttackBouncedThisFrame = false;
        InvulnerabilitySeconds = Math.Max(0f, InvulnerabilitySeconds - deltaSeconds);
        _actions?.BeginFrame(deltaSeconds);
    }

    public void AttachActions(Arsenal actions)
    {
        Ensure.NotNull(actions);
        Ensure.ThrowIf(
            _actions is not null,
            "The person already has an action set.");
        _actions = actions;
    }

    /// <summary>
    /// Applies one tick of held-state input. Edges come from the previous command this
    /// person saw, so the same command repeated (or a command that never arrived) cannot
    /// double or drop a press. The previous command is tracked even while dead or disabled.
    /// </summary>
    public void ApplyCommand(PlayerCommand command, float deltaSeconds)
    {
        var previous = _previousCommand;
        _previousCommand = command;
        if (IsGhost)
        {
            var ghostIntent = MovementIntent.Derive(command, previous) with { DashPressed = false };
            if (MathF.Abs(command.MoveX) > 0.01f)
            {
                Face(command.MoveX);
            }

            _motor.UpdateBeforePhysics(ghostIntent, Facing, deltaSeconds);
            return;
        }

        if (!IsAlive)
        {
            return;
        }

        // Keep physics and spell release live, but consume other presses during the cast.
        if (_actions is { IsCasting: true })
        {
            _motor.UpdateBeforePhysics(default, Facing, deltaSeconds);
            _actions.SetSpellInput(command, previous, canStartCast: false);
            return;
        }

        var intent = MovementIntent.Derive(command, previous);
        if (Mount is not null)
        {
            // A rider neither dashes nor climbs.
            intent = intent with { DashPressed = false, ClimbY = 0f };
        }

        var leftPressed = command.LeftWeaponHeld && !previous.LeftWeaponHeld;
        var rightPressed = command.RightWeaponHeld && !previous.RightWeaponHeld;

        _actions?.SetShieldInput(command, !IsDashing && !IsClimbingLadder && !_motor.IsWallGripping && !command.DashHeld);
        var holdingShield = _actions?.IsHoldingShield == true;
        if (MathF.Abs(command.MoveX) > 0.01f && (!holdingShield || leftPressed || rightPressed))
        {
            Face(command.MoveX);
        }
        if (holdingShield)
        {
            var guardSpeed = _actions?.ShieldSpeedMultiplier ?? _motor.Metrics.GuardSpeedMultiplier;
            intent = intent with { MoveX = intent.MoveX * guardSpeed };
        }

        var previousWallDirection = _motor.IsWallGripping ? _motor.WallDirection : 0f;
        _motor.UpdateBeforePhysics(intent, Facing, deltaSeconds);
        var canStartCast = IsGrounded && !IsDashing && !IsClimbingLadder && !IsWallGripping &&
            !intent.JumpPressed && !command.DashHeld && !command.LeftWeaponHeld && !command.RightWeaponHeld;
        _actions?.SetSpellInput(command, previous, canStartCast);
        if (_actions is { IsCasting: true })
        {
            _motor.StopHorizontal();
            return;
        }
        _actions?.SetBowInput(command, !IsDashing && !IsClimbingLadder && !command.DashHeld);
        if ((leftPressed || rightPressed) && _actions is not null)
        {
            var isWallAttack = _motor.IsWallGripping;
            var attackFacing = isWallAttack
                ? -_motor.WallDirection
                : Facing;
            var isDownAttack = Mount is null && command.DownHeld && !_motor.IsGrounded &&
                !isWallAttack && !_motor.IsClimbingLadder && !_motor.IsDashing;
            _actions.UseWeapon(leftPressed ? WeaponHand.Left : WeaponHand.Right, attackFacing, isDownAttack);
            Face(attackFacing);
        }
        _actions?.SetShieldInput(command, !IsDashing && !IsClimbingLadder && !_motor.IsWallGripping && !command.DashHeld);
        if (_actions?.IsDrawingBow == true)
        {
            var wallDirection = _motor.IsWallGripping ? _motor.WallDirection : previousWallDirection;
            if (wallDirection != 0f)
            {
                Face(-wallDirection);
            }
        }
    }

    internal void UpdateMotionAndWeapons(float deltaSeconds)
    {
        if (IsGhost)
        {
            _motor.UpdateAfterPhysics(deltaSeconds);
            if (IsWallGripping)
            {
                Face(-_motor.WallDirection);
            }

            _actions?.SyncPose(deltaSeconds, Facing);
            return;
        }

        if (!IsAlive)
        {
            _motor.UpdatePassiveAfterPhysics();
            _actions?.SyncPose(deltaSeconds, Facing);
            return;
        }

        _motor.UpdateAfterPhysics(deltaSeconds);
        // Held toward the wall to grip it, but drawn (and fighting) with the back to it.
        if (IsWallGripping)
        {
            Face(-_motor.WallDirection);
        }

        _actions?.AdvanceWeapons(deltaSeconds, Facing);
        BounceFromDownAttack();
        UpdateFootsteps(deltaSeconds);
    }

    /// <summary>Bounces off whatever a downward swing landed on: spikes as the swing moves, an enemy once combat has been settled.</summary>
    internal void BounceFromDownAttack()
    {
        if (IsAlive && _actions?.ConsumeDownAttackBounce() == true)
        {
            _motor.BounceFromDownAttack();
            DownAttackBouncedThisFrame = true;
        }
    }

    /// <summary>Gets on a mount, or off with null. A rider moves at the mount's speed and cannot dash, climb or grip walls.</summary>
    internal void Ride(Mounts.Mount? mount)
    {
        Mount = mount;
        _motor.SpeedScale = mount?.Type.SpeedScale ?? 1f;
        _motor.CanGripWalls = mount is null;
        if (mount is not null)
        {
            _motor.DetachFromLadder();
        }
    }

    public void Face(float direction)
    {
        if (MathF.Abs(direction) <= 0.01f)
        {
            return;
        }

        Facing = MathF.Sign(direction);
        Body.IsMirrored = Facing < 0f;
    }

    public bool CanBeHit => IsAlive && !IsDashing && InvulnerabilitySeconds <= 0;

    public bool TakeDamage(int damage, Vector2f knockback, bool preserveCast = false)
    {
        Ensure.Positive(damage);
        Ensure.Finite(knockback);
        if (!CanBeHit)
        {
            return false;
        }

        Health.Damage(damage);
        if (!preserveCast || _actions?.IsCasting != true)
            _actions?.InterruptActions(includeReadySpell: false);
        _motor.DetachFromLadder();
        InvulnerabilitySeconds = 0.9f;
        Body.LinearVelocity = knockback;
        Damaged?.Invoke();
        if (!IsAlive)
        {
            Body.LinearVelocity = Vector2f.Zero;
            _motor.EnterPassiveState();
            _actions?.Reset();
            Died?.Invoke();
        }
        return true;
    }

    public bool TryTakeDamageFromX(
        int damage,
        float sourceX,
        float horizontalKnockback = DefaultDamageKnockbackX,
        float verticalKnockback = DefaultDamageKnockbackY)
    {
        Ensure.Positive(damage);
        Ensure.Finite(sourceX);
        Ensure.Positive(horizontalKnockback);
        Ensure.Positive(verticalKnockback);

        float direction = MathF.Sign(Position.X - sourceX);
        if (direction == 0f)
        {
            direction = -Facing;
        }

        return TakeDamage(
            damage,
            new Vector2f(direction * horizontalKnockback, verticalKnockback));
    }

    /// <summary>Transitions a fallen player into ghost form at their current position so they can walk and jump to a resurrect shrine.</summary>
    public void EnterGhost()
    {
        IsGhost = true;
        DownAttackBouncedThisFrame = false;
        LandingSpeedThisFrame = 0f;
        InvulnerabilitySeconds = 0f;
        _footstepSeconds = 0f;
        Body.IsCollider = true;
        Body.MotionType = BodyMotionType2D.Dynamic;
        Body.LinearVelocity = Vector2f.Zero;
        Body.AngularVelocity = 0f;
        _motor.Reset();
        _actions?.Reset();
        Face(Facing);
    }

    /// <summary>Restores a ghost player to life at their current position with full (or specified) hit points.</summary>
    public void Resurrect(int? hitPoints = null)
    {
        IsGhost = false;
        DownAttackBouncedThisFrame = false;
        LandingSpeedThisFrame = 0f;
        _footstepSeconds = 0f;
        if (hitPoints is { } restoredHitPoints)
        {
            Health.Reset(restoredHitPoints);
        }
        else
        {
            Health.Reset();
        }

        Body.IsCollider = true;
        Body.MotionType = BodyMotionType2D.Dynamic;
        _actions?.Reset();
        Face(Facing);
        InvulnerabilitySeconds = Math.Max(InvulnerabilitySeconds, 0.35f);
    }

    public void Reset(Vector2f spawnPoint, int? hitPoints = null)
    {
        IsGhost = false;
        DownAttackBouncedThisFrame = false;
        Ensure.Finite(spawnPoint);
        if (hitPoints is { } savedHitPoints)
        {
            Health.Reset(savedHitPoints);
        }
        else
        {
            Health.Reset();
        }

        Body.Position = spawnPoint;
        Body.IsCollider = true;
        Body.MotionType = BodyMotionType2D.Dynamic;
        Body.LinearVelocity = Vector2f.Zero;
        Body.AngularVelocity = 0f;
        _motor.Reset();
        _actions?.Reset();
        Face(Facing);
        _footstepSeconds = 0f;
        LandingSpeedThisFrame = 0f;
        InvulnerabilitySeconds = Math.Max(InvulnerabilitySeconds, 0.35f);
    }

    private void UpdateFootsteps(float deltaSeconds)
    {
        if (IsDashing ||
            !IsGrounded ||
            MathF.Abs(Body.LinearVelocity.X) < FootstepSpeedThreshold)
        {
            _footstepSeconds = 0f;
            return;
        }

        _footstepSeconds -= deltaSeconds;
        if (_footstepSeconds > 0f)
        {
            return;
        }

        Footstep?.Invoke();
        var speedRatio = Math.Clamp(
            MathF.Abs(Body.LinearVelocity.X) / _motor.Metrics.RunSpeed,
            0.65f,
            1.15f);
        _footstepSeconds = FootstepIntervalSeconds / speedRatio;
    }
}
