using App2d.Contracts.Combat;
using App2d.Contracts.Persons;
using App2d.Contracts.Persons.Actions;
using App2d.Core;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Spatial;
using App2d.Gameplay.Combat;

namespace App2d.Gameplay.Persons.Actions;

internal sealed class SwordPersonWeapon2D(
    EntityIdAllocator2D ids,
    RigidBody2D ownerBody,
    CombatFaction2D ownerFaction,
    uint targetLayer,
    CombatSystem2D combat,
    Action<float> attackStarted,
    Action<WeaponEvent2D> publish,
    Action<float> downAttackStarted,
    Func<Rect2f, bool> overlapsSpikes, Hero2D authored) : MeleePersonWeapon2D(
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

    public bool ConsumeBounce() => _downAttack.ConsumeBounce();
    public override PersonActionState2D CaptureActionState() => _downAttack.IsAttackActive
        ? _downAttack.CaptureActionState() with
        {
            Kind = Contracts.Simulation.PlayerAttackKind2D.Downward
        }
        : base.CaptureActionState();

    public override bool IsAttackActive => base.IsAttackActive || _downAttack.IsAttackActive;

    public override IEnumerable<SpatialObject2D> ActiveHitboxes =>
        base.ActiveHitboxes.Concat(_downAttack.ActiveHitboxes);

    public override float Use(float facing) =>
        _downAttack.IsAttackActive ? facing : base.Use(facing);

    public float UseDownward(float facing) =>
        base.IsAttackActive ? facing : _downAttack.Use(facing);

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
        CombatFaction2D faction,
        uint layer,
        CombatSystem2D combatSystem,
        Action<float> started,
        Action<WeaponEvent2D> emit,
        Func<Rect2f, bool> spikeOverlap) : MeleePersonWeapon2D(
            sourceId, body,
            AxisAlignedRectangle2D.Builder.CreateFromSize(64f, 48f),
            new MeleeAttackProfile2D(
                durationSeconds: 0.25f,
                // Strike immediately; the slash flash spans the first two poses at 24 fps.
                damageStartSeconds: 0f,
                damageEndSeconds: 2f / 24f,
                // A new down attack must recheck airborne eligibility through Person2D.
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
