using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Spatial;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Simulation;

/// <summary>Hold to charge one shot, fired automatically as soon as charging completes.</summary>
internal sealed class GunPersonWeapon2D
{
    private readonly float ChargeSeconds;
    private readonly float RecoverySeconds;
    private readonly Func<bool> _spendEnergy;
    /// <summary>A bolt's size, speed (pixels) and lifetime, and its damage, from the hero's shoot action.</summary>
    internal readonly record struct Shot(Vector2f Size, float Speed, float Lifetime, int Damage);
    private readonly Shot _shot;
    private float BoltWidth => _shot.Size.X;
    private const int ProjectileIdCapacity = 1 << 20;
    private readonly RigidBody2D _ownerBody;
    private readonly CollisionSystem2D _collision;
    private readonly uint _worldLayer;
    private readonly uint _targetLayer;
    private readonly CombatFaction2D _ownerFaction;
    private readonly CombatSystem2D _combat;
    private readonly Action _shotStarted;
    private readonly Action<WeaponEvent2D> _publish;
    private readonly List<Projectile2D> _bullets = [];
    private readonly List<CollisionOverlap2D> _overlaps = [];
    private readonly Func<float, Vector2f> _muzzle;
    private readonly EntityIdSequence2D _projectileIds;
    private float _chargeTime;
    private float _direction = 1f;
    private float _recoverySeconds;
    private float? _secondsSinceShot;
    private bool _canCharge;
    private bool _needsRelease;

    public GunPersonWeapon2D(EntityIdAllocator2D ids, RigidBody2D ownerBody, CollisionSystem2D collision, uint worldLayer, uint targetLayer, CombatFaction2D ownerFaction, CombatSystem2D combat, Action shotStarted, Action<WeaponEvent2D> publish, Func<float, Vector2f> muzzle, Shot shot, float chargeSeconds, float recoverySeconds, Func<bool> spendEnergy)
    {
        ChargeSeconds = chargeSeconds;
        RecoverySeconds = recoverySeconds;
        _spendEnergy = spendEnergy;
        _shot = shot;
        _projectileIds = new EntityIdSequence2D(ids, ProjectileIdCapacity);
        _ownerBody = Ensure.RequireNotNull(ownerBody);
        _collision = Ensure.RequireNotNull(collision);
        _worldLayer = worldLayer;
        _targetLayer = targetLayer;
        _ownerFaction = ownerFaction;
        _combat = Ensure.RequireNotNull(combat);
        _shotStarted = Ensure.RequireNotNull(shotStarted);
        _publish = Ensure.RequireNotNull(publish);
        _muzzle = muzzle;
        for (var index = 0; index < 16; index++)
        {
            _bullets.Add(new Projectile2D(new SpatialObject2D(
                AxisAlignedRectangle2D.Builder.CreateFromSize(_shot.Size))));
        }
    }

    public WeaponState2D CaptureState()
    {
        var flying = ImmutableArray<ProjectileState2D>.Empty;
        foreach (var bullet in _bullets)
        {
            if (bullet.IsActive)
            {
                flying = flying.Add(new(bullet.Id, bullet.WorldObject.Position, bullet.Velocity, bullet.Origin));
            }
        }

        return new(IsCharging, ChargeProgress, MuzzlePosition, flying);
    }

    public PersonActionState2D CaptureActionState() => _secondsSinceShot is { } elapsed
        ? new(PlayerAttackKind2D.Shot, elapsed, RecoverySeconds) : default;

    public bool IsCharging { get; private set; }
    public float ChargeProgress => Realf.Clamp01(_chargeTime / ChargeSeconds);
    public IEnumerable<SpatialObject2D> ActiveHitboxes
    {
        get
        {
            foreach (var bullet in _bullets)
            {
                if (bullet.IsActive)
                {
                    yield return bullet.WorldObject;
                }
            }
        }
    }

    public void SetInput(bool held, bool canCharge)
    {
        if (!held)
        {
            _needsRelease = false;
        }

        _canCharge = held && canCharge;
        if (!_canCharge)
        {
            CancelCharge();
        }
    }

