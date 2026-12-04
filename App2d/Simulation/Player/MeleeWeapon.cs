using App2d.Core;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Spatial;
using App2d.Core.Validation;

namespace App2d.Simulation;

internal abstract class MeleeWeapon(
    EntityId2D attackSourceId,
    RigidBody2D ownerBody,
    IShape2D hitboxShape,
    MeleeAttackProfile attackProfile,
    Vector2f knockback,
    Faction ownerFaction,
    uint targetLayer,
    Combat combat,
    Action<float> attackStarted,
    Action<WeaponEvent> publish, HeroCombat? authored = null)
{
    private readonly RigidBody2D _ownerBody = Ensure.RequireNotNull(ownerBody);
    private readonly Combat _combat = Ensure.RequireNotNull(combat);
    private readonly Action<float> _attackStarted = Ensure.RequireNotNull(attackStarted);
    private readonly Action<WeaponEvent> _publish = Ensure.RequireNotNull(publish);
    private readonly MeleeAttack _attack = new(attackSourceId, new SpatialObject2D(hitboxShape), attackProfile);
    private float _attackDirection = 1f;
    private float _bufferedAttackDirection = 1f;
    // With an authored hero, which of its swings is playing and which one starts next: a press chains to the next swing of
    // the combo while one runs or its recovery still holds the blade out (see HeroCombat.Chain).
    private float _sinceSwing = float.PositiveInfinity;
    private string? _swing, _nextSwing;
    private HeroWeapon _weapon, _nextWeapon;

    public virtual bool IsAttackActive => _attack.IsInProgress;
    protected ImpactKind SwingImpact => authored?.Impact(_swing) ?? ImpactKind.Sword;
    public virtual AttackState CaptureActionState() => _attack.IsInProgress
        ? new(_swing is HeroCombat.LeftPunch or HeroCombat.RightPunch ? AttackKind.Punch : AttackKind.Melee,
            _attack.ElapsedSeconds, _attack.DurationSeconds, _swing, _weapon) : default;

    public virtual IEnumerable<SpatialObject2D> ActiveHitboxes
    {
        get
        {
            if (_attack.IsVisible)
            {
                yield return _attack.WorldObject;
            }
        }
    }

    protected float UseSwing(float facing, string? action = null, HeroWeapon weapon = HeroWeapon.Sword)
    {
        var direction = MathF.Sign(facing);
        if (_attack.IsInProgress)
        {
            _bufferedAttackDirection = direction;
        }

        _nextWeapon = weapon;
        if (authored is not null)
        {
            _nextSwing = action ?? authored.Chain(weapon == _weapon ? _swing : null, _attack.IsInProgress ? 0 : _sinceSwing);
            _attack.NextProfile = authored.Profile(_nextSwing, weapon);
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
    }

    public virtual void BeginFrame(float deltaSeconds)
    {
    }

    public virtual void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        _sinceSwing = _attack.IsInProgress ? 0 : _sinceSwing + deltaSeconds;
        if (_attack.Update(
            deltaSeconds,
            _ownerBody.WorldObject.Position,
            _attackDirection))
        {
            _attackDirection = _bufferedAttackDirection;
            _attack.Update(
                0f,
                _ownerBody.WorldObject.Position,
                _attackDirection);
            NotifyAttackStarted();
        }

        if (_attack.IsDamageActive &&
            _combat.ResolveAttack(
                _attack.WorldObject,
                _attack.SourceId,
                _attack.AttackId,
                ownerFaction,
                targetLayer,
                WeaponCatalog.Get(_weapon).Damage,
                _ => new Vector2f(_attackDirection * knockback.X, knockback.Y),
                impactKind: SwingImpact,
                impactDirection: knockback.X == 0 ? new Vector2f(0, MathF.Sign(knockback.Y)) : new Vector2f(_attackDirection, 0),
                attackerId: _ownerBody.EntityId,
                hitGroup: authored?.HitGroup(_swing)))
        {
            OnHit();
        }
    }

    protected Vector2f OwnerPosition => _ownerBody.WorldObject.Position;
    protected void ReportImpact(Vector2f position) => _publish(new SwordImpact(position));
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
