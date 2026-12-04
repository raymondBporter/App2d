using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Physics;
using App2d.Core.Spatial;
using App2d.Core.Validation;

namespace App2d.Simulation;

public sealed partial class Arsenal
{
    private readonly PlayerMelee _melee;
    private readonly Gun _gun;

    public Arsenal(EntityIdAllocator2D ids, RigidBody2D ownerBody, CollisionSystem2D collision, uint worldLayer, uint targetLayer, Faction ownerFaction, Combat combat, Func<Rect2f, bool> overlapsSpikes, HeroCombat hero, Func<float, Vector2f> muzzle, Health health, SpellTuning spells)
    {
        Ensure.ThrowIfNull(ids);
        Ensure.ThrowIfNull(ownerBody);
        Ensure.ThrowIfNull(collision);
        Ensure.ThrowIfNull(combat);
        _spellHealth = health;
        _spellTuning = spells.Validate();
        _spellPosition = () => ownerBody.WorldObject.Position;
        _energy = _spellTuning.StartingEnergy;

        _melee = new PlayerMelee(ids, ownerBody, ownerFaction, targetLayer, combat,
            duration => MeleeAttackStarted?.Invoke(duration), Publish,
            duration => DownAttackStarted?.Invoke(duration), overlapsSpikes,
            hero);
        _gun = new Gun(ids, ownerBody, collision, worldLayer, targetLayer,
            ownerFaction, combat, () => ShotStarted?.Invoke(), Publish, muzzle, hero.Shot,
            _spellTuning.ShotChargeSeconds, _spellTuning.ShotRecoverySeconds,
            () => SpendEnergy(_spellTuning.ShotCost));
    }

    public event Action<WeaponEvent>? WeaponOccurred;
    private void Publish(WeaponEvent occurrence) => WeaponOccurred?.Invoke(occurrence);
    public GunState CaptureWeaponState() => _gun.CaptureState();
    public HeroWeapon EquippedWeapon => _melee.Equipped;
    public void EquipWeapon(HeroWeapon weapon) => _melee.Equip(weapon);
    public AttackState CaptureActionState() => _melee.IsAttackActive
        ? _melee.CaptureActionState() : _gun.CaptureActionState();

    public event Action<float>? MeleeAttackStarted;
    public event Action<float>? DownAttackStarted;
    public event Action? ShotStarted;

    public bool ConsumeDownAttackBounce() => _melee.ConsumeBounce();
    public bool IsChargingPrimary => _gun.IsCharging;
    public void InterruptPrimary()
    {
        _gun.CancelCharge();
        _melee.Reset();
        CancelHealing();
        _healNeedsRelease = true;
    }

    public bool IsMeleeAttackActive => _melee.IsAttackActive;

    public IEnumerable<SpatialObject2D> GetActiveAttackHitboxes()
    {
        foreach (var hitbox in _melee.ActiveHitboxes)
        {
            yield return hitbox;
        }

        foreach (var hitbox in _gun.ActiveHitboxes)
        {
            yield return hitbox;
        }
    }

    public IEnumerable<SpatialObject2D> GetActiveSwordHitboxes() =>
        EquippedWeapon == HeroWeapon.Sword ? _melee.ActiveHitboxes : [];

    public void BeginFrame(float deltaSeconds)
    {
        _melee.BeginFrame(deltaSeconds);
        _gun.BeginFrame(deltaSeconds);
    }

    public void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        RechargeEnergy(deltaSeconds);
        _melee.UpdateAfterPhysics(deltaSeconds, facing);
        _gun.UpdateAfterPhysics(deltaSeconds, facing);
        UpdateHealing(deltaSeconds);
    }

    public void Reset()
    {
        _melee.Reset();
        _gun.Reset();
        CancelHealing();
        _healNeedsRelease = true;
        _energy = _spellTuning.StartingEnergy;
        _energyRecharge = 0;
    }

    public float UsePrimary(float facing) => SpellBusy ? facing : _melee.Use(facing);

    public float UseDownwardPrimary(float facing) => SpellBusy ? facing : _melee.UseDownward(facing);
}