    public float Use(float facing)
    {
        if (_needsRelease)
        {
            return facing;
        }

        _needsRelease = true;
        if (!_canCharge || _recoverySeconds > 0f)
        {
            return facing;
        }

        _direction = facing;
        _chargeTime = 0f;
        IsCharging = true;
        _secondsSinceShot = null;
        _publish(new ChargeStarted2D(MuzzlePosition));
        return facing;
    }

    public void BeginFrame(float deltaSeconds)
    {
        if (_secondsSinceShot.HasValue)
        {
            _secondsSinceShot += deltaSeconds;
        }

        _recoverySeconds = Math.Max(0f, _recoverySeconds - deltaSeconds);
    }

    public void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        if (IsCharging)
        {
            _direction = facing;
        }

        foreach (var projectile in _bullets)
        {
            projectile.Update(deltaSeconds);
            if (projectile.IsActive)
            {
                ResolveHit(projectile);
            }
        }
        if (IsCharging)
        {
            _chargeTime += deltaSeconds;
            if (_chargeTime + 0.000001f >= ChargeSeconds)
            {
                Fire();
            }
        }
    }

    private Vector2f MuzzlePosition => _ownerBody.WorldObject.Position + _muzzle(_direction);

    private void Fire()
    {
        if (!_spendEnergy())
        {
            CancelCharge();
            return;
        }
        IsCharging = false;
        _chargeTime = 0f;
        var muzzle = MuzzlePosition;
        _recoverySeconds = RecoverySeconds;
        _secondsSinceShot = 0f;
        _shotStarted();
        _publish(new GunFired2D(muzzle));
        // Never spawn a projectile beyond a thin wall intersecting the barrel.
        var owner = _ownerBody.WorldObject.Position;
        var offset = muzzle - owner;
        var barrel = new SpatialObject2D(AxisAlignedRectangle2D.Builder.CreateFromSize(Math.Abs(offset.X) + BoltWidth, 4))
        {
            Position = owner + new Vector2f(offset.X * .5f, offset.Y)
        };
        if (_collision.Overlap(barrel, _overlaps, _worldLayer, includeSensors: false) > 0)
        {
            _publish(new ProjectileImpact2D(muzzle, EntityId2D.None));
            return;
        }
        foreach (var projectile in _bullets)
        {
            // Availability is simulation state; a fading client trail cannot delay a shot.
            if (projectile.IsActive)
            {
                continue;
            }

            projectile.Launch(muzzle + new Vector2f(_direction * BoltWidth * 0.5f, 0f),
                new Vector2f(_direction * _shot.Speed, 0f), lifetime: _shot.Lifetime, origin: muzzle, id: _projectileIds.Next());
            ResolveHit(projectile);
            break;
        }
    }

    private void ResolveHit(Projectile2D projectile)
    {
        var direction = MathF.Sign(projectile.Velocity.X);
        var hit = _combat.TryDamageFirst(projectile.WorldObject, _ownerFaction,
            _targetLayer, damage: _shot.Damage, _ => new Vector2f(direction * 450f, 140f));
        if (!hit)
        {
            hit = _collision.Overlap(projectile.WorldObject, _overlaps,
                _worldLayer, includeSensors: false) > 0;
        }

        if (hit)
        {
            projectile.Deactivate();
            _publish(new ProjectileImpact2D(projectile.WorldObject.Position, projectile.Id));
        }
    }

    public void CancelCharge()
    {
        _canCharge = false;
        if (!IsCharging)
        {
            return;
        }

        var progress = ChargeProgress;
        IsCharging = false;
        _chargeTime = 0f;
        _publish(new ChargeCancelled2D(MuzzlePosition, progress));
    }

    public void Reset()
    {
        CancelCharge();
        _recoverySeconds = 0f;
        _secondsSinceShot = null;
        _needsRelease = true;
        foreach (var projectile in _bullets)
        {
            projectile.Deactivate();
        }
    }
}
