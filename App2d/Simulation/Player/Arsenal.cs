using App2d.Animation;
using App2d.Cast.Skeletons;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Kinematics;
using App2d.Core.Physics;
using App2d.Core.Validation;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;

namespace App2d.Simulation.Player;

public sealed partial class Arsenal
{
    private readonly PlayerMelee _melee;
    private readonly Bow _ranged;
    private readonly CollisionSystem2D _collision;
    private readonly CollisionMask _worldLayer;
    private readonly RigidBody2D _ownerBody;
    private readonly Faction _ownerFaction;
    private readonly HeroCombat _hero;
    private readonly PlayerShots _shots;
    private readonly Func<PlayerState>? _playerState;
    internal HeroDirector Director { get; }
    /// <summary>How far above their place on foot a rider's hands are. What is thrown or cast leaves from there.</summary>
    internal Func<Vector2f> SeatLift { get; set; } = () => default;
    private readonly CharacterColliders _hurtboxes;
    private HeldShield? Shield { get; set; }
    private Collider2D? _guard;
    private bool _shieldHeld;
    private readonly List<Collider2D> _hitboxes = [];

    public Arsenal(
        RigidBody2D ownerBody,
        CollisionSystem2D collision,
        CollisionMask worldLayer,
        Faction ownerFaction,
        Func<Rect2f, bool> overlapsSpikes,
        HeroCombat hero,
        Func<WeaponId, float, Vector2f> rangedLaunchPoint,
        Health health,
        SpellTuning spells,
        Func<PlayerState>? playerState = null,
        float hardLandingSpeed = 0)
    {
        Ensure.NotNull(ownerBody);
        Ensure.NotNull(collision);
        _collision = collision;
        _worldLayer = worldLayer;
        _ownerBody = ownerBody;
        _ownerFaction = ownerFaction;
        _hero = hero;
        _playerState = playerState;
        Director = new(new(hero.Character), hero.WorldUnitsPerModelUnit) { HardLandingSpeed = hardLandingSpeed };
        _spellHealth = health;
        _spellTuning = spells.Validate();
        _spellPosition = () => ownerBody.Position;
        _energy = _spellTuning.StartingEnergy;

        _melee = new PlayerMelee(collision, ownerBody, ownerFaction,
            _ => Director.ResetContact(), Publish,
            _ => Director.ResetContact(), overlapsSpikes,
            hero, Throw, Director.PoseForHit);
        // Arrows, bolts, and thrown items fly together; each launch carries the weapon it came from.
        _shots = new(collision, ownerBody.EntityId, worldLayer, hero.WorldUnitsPerModelUnit,
            (position, pointed, weapon, _) => Publish(new ShotLanded(position, pointed) { Weapon = weapon }));
        _ranged = new(
            (weapon, projectile, from, facing) => _shots.Launch(projectile, ownerBody.Position, from, facing, weapon),
            rangedLaunchPoint,
            _spellPosition,
            Director.ResetContact,
            Publish);
        _energyBolts = new(collision, ownerBody.EntityId, worldLayer, hero.WorldUnitsPerModelUnit,
            (position, _, _) => Publish(new EnergyBoltImpact(position)));
        _fireballs = new(collision, ownerBody.EntityId, worldLayer, hero.WorldUnitsPerModelUnit,
            (position, _, _) => Publish(new FireballImpact(position)));
        _explodes = new(collision, ownerBody.EntityId, ownerFaction, worldLayer, hero, _spellTuning, Publish);
        _meteors = new(collision, ownerBody.EntityId, ownerFaction, worldLayer, _spellTuning, Publish);
        _energyBoltProjectile = hero.BlastProjectile with { Strike = new(_spellTuning.EnergyBoltDamage) };
        _fireballProjectile = hero.BlastProjectile with { Size = new(.36f, .36f), Strike = new(_spellTuning.FireballDamage), Speed = 23f, Lifetime = 1.0f };
        _lightningAttack = new(ownerBody.EntityId, ownerFaction) { Damage = _spellTuning.LightningDamage };
        _flamestrikeAttack = new(ownerBody.EntityId, ownerFaction) { Damage = _spellTuning.FlamestrikeDamage };
        _blastLaunchPoint = hero.BlastLaunchPoint();
        _hurtboxes = new(hero.Character, collision, ownerBody.EntityId, hero.WorldUnitsPerModelUnit, side: ownerFaction, includedRoles: Layers.HurtRole);
        BindEquipment();
        SyncPose(0, ownerBody.IsMirrored ? -1f : 1f);
    }

