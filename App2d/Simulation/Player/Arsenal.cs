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
        var bullets = new PlayerProjectiles(ids, collision, worldLayer, targetLayer, ownerFaction, combat,
            hero.Projectile("shoot"), (position, id) => Publish(new BulletImpact(position, id)));
        _gun = new(bullets, muzzle, _spellPosition,
            spells.ShotChargeSeconds, spells.ShotRecoverySeconds, () => SpendEnergy(spells.ShotCost),
            () => ShotStarted?.Invoke(), Publish);
        _blasts = new(ids, collision, worldLayer, targetLayer, ownerFaction, combat,
            hero.Projectile(HeroCombat.EnergyBlast), (position, _) => Publish(new EnergyBlastImpact(position)));
        _blastOrigin = hero.BlastOrigin();
    }

    public event Action<WeaponEvent>? WeaponOccurred;
    private void Publish(WeaponEvent occurrence) => WeaponOccurred?.Invoke(occurrence);
    public GunState CaptureWeaponState() => _gun.CaptureState();
    public WeaponLoadout Weapons { get; private set; } = WeaponLoadout.Starting;
    public void EquipWeapons(WeaponLoadout weapons)
    {
        if (Weapons == weapons) return;
        if (!Enum.IsDefined(weapons.Left) || !Enum.IsDefined(weapons.Right) ||
            (weapons.Left == weapons.Right && weapons.Left != HeroWeapon.None))
            throw new ArgumentOutOfRangeException(nameof(weapons));
        _melee.Reset();
        _gun.CancelCharge();
        Weapons = weapons;
    }
    public AttackState CaptureActionState() => _melee.IsAttackActive
        ? _melee.CaptureActionState() : _gun.CaptureActionState();

    public event Action<float>? MeleeAttackStarted;
    public event Action<float>? DownAttackStarted;
    public event Action? ShotStarted;

    public bool ConsumeDownAttackBounce() => _melee.ConsumeBounce();
    public bool IsChargingGun => _gun.IsCharging;
    public void InterruptActions()
    {
        _gun.CancelCharge();
        _melee.Reset();
        CancelCast();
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
        foreach (var hitbox in _blasts.ActiveHitboxes) yield return hitbox;
    }

    public IEnumerable<SpatialObject2D> GetActiveSwordHitboxes() => _melee.SwordHitboxes;

    public void BeginFrame(float deltaSeconds)
    {
        _melee.BeginFrame(deltaSeconds);
        _gun.BeginFrame(deltaSeconds);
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
        _gun.UpdateAfterPhysics(deltaSeconds, facing);
        _blasts.Update(deltaSeconds);
        if (_cast != Cast.None) _castElapsed += deltaSeconds;
    }

    public void Reset()
    {
        _melee.Reset();
        _gun.Reset();
        _blasts.Reset();
        CancelCast();
        _healNeedsRelease = true;
        _energy = _spellTuning.StartingEnergy;
        _energyRecharge = 0;
    }

    public void SetPistolInput(PlayerCommand command, bool canShoot)
    {
        var held = (Weapons.Left == HeroWeapon.Pistol && command.LeftWeaponHeld) ||
            (Weapons.Right == HeroWeapon.Pistol && command.RightWeaponHeld);
        _gun.SetInput(held, canShoot && _cast == Cast.None && !_melee.IsAttackActive && _energy >= _spellTuning.ShotCost);
    }

    public float UseWeapon(WeaponHand hand, float facing, bool downward = false)
    {
        var weapon = Weapons[hand];
        if (weapon == HeroWeapon.Pistol) return _gun.Use(facing);
        return SpellBusy ? facing : _melee.Use(weapon, hand, facing, downward);
    }
}
