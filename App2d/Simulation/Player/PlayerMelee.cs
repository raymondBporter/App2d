using App2d.Core;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Spatial;

namespace App2d.Simulation;

public enum HeroWeapon { Sword, Spear, None }

internal sealed class PlayerMelee(
    EntityIdAllocator2D ids,
    RigidBody2D ownerBody,
    Faction ownerFaction,
    uint targetLayer,
    Combat combat,
    Action<float> attackStarted,
    Action<WeaponEvent> publish,
    Action<float> downAttackStarted,
    Func<Rect2f, bool> overlapsSpikes, HeroCombat authored) : MeleeWeapon(
        ids.Allocate(),
        ownerBody,
        authored.Shape(),
        authored.Profile(null),
        damage: authored.Damage(),
        knockback: new Vector2f(520f, 285f),
        ownerFaction,
        targetLayer,
        combat,
        attackStarted,
        publish, authored)
{
    private readonly DownwardSwing _downAttack = new(
        ids.Allocate(), ownerBody, ownerFaction, targetLayer, combat, downAttackStarted, publish, overlapsSpikes);

    public HeroWeapon Equipped { get; private set; } = HeroWeapon.Sword;

    public void Equip(HeroWeapon weapon)
    {
        if (weapon == Equipped) return;
        if (!Enum.IsDefined(weapon)) throw new ArgumentOutOfRangeException(nameof(weapon));
        Reset();
        Equipped = weapon;
    }

    public bool ConsumeBounce() => _downAttack.ConsumeBounce();
    public override AttackState CaptureActionState() => _downAttack.IsAttackActive
        ? _downAttack.CaptureActionState() with
        {
            Kind = AttackKind.Downward
        }
        : base.CaptureActionState();

    public override bool IsAttackActive => base.IsAttackActive || _downAttack.IsAttackActive;

    public override IEnumerable<SpatialObject2D> ActiveHitboxes =>
        base.ActiveHitboxes.Concat(_downAttack.ActiveHitboxes);

    public override float Use(float facing) => Equipped switch
    {
        HeroWeapon.Sword when !_downAttack.IsAttackActive => base.Use(facing),
        HeroWeapon.Spear => UseSwing(facing, HeroCombat.SpearThrust),
        _ => facing,
    };

    public float UseDownward(float facing)
    {
        if (Equipped != HeroWeapon.Sword) return Use(facing);
        return base.IsAttackActive ? facing : _downAttack.Use(facing);
    }

    public override void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        base.UpdateAfterPhysics(deltaSeconds, facing);
        _downAttack.UpdateAfterPhysics(deltaSeconds, facing);
    }

    public override void Reset()
    {
        base.Reset();
        _downAttack.Reset();
    }

    private sealed class DownwardSwing(
        EntityId2D sourceId,
        RigidBody2D body,
        Faction faction,
        uint layer,
        Combat combatSystem,
        Action<float> started,
        Action<WeaponEvent> emit,
        Func<Rect2f, bool> spikeOverlap) : MeleeWeapon(
            sourceId, body,
            AxisAlignedRectangle2D.Builder.CreateFromSize(64f, 48f),
            new MeleeAttackProfile(
                durationSeconds: 0.25f,
                // Strike immediately; the slash flash spans the first two poses at 24 fps.
                damageStartSeconds: 0f,
                damageEndSeconds: 2f / 24f,
                // A new down attack must recheck airborne eligibility through Player.
                inputBufferSeconds: 0f,
                forwardOffset: 0f,
                verticalOffset: -32f),
            damage: 2,
            knockback: new Vector2f(0f, -285f),
            faction, layer, combatSystem, started, emit)
    {
        private bool _hasBounced;
        private bool _bouncePending;

        public override float Use(float facing)
        {
            if (!IsAttackActive)
            {
                _hasBounced = false;
                _bouncePending = false;
            }
            return base.Use(facing);
        }

        public override void UpdateAfterPhysics(float deltaSeconds, float facing)
        {
            base.UpdateAfterPhysics(deltaSeconds, facing);
            if (!_hasBounced && ActiveHitboxes.Any(hitbox => spikeOverlap(hitbox.WorldBounds)))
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
