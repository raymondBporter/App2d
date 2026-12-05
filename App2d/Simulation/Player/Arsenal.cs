using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Physics;
using App2d.Core.Spatial;
using App2d.Core.Validation;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

public sealed partial class Arsenal
{
    private readonly PlayerMelee _melee;
    private readonly Bow _bow;
    private readonly List<SpatialObject2D> _hitboxes = [];

    public Arsenal(EntityIdAllocator2D ids, RigidBody2D ownerBody, CollisionSystem2D collision, CollisionMask worldLayer, Faction ownerFaction, Func<Rect2f, bool> overlapsSpikes, HeroCombat hero, Func<float, Vector2f> muzzle, Health health, SpellTuning spells)
    {
        Ensure.ThrowIfNull(ids);
        Ensure.ThrowIfNull(ownerBody);
        Ensure.ThrowIfNull(collision);
        _spellHealth = health;
        _spellTuning = spells.Validate();
        _spellPosition = () => ownerBody.WorldObject.Position;
        _energy = _spellTuning.StartingEnergy;

        _melee = new PlayerMelee(collision, ownerBody, ownerFaction,
            duration => MeleeAttackStarted?.Invoke(duration), Publish,
            duration => DownAttackStarted?.Invoke(duration), overlapsSpikes,
            hero);
        var arrows = new PlayerProjectiles(ids, collision, ownerBody.EntityId, worldLayer,
            hero.Projectile("shoot"), (position, id) => Publish(new BulletImpact(position, id)));
        _bow = new(arrows, muzzle, _spellPosition,
            spells.ShotChargeSeconds, spells.ShotRecoverySeconds, () => SpendEnergy(spells.ShotCost),
            () => ShotStarted?.Invoke(), Publish);
        _blasts = new(ids, collision, ownerBody.EntityId, worldLayer,
            hero.Projectile(HeroCombat.EnergyBlast), (position, _) => Publish(new EnergyBlastImpact(position)));
        _blastOrigin = hero.BlastOrigin();
    }

    public event Action<WeaponEvent>? WeaponOccurred;
    private void Publish(WeaponEvent occurrence) => WeaponOccurred?.Invoke(occurrence);
    public BowState CaptureWeaponState() => _bow.CaptureState();
    public WeaponLoadout Weapons { get; private set; } = WeaponLoadout.Starting;
    public void EquipWeapons(WeaponLoadout weapons)
    {
        if (Weapons == weapons) return;
        if (!Enum.IsDefined(weapons.Left) || !Enum.IsDefined(weapons.Right) ||
            (weapons.Left == weapons.Right && weapons.Left != HeroWeapon.None))
        {
            throw new ArgumentOutOfRangeException(nameof(weapons));
        }

        _melee.Reset();
        _bow.CancelCharge();
        Weapons = weapons;
    }
    public AttackState CaptureActionState() => _melee.IsAttackActive
        ? _melee.CaptureActionState() : _bow.CaptureActionState();

    public event Action<float>? MeleeAttackStarted;
    public event Action<float>? DownAttackStarted;
    public event Action? ShotStarted;

    public bool ConsumeDownAttackBounce() => _melee.ConsumeBounce();
    public bool IsDrawingBow => _bow.IsCharging;
    public void InterruptActions()
    {
        _bow.CancelCharge();
        _melee.Reset();
        CancelCast();
        _healNeedsRelease = true;
    }

    public bool IsMeleeAttackActive => _melee.IsAttackActive;

    /// <summary>
    /// Every hit box showing now: the swing's, the arrows' and the blasts'. This and <see cref="GetActiveSwordHitboxes"/> fill
    /// the one list the arsenal keeps, so what either returns holds until the next call to either.
    /// </summary>
    public IReadOnlyList<SpatialObject2D> GetActiveAttackHitboxes()
    {
        _hitboxes.Clear();
        _melee.AppendActiveHitboxes(_hitboxes);
        _bow.AppendActiveHitboxes(_hitboxes);
        _blasts.AppendActiveHitboxes(_hitboxes);
        return _hitboxes;
    }

    /// <summary>The swing's hit boxes that cut, such as grass.</summary>
    public IReadOnlyList<SpatialObject2D> GetActiveSwordHitboxes()
    {
        _hitboxes.Clear();
        _melee.AppendSwordHitboxes(_hitboxes);
        return _hitboxes;
    }

    public void BeginFrame(float deltaSeconds)
    {
        _melee.BeginFrame(deltaSeconds);
        _bow.BeginFrame(deltaSeconds);
    }

    public void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        AdvanceWeapons(deltaSeconds, facing);
        ResolveCast(facing);
    }

    internal void AdvanceWeapons(float deltaSeconds, float facing)
    {
        RechargeEnergy(deltaSeconds);
        _melee.UpdateAfterPhysics(deltaSeconds, facing);
        _bow.UpdateAfterPhysics(deltaSeconds, facing);
        _blasts.Update(deltaSeconds);
        if (_cast != Cast.None) _castElapsed += deltaSeconds;
    }

    public void Reset()
    {
        _melee.Reset();
        _bow.Reset();
        _blasts.Reset();
        CancelCast();
        _healNeedsRelease = true;
        _energy = _spellTuning.StartingEnergy;
        _energyRecharge = 0;
    }

    public void SetBowInput(PlayerCommand command, bool canShoot)
    {
        var held = (Weapons.Left == HeroWeapon.Bow && command.LeftWeaponHeld) ||
            (Weapons.Right == HeroWeapon.Bow && command.RightWeaponHeld);
        _bow.SetInput(held, canShoot && _cast == Cast.None && !_melee.IsAttackActive && _energy >= _spellTuning.ShotCost);
    }

    public float UseWeapon(WeaponHand hand, float facing, bool downward = false)
    {
        var weapon = Weapons[hand];
        if (weapon == HeroWeapon.Bow) return _bow.Use(facing);
        return SpellBusy ? facing : _melee.Use(weapon, hand, facing, downward);
    }
}
