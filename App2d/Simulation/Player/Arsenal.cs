using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Physics;
using App2d.Core.Validation;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

public sealed partial class Arsenal
{
    private readonly PlayerMelee _melee;
    private readonly Bow _bow;
    private readonly CollisionSystem2D _collision;
    private readonly RigidBody2D _ownerBody;
    private readonly Faction _ownerFaction;
    private readonly HeroCombat _hero;
    private readonly Dictionary<WeaponId, Collider2D> _guards = [];
    private readonly List<Collider2D> _hitboxes = [];

    public Arsenal(EntityIdAllocator2D ids, RigidBody2D ownerBody, CollisionSystem2D collision, CollisionMask worldLayer, Faction ownerFaction, Func<Rect2f, bool> overlapsSpikes, HeroCombat hero, Func<float, Vector2f> muzzle, Health health, SpellTuning spells)
    {
        Ensure.ThrowIfNull(ids);
        Ensure.ThrowIfNull(ownerBody);
        Ensure.ThrowIfNull(collision);
        _collision = collision;
        _ownerBody = ownerBody;
        _ownerFaction = ownerFaction;
        _hero = hero;
        _spellHealth = health;
        _spellTuning = spells.Validate();
        _spellPosition = () => ownerBody.Position;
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
    public Collider2D? ActiveGuard { get; private set; }
    public void EquipWeapons(WeaponLoadout weapons)
    {
        if (Weapons == weapons) return;
        if (!WeaponCatalog.IsKnown(weapons.Left) || !WeaponCatalog.IsKnown(weapons.Right) ||
            (weapons.Left == weapons.Right && !weapons.Left.IsNone))
        {
            throw new ArgumentOutOfRangeException(nameof(weapons));
        }

        _melee.Reset();
        _bow.CancelCharge();
        Weapons = weapons;
        SyncGuard(_ownerBody.IsMirrored ? -1f : 1f);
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
    public IReadOnlyList<Collider2D> GetActiveAttackHitboxes()
    {
        _hitboxes.Clear();
        _melee.AppendActiveHitboxes(_hitboxes);
        _bow.AppendActiveHitboxes(_hitboxes);
        _blasts.AppendActiveHitboxes(_hitboxes);
        return _hitboxes;
    }

    /// <summary>The swing's hit boxes that cut, such as grass.</summary>
    public IReadOnlyList<Collider2D> GetActiveSwordHitboxes()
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
        SyncGuard(facing);
    }

    public void Reset()
    {
        _melee.Reset();
        _bow.Reset();
        _blasts.Reset();
        DisableGuards();
        CancelCast();
        _healNeedsRelease = true;
        _energy = _spellTuning.StartingEnergy;
        _energyRecharge = 0;
    }

    public void SetBowInput(PlayerCommand command, bool canShoot)
    {
        var held = (Weapons.Left == WeaponId.Bow && command.LeftWeaponHeld) ||
            (Weapons.Right == WeaponId.Bow && command.RightWeaponHeld);
        _bow.SetInput(held, canShoot && _cast == Cast.None && !_melee.IsAttackActive && _energy >= _spellTuning.ShotCost);
    }

    public float UseWeapon(WeaponHand hand, float facing, bool downward = false)
    {
        var weapon = Weapons[hand];
        if (weapon == WeaponId.Bow) return _bow.Use(facing);
        return SpellBusy ? facing : _melee.Use(weapon, hand, facing, downward);
    }

    private void SyncGuard(float facing)
    {
        Collider2D? live = null;
        if (_spellHealth.IsAlive)
        {
            var shield = _hero.TryGetGuard(Weapons.Left, out var guard) ? Weapons.Left
                : _hero.TryGetGuard(Weapons.Right, out guard) ? Weapons.Right
                : WeaponId.None;
            // Swinging the shield opens its guard until the bash finishes; swinging the other hand's weapon keeps it up.
            if (!shield.IsNone && !(_melee.IsAttackActive && _melee.CaptureActionState().Weapon == shield))
            {
                var stance = (facing < 0f ? guard.LeftPose : guard.RightPose).Translated(_ownerBody.Position);
                if (!_guards.TryGetValue(shield, out live))
                {
                    live = _collision.AddCollider(guard.Shape, stance, ColliderMobility2D.Dynamic);
                    live.IsSensor = true;
                    live.EntityId = _ownerBody.EntityId;
                    live.CollisionLayer = _ownerFaction == Faction.Player ? Layers.PlayerGuard : Layers.EnemyGuard;
                    live.CollisionMask = _ownerFaction == Faction.Player ? Layers.EnemyAttack : Layers.PlayerAttack;
                    _guards.Add(shield, live);
                }
                else
                {
                    live.Pose = stance;
                }
            }
        }

        ActiveGuard = live;
        foreach (var collider in _guards.Values)
        {
            collider.IsEnabled = ReferenceEquals(collider, live);
        }
    }

    private void DisableGuards()
    {
        ActiveGuard = null;
        foreach (var collider in _guards.Values) collider.IsEnabled = false;
    }
}