    public event Action<WeaponEvent>? WeaponOccurred;
    private void Publish(WeaponEvent occurrence) => WeaponOccurred?.Invoke(occurrence);
    public BowState CaptureWeaponState() => _ranged.CaptureState();
    /// <summary>The projectiles and thrown items the player has launched that are still in flight.</summary>
    public IReadOnlyList<Shot> Shots => _shots.Flying;
    public WeaponLoadout Weapons { get; private set; } = WeaponLoadout.Starting;
    public Collider2D? ActiveGuard { get; private set; }
    public WeaponId GuardWeapon => Shield?.Weapon ?? WeaponId.None;
    public float? ShieldSpeedMultiplier => Shield is { } shield ? WeaponCatalog.Rules(shield.Weapon).ShieldSpec?.MoveSpeedMultiplier : null;
    public bool IsGuarding { get; private set; }
    public bool IsHoldingShield => _shieldHeld;

    public void EquipWeapons(WeaponLoadout weapons)
    {
        if (Weapons == weapons) return;
        if (!WeaponCatalog.HasRules(weapons.Left) || !WeaponCatalog.HasRules(weapons.Right) ||
            (weapons.Left == weapons.Right && !weapons.Left.IsNone))
        {
            throw new ArgumentOutOfRangeException(nameof(weapons));
        }

        _melee.Reset();
        _ranged.CancelCharge();
        _shieldHeld = false;
        IsGuarding = false;
        Weapons = weapons;
        if (_guard is not null) _collision.RemoveCollider(_guard);
        _guard = ActiveGuard = null;
        BindEquipment();
        SyncPose(0, _ownerBody.IsMirrored ? -1f : 1f);
    }

    public AttackState CaptureActionState() => _melee.IsAttackActive
        ? _melee.CaptureActionState() : _ranged.CaptureActionState();

    public bool ConsumeDownAttackBounce() => _melee.ConsumeBounce();
    public bool IsDrawingBow => _ranged.IsCharging;
    public WeaponId DrawingWeapon => _ranged.ChargingWeapon;
    public float DrawProgress => _ranged.ChargeProgress;

    public void InterruptActions(bool includeReadySpell = true)
    {
        _ranged.CancelCharge();
        _melee.Reset();
        _shieldHeld = false;
        IsGuarding = false;
        DisableGuard();
        if (IsCasting || includeReadySpell) CancelCast();
        _healNeedsReleaseMask = AllSpellSlotsMask;
    }

    public bool IsMeleeAttackActive => _melee.IsAttackActive;

    /// <summary>
    /// Every hit box showing now: the swing's, the shots' and the spells'. This and <see cref="GetActiveSwordHitboxes"/> fill
    /// the one list the arsenal keeps, so what either returns holds until the next call to either.
    /// </summary>
    public IReadOnlyList<Collider2D> GetActiveAttackHitboxes()
    {
        _hitboxes.Clear();
        _melee.AppendActiveHitboxes(_hitboxes);
        _shots.AppendActiveHitboxes(_hitboxes);
        _energyBolts.AppendActiveHitboxes(_hitboxes);
        _fireballs.AppendActiveHitboxes(_hitboxes);
        _explodes.Shots.AppendActiveHitboxes(_hitboxes);
        return _hitboxes;
    }

    /// <summary>The swing's hit boxes that cut, such as grass.</summary>
    public IReadOnlyList<Collider2D> GetActiveSwordHitboxes()
    {
        _hitboxes.Clear();
        _melee.AppendActiveHitboxes(_hitboxes, swordsOnly: true);
        return _hitboxes;
    }

    public void BeginFrame(float deltaSeconds)
    {
        _ranged.BeginFrame(deltaSeconds);
    }

