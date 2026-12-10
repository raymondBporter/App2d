using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Validation;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

/// <summary>
/// A timed swing with a hit box in front of its owner. The box is an attack collider, on while the swing can do damage;
/// <see cref="Combat"/> lands it on what it touches, each target once per swing and hit group.
/// </summary>
internal abstract class MeleeWeapon
{
    private readonly CollisionSystem2D _collision;
    private readonly RigidBody2D _ownerBody;
    private readonly Action<float> _attackStarted;
    private readonly Action<WeaponEvent> _publish;
    private readonly HeroCombat? _authored;
    private readonly Vector2f _knockback;
    private readonly MeleeAttack _attack;
    private readonly Attack _strike;
    // One collider per hit box shape a swing can have, made the first time that swing does damage.
    private readonly Dictionary<Shape2D, Collider2D> _hitboxes = [with(ReferenceEqualityComparer.Instance)];
    private float _attackDirection = 1f;
    private float _bufferedAttackDirection = 1f;
    // With an authored hero, which of its swings is playing and which one starts next: a press chains to the next swing of
    // the combo while one runs or its recovery still holds the blade out (see HeroCombat.Chain).
    private float _sinceSwing = float.PositiveInfinity;
    private string? _swing, _nextSwing;
    private WeaponId _weapon, _nextWeapon;

    protected MeleeWeapon(CollisionSystem2D collision, RigidBody2D ownerBody, Shape2D hitboxShape, MeleeAttackProfile attackProfile, Vector2f knockback, Faction ownerFaction, Action<float> attackStarted, Action<WeaponEvent> publish, HeroCombat? authored = null)
    {
        _collision = Ensure.RequireNotNull(collision);
        _ownerBody = Ensure.RequireNotNull(ownerBody);
        _attackStarted = Ensure.RequireNotNull(attackStarted);
        _publish = Ensure.RequireNotNull(publish);
        _authored = authored;
        _knockback = knockback;
        _attack = new(hitboxShape, attackProfile);
        // Its own ledger: this weapon's swing numbers mean nothing to another weapon of the same owner.
        _strike = new(ownerBody.EntityId, ownerFaction, new HitLedger())
        {
            Knockback = _ => new Vector2f(_attackDirection * _knockback.X, _knockback.Y),
            Landed = _ => OnHit()
        };
    }

    public virtual bool IsAttackActive => _attack.IsInProgress;
    protected ImpactKind SwingImpact => _authored?.Impact(_swing) ?? ImpactKind.Sword;
    public virtual AttackState CaptureActionState() => _attack.IsInProgress
        ? new(_swing is HeroCombat.LeftPunch or HeroCombat.RightPunch ? AttackKind.Punch : AttackKind.Melee,
            _attack.ElapsedSeconds, _attack.DurationSeconds, _swing, _weapon) : default;

    /// <summary>The swing's hit box while it shows, otherwise null.</summary>
    public Collider2D? ActiveHitbox { get; private set; }

    protected float UseSwing(float facing, string? action = null, WeaponId weapon = default)
    {
        if (weapon.IsNone && action is not (HeroCombat.LeftPunch or HeroCombat.RightPunch))
        {
            weapon = WeaponId.Sword;
        }
        var direction = MathF.Sign(facing);
        if (_attack.IsInProgress)
        {
            _bufferedAttackDirection = direction;
        }

        _nextWeapon = weapon;
        if (_authored is not null)
        {
            _nextSwing = action ?? _authored.Chain(weapon == _weapon ? _swing : null, _attack.IsInProgress ? 0 : _sinceSwing);
            _attack.NextProfile = _authored.Profile(_nextSwing, weapon);
        }
        if (_attack.TryStart())
        {
            _attackDirection = direction;
            NotifyAttackStarted();
        }
        return facing;
    }

    public virtual void Reset()
    {
        _attack.Cancel();
        _swing = _nextSwing = null;
        _sinceSwing = float.PositiveInfinity;
        SyncHitbox();
    }

    public virtual void BeginFrame(float deltaSeconds)
    {
    }

    public virtual void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        _sinceSwing = _attack.IsInProgress ? 0 : _sinceSwing + deltaSeconds;
        if (_attack.Update(deltaSeconds, _ownerBody.Position, _attackDirection))
        {
            _attackDirection = _bufferedAttackDirection;
            _attack.Update(0f, _ownerBody.Position, _attackDirection);
            NotifyAttackStarted();
        }

        SyncHitbox();
    }

    /// <summary>Switches on the collider of the swing's hit box while it can do damage, carrying what this swing does, and every other one off.</summary>
    private void SyncHitbox()
    {
        Collider2D? live = null;
        if (_attack.IsDamageActive)
        {
            if (!_hitboxes.TryGetValue(_attack.Shape, out live))
            {
                live = _collision.AddCollider(_attack.Shape, ColliderMobility2D.Dynamic);
                live.IsSensor = true;
                live.EntityId = _strike.Attacker;
                live.CollisionLayer = Layers.Attack(_strike.Faction);
                live.CollisionMask = Layers.Targets(_strike.Faction);
                live.UserData = _strike;
                _hitboxes.Add(_attack.Shape, live);
            }

            live.Position = _attack.Position;
            live.IsMirrored = _attackDirection < 0f;
            _strike.Sequence = _attack.AttackId;
            _strike.Group = _authored?.HitGroup(_swing) ?? "";
            _strike.Damage = WeaponCatalog.Get(_weapon).Damage;
            _strike.Impact = SwingImpact;
            _strike.From = _ownerBody.Position;
            _strike.Direction = _knockback.X == 0 ? new Vector2f(0, MathF.Sign(_knockback.Y)) : new Vector2f(_attackDirection, 0);
        }

        ActiveHitbox = live;
        foreach (var hitbox in _hitboxes.Values)
        {
            hitbox.IsEnabled = ReferenceEquals(hitbox, live);
        }
    }

    protected Vector2f OwnerPosition => _ownerBody.Position;
    protected void ReportImpact(Vector2f position) => _publish(new SwordImpact(position));
    /// <summary>The swing landed on something, whether or not it did damage.</summary>
    protected virtual void OnHit()
    {
    }

    private void NotifyAttackStarted()
    {
        _swing = _nextSwing;
        _weapon = _nextWeapon;
        _attackStarted(_attack.DurationSeconds);
    }
}
