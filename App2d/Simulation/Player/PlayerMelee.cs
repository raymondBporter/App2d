using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

internal sealed class PlayerMelee(
    CollisionSystem2D collision,
    RigidBody2D ownerBody,
    Faction ownerFaction,
    Action<float> attackStarted,
    Action<WeaponEvent> publish,
    Action<float> downAttackStarted,
    Func<Rect2f, bool> overlapsSpikes,
    HeroCombat authored,
    Action<WeaponId, float> thrown)
    : MeleeWeapon(collision, ownerBody, authored.Shape(), authored.Profile(null), knockback: new Vector2f(520f, 285f), ownerFaction, attackStarted, publish, authored)
{
    private readonly DownwardSwing _downAttack = new(collision, ownerBody, ownerFaction, downAttackStarted, publish, overlapsSpikes);
    // A throw is a hand's action like a swing, with something let go where a swing has a hit box.
    private readonly HeroThrow _throw = new(authored, attackStarted, thrown);

    public bool ConsumeBounce() => _downAttack.ConsumeBounce();
    public override AttackState CaptureActionState() => _downAttack.IsAttackActive
        ? _downAttack.CaptureActionState() with
        {
            Kind = AttackKind.Downward
        }
        : _throw.IsActive ? _throw.CaptureActionState() : base.CaptureActionState();

    public override bool IsAttackActive => base.IsAttackActive || _downAttack.IsAttackActive || _throw.IsActive;

    /// <summary>Adds the hit boxes showing now: the swing's and the downward swing's.</summary>
    public void AppendActiveHitboxes(List<Collider2D> hitboxes)
    {
        if (ActiveHitbox is { } swing) hitboxes.Add(swing);
        if (_downAttack.ActiveHitbox is { } down) hitboxes.Add(down);
    }

    /// <summary>Adds those of them that cut: both while the weapon is a blade, otherwise only the downward swing's.</summary>
    public void AppendSwordHitboxes(List<Collider2D> hitboxes)
    {
        if (SwingImpact == ImpactKind.Sword && ActiveHitbox is { } swing) hitboxes.Add(swing);
        if (_downAttack.ActiveHitbox is { } down) hitboxes.Add(down);
    }

    public float Use(WeaponId weapon, WeaponHand hand, float facing, bool downward)
    {
        if (_downAttack.IsAttackActive) return facing;
        var style = WeaponCatalog.Get(weapon).Style;
        if (style == SwingStyle.Throw)
        {
            if (!base.IsAttackActive) _throw.Use(weapon);
            return facing;
        }
        if (_throw.IsActive) return facing;
        if (downward && style == SwingStyle.Slash)
        {
            if (base.IsAttackActive) return facing;
            return _downAttack.Use(facing, weapon);
        }

        var action = style switch
        {
            SwingStyle.Slash => null,
            SwingStyle.Thrust => HeroCombat.SpearThrust,
            SwingStyle.Overhead => HeroCombat.Overhead,
            SwingStyle.Shield => HeroCombat.ShieldBash,
            SwingStyle.Punch => hand == WeaponHand.Left ? HeroCombat.LeftPunch : HeroCombat.RightPunch,
            _ => throw new ArgumentOutOfRangeException(nameof(weapon))
        };
        return UseSwing(facing, action, weapon);
    }

    public override void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        base.UpdateAfterPhysics(deltaSeconds, facing);
        _downAttack.UpdateAfterPhysics(deltaSeconds, facing);
        _throw.Update(deltaSeconds, facing);
    }

    public override void Reset()
    {
        base.Reset();
        _downAttack.Reset();
        _throw.Cancel();
    }

    private sealed class DownwardSwing(CollisionSystem2D collision, RigidBody2D body, Faction faction, Action<float> started, Action<WeaponEvent> emit, Func<Rect2f, bool> spikeOverlap)
        : MeleeWeapon(collision, body,
            AxisAlignedRectangle2D.FromSize(64f, 48f),
            new MeleeAttackProfile(
                durationSeconds: 0.25f,
                // Strike immediately; the slash flash spans the first two poses at 24 fps.
                damageStartSeconds: 0f,
                damageEndSeconds: 2f / 24f,
                // A new down attack must recheck airborne eligibility through Player.
                inputBufferSeconds: 0f,
                forwardOffset: 0f,
                verticalOffset: -32f),
            knockback: new Vector2f(0f, -285f),
            faction, started, emit)
    {
        private bool _hasBounced;
        private bool _bouncePending;

        public float Use(float facing, WeaponId weapon)
        {
            if (!IsAttackActive)
            {
                _hasBounced = false;
                _bouncePending = false;
            }
            return UseSwing(facing, weapon: weapon);
        }

        public override void UpdateAfterPhysics(float deltaSeconds, float facing)
        {
            base.UpdateAfterPhysics(deltaSeconds, facing);
            if (!_hasBounced && ActiveHitbox is { } hitbox && spikeOverlap(hitbox.WorldBounds))
            {
                ReportImpact(OwnerPosition);
                OnHit();
            }
        }

        protected override void OnHit()
        {
            if (_hasBounced)
            {
                return;
            }

            _hasBounced = true;
            _bouncePending = true;
        }

        public bool ConsumeBounce()
        {
            var pending = _bouncePending;
            _bouncePending = false;
            return pending;
        }

        public override void Reset()
        {
            base.Reset();
            _hasBounced = false;
            _bouncePending = false;
        }
    }
}