    public void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        AdvanceWeapons(deltaSeconds, facing);
        ResolveCast(facing);
    }

    internal void AdvanceWeapons(float deltaSeconds, float facing)
    {
        RechargeEnergy(deltaSeconds);
        _shots.Update(deltaSeconds);
        _melee.UpdateAfterPhysics(deltaSeconds, facing);
        _ranged.UpdateAfterPhysics(deltaSeconds, facing);
        _energyBolts.Update(deltaSeconds);
        _fireballs.Update(deltaSeconds);
        _explodes.Shots.Update(deltaSeconds);
        if (IsCasting) _castElapsed += deltaSeconds;
        SyncPose(deltaSeconds, facing);
    }

    public void Reset()
    {
        _melee.Reset();
        _ranged.Reset();
        _shots.Reset();
        _energyBolts.Reset();
        _fireballs.Reset();
        _explodes.Reset();
        _meteors.Reset();
        _shieldHeld = false;
        IsGuarding = false;
        DisableGuard();
        Director.Reset();
        _hurtboxes.SyncPassive(Director.Animator.Pose, _spellHealth.IsAlive);
        CancelCast();
        _healNeedsReleaseMask = AllSpellSlotsMask;
        _energy = _spellTuning.StartingEnergy;
        _energyRecharge = 0;
    }

    public void SetShieldInput(PlayerCommand command, bool canGuard)
    {
        if (Shield is not { } shield || !canGuard || IsCasting || IsDrawingBow || !_spellHealth.IsAlive)
        {
            _shieldHeld = false;
            IsGuarding = false;
            return;
        }
        _shieldHeld = (Weapons.Left == shield.Weapon && command.LeftWeaponHeld) ||
            (Weapons.Right == shield.Weapon && command.RightWeaponHeld);
        var swingingShield = _melee.IsAttackActive && _melee.CaptureActionState().Weapon == shield.Weapon;
        IsGuarding = _shieldHeld && !swingingShield;
    }

    public void SetBowInput(PlayerCommand command, bool canShoot)
    {
        _ranged.SetInput(Weapons, command, canShoot && !IsCasting && !_melee.IsAttackActive);
    }

    public void UseWeapon(WeaponHand hand, float facing, bool downward = false)
    {
        var weapon = Weapons[hand];
        var item = WeaponCatalog.Rules(weapon);
        if (item.Ranged is { Mode: RangedMode.Draw } draw) _ranged.Use(weapon, hand, draw, facing);
        else if (!IsCasting && !RangedBusy) _melee.Use(weapon, hand, facing, downward);
    }

    /// <summary>What a ranged weapon launches.</summary>
    private static Projectile Launched(WeaponId weapon) => WeaponCatalog.Rules(weapon).Projectile ?? throw new InvalidDataException($"Weapon '{weapon}' launches nothing.");

    private void Throw(ThrowProfile toss, float facing)
    {
        var owner = _ownerBody.Position;
        var point = toss.LaunchPoint;
        var from = owner + new Vector2f(facing * point.X, point.Y) + SeatLift();
        Publish(new WeaponThrown(from) { Weapon = toss.Weapon });
        _shots.Launch(Launched(toss.Weapon), owner, from, facing, toss.Weapon);
    }

    private void BindEquipment()
    {
        Shield = EquipShield(Weapons.Left, PersonSkeleton.LeftGrip) ?? EquipShield(Weapons.Right, PersonSkeleton.RightGrip);
        Director.EquipmentStance = Shield is { } shield ? shield.Stance : null;
    }

    private HeldShield? EquipShield(WeaponId weapon, MountId grip) =>
        WeaponCatalog.Rules(weapon).Shield is { } shape ? new(weapon, grip, shape, _hero.Character.Skeleton) : null;

    internal void SyncPose(float deltaSeconds, float facing)
    {
        var swingingGuardWeapon = Shield is { } equipped && _melee.IsAttackActive && _melee.CaptureActionState().Weapon == equipped.Weapon;
        IsGuarding = _shieldHeld && !swingingGuardWeapon;
        var state = _playerState?.Invoke() ?? new PlayerState
        {
            Position = _ownerBody.Position,
            LinearVelocity = _ownerBody.LinearVelocity,
            IsGrounded = true,
            HitPoints = _spellHealth.Current,
            MaximumHitPoints = _spellHealth.Maximum,
            IsDrawingBow = IsDrawingBow,
            DrawingWeapon = DrawingWeapon,
            DrawProgress = DrawProgress,
            IsGuarding = IsGuarding,
            Action = CaptureActionState(),
            Spells = CaptureSpellState(),
            Weapons = Weapons
        };
        Director.Step(state with { Facing = facing, IsGuarding = IsGuarding, DrawingWeapon = DrawingWeapon, DrawProgress = DrawProgress },
            state.IsMounted ? _hero.FeetUnder(state.Seat) : _hero.Feet(state.Position), deltaSeconds);
        _hurtboxes.SyncPassive(Director.Animator.Pose, _spellHealth.IsAlive);
        var contactPose = _melee.SyncHitboxes();
        if (Shield is not { } shield || !_spellHealth.IsAlive)
        {
            DisableGuard();
            return;
        }

        var bashLive = _melee.ContactWeapon == shield.Weapon;
        var guardActive = bashLive || (_shieldHeld && (!swingingGuardWeapon || _melee.PastDamageWindow));
        if (guardActive)
        {
            var guard = shield.Guard;
            _guard ??= CharacterSensors.Register(_collision, guard, Layers.GuardRole, _ownerBody.EntityId, _ownerFaction);
            _guard.Pose = guard.Place(bashLive && contactPose is not null ? contactPose : Director.Animator.Pose, _hero.WorldUnitsPerModelUnit);
            _guard.IsEnabled = true;
            ActiveGuard = _guard;
        }
        else
        {
            DisableGuard();
        }
    }

    private void DisableGuard()
    {
        _guard?.IsEnabled = false;
        ActiveGuard = null;
    }
}
