using App2d.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Validation;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>Broad melee motion family, used by hero action selection and enemy weapon builders.</summary>
internal enum MeleeStyle { Unarmed, Slash, Thrust, Overhead, Bash }

/// <summary>Melee capability and tuning for a weapon (including a shield's bash).</summary>
internal sealed record WeaponMelee(
    MeleeStyle Style,
    int Damage,
    float Speed = 1f,
    string? Action = null,
    string? DownAction = null,
    bool Combo = false,
    bool Cuts = false,
    WeaponHand AuthoredHand = WeaponHand.Right) : IValidatable
{
    public Vector2f Knockback { get; init; } = new(520f, 285f);
    public Vector2f DownKnockback { get; init; } = new(0f, -285f);

    public static WeaponMelee Unarmed(int damage = 1, float speed = 1f) =>
        new(MeleeStyle.Unarmed, damage, speed);

    public static WeaponMelee Slash(int damage, float speed = 1f, string action = "attack", string? downAction = HeroCombat.DownAttack) =>
        new(MeleeStyle.Slash, damage, speed, Action: action, DownAction: downAction, Combo: true, Cuts: true);

    public static WeaponMelee Thrust(int damage, float speed = 1f, string action = HeroCombat.SpearThrust) =>
        new(MeleeStyle.Thrust, damage, speed, Action: action);

    public static WeaponMelee Overhead(int damage, float speed = 1f, string action = HeroCombat.Overhead) =>
        new(MeleeStyle.Overhead, damage, speed, Action: action);

    public static WeaponMelee Bash(int damage, float speed = 1f, string action = HeroCombat.ShieldBash) =>
        new(MeleeStyle.Bash, damage, speed, Action: action, AuthoredHand: WeaponHand.Left);

    public void Validate()
    {
        Ensure.NonNegative(Damage);
        Ensure.Positive(Speed);
        Ensure.Finite(Knockback);
        Ensure.Finite(DownKnockback);
        if (Style != MeleeStyle.Unarmed) Ensure.NotNullOrWhiteSpace(Action);
    }
}

/// <summary>How a ranged weapon delivers its projectile: drawn/triggered like a bow or crossbow, or hurled with a windup throw.</summary>
internal enum RangedMode { Draw, Throw }

/// <summary>Ranged capability and projectile tuning shared across bows, crossbows, and thrown weapons.</summary>
internal sealed record WeaponRanged(
    RangedMode Mode,
    Projectile Projectile,
    float DrawSeconds = 0f,
    float RecoverySeconds = .2f,
    float ThrowSpeed = 1f,
    string? DrawRole = HeroMoves.BowDraw,
    string ShootAction = HeroCombat.Shoot,
    string WallShootAction = HeroCombat.WallShot,
    string ThrowAction = HeroCombat.Throw) : IValidatable
{
    /// <summary>A bow- or crossbow-style weapon: hold for <paramref name="drawSeconds"/> (0 for instant trigger) then fire into <paramref name="recoverySeconds"/>.</summary>
    public static WeaponRanged Draw(
        ProjectileId ammunition,
        int damage,
        Vector2f size,
        float projectileSpeed,
        float lifetime = 1.5f,
        float gravity = 0f,
        float loft = 0f,
        bool pointed = true,
        float? drawSeconds = null,
        float? recoverySeconds = null,
        string? drawRole = HeroMoves.BowDraw,
        string shootAction = HeroCombat.Shoot,
        string wallShootAction = HeroCombat.WallShot) =>
        new(
            RangedMode.Draw,
            new(size, new(damage), Speed: projectileSpeed, Lifetime: lifetime, Gravity: gravity, Pointed: pointed, Loft: loft) { Id = ammunition },
            DrawSeconds: drawSeconds ?? HumanoidClips.BowDraw.Duration,
            RecoverySeconds: recoverySeconds ?? (HumanoidClips.BowDrawAndShoot.Duration - HumanoidClips.BowDraw.Duration),
            DrawRole: drawRole,
            ShootAction: shootAction,
            WallShootAction: wallShootAction);

    /// <summary>A thrown weapon (rocks, javelins, knives, bombs) played at <paramref name="throwSpeed"/> and released on the clip's launch cue.</summary>
    public static WeaponRanged Thrown(
        ProjectileId ammunition,
        int damage,
        float throwSpeed,
        Vector2f size,
        float projectileSpeed,
        float lifetime = 3f,
        float gravity = 0f,
        float loft = 0f,
        bool pointed = false,
        string throwAction = HeroCombat.Throw) =>
        new(
            RangedMode.Throw,
            new(size, new(damage), Speed: projectileSpeed, Lifetime: lifetime, Gravity: gravity, Pointed: pointed, Loft: loft) { Id = ammunition },
            ThrowSpeed: throwSpeed,
            DrawRole: null,
            ThrowAction: throwAction);

    public void Validate()
    {
        Ensure.NotNull(Projectile);
        Ensure.NotNullOrWhiteSpace(Projectile.Id.Name);
        if (Mode == RangedMode.Draw)
        {
            Ensure.NonNegative(DrawSeconds);
            Ensure.Positive(RecoverySeconds);
            Ensure.NotNullOrWhiteSpace(ShootAction);
            Ensure.NotNullOrWhiteSpace(WallShootAction);
        }
        else
        {
            Ensure.Positive(ThrowSpeed);
            Ensure.NotNullOrWhiteSpace(ThrowAction);
        }
    }
}

/// <summary>Defensive tuning for an active shield.</summary>
internal sealed record WeaponShieldSpec(
    float? MoveSpeedMultiplier = null,
    float BlockFraction = 1f,
    float KnockbackScale = .35f) : IValidatable
{
    public static readonly WeaponShieldSpec Default = new();

    public void Validate()
    {
        if (MoveSpeedMultiplier is { } move) Ensure.InRange(move, 0f, 1f, bounds: RangeBounds.OpenClosed);
        Ensure.InRange(BlockFraction, 0f, 1f);
        Ensure.NonNegative(KnockbackScale);
    }
}

/// <summary>Playable weapon data. Only functional geometry and skeleton mounts are needed to resolve an attack.</summary>
internal sealed record WeaponRules(WeaponId Kind, WeaponRig Rig) : IValidatable
{
    public WeaponMelee? Melee { get; init; }
    public WeaponRanged? Ranged { get; init; }
    public WeaponShieldSpec? ShieldSpec { get; init; }
    public ImmutableArray<PartCollider> Colliders { get; init; } = [];
    public Vector2f? LaunchPoint { get; init; }
    public Vector2f LaunchOffset => LaunchPoint ?? throw new InvalidDataException($"Ranged weapon '{Kind}' needs an explicit launch point.");
    public PartCollider? Shield { get; private set; }
    public int Damage => Melee?.Damage ?? Ranged?.Projectile.Strike.Damage ?? 0;
    public float Speed => Melee?.Speed ?? Ranged?.ThrowSpeed ?? 1f;
    public Projectile? Projectile => Ranged?.Projectile;
    public bool IsDrawRanged => Ranged is { Mode: RangedMode.Draw };
    public MountId HandMount(WeaponHand hand) => Rig.HandMount(hand);

    public void Validate()
    {
        Ensure.NotNull(Rig);
        Melee?.Validate();
        Ranged?.Validate();
        ShieldSpec?.Validate();
        if (Ranged is not null) Ensure.Finite(LaunchOffset);
        foreach (var collider in Colliders) collider.Validate();

        var guard = Colliders.FirstOrDefault(c => c.Collision.Overlaps(Layers.GuardRole));
        Shield = guard.Shape is null ? null : guard;
        if (ShieldSpec is null) return;
        if (Shield is null) throw new InvalidDataException($"Shield weapon '{Kind}' needs a Guard collider.");
        if (Melee is not null && !Colliders.Any(c => c.Collision.Overlaps(Layers.AttackRole)))
            throw new InvalidDataException($"Shield weapon '{Kind}' needs an Attack collider for its bash.");
    }

    /// <summary>Bind an equipped melee action once, independently of how the character is controlled.</summary>
    public ResolvedAction ResolveMelee(Combatant character, CharacterAction swing, MountId grip)
    {
        if (swing.Hits.IsDefaultOrEmpty)
            throw new InvalidDataException($"'{character.Name}' action '{swing.Name}' needs at least one hit.");
        var damage = Damage;
        var speed = Speed;
        var cuts = Melee?.Cuts ?? false;
        // Equipment sets weapon geometry on the grip mount and damage/impact on the primary hit group.
        var group = swing.Hits[0].Group;
        if (swing.Hits.Any(hit => hit.Group == group && (hit.Strike.Damage != damage || hit.Strike.Sword != cuts)))
        {
            swing = swing with
            {
                Hits = [.. swing.Hits.Select(hit => hit.Group == group
                    ? hit with { Strike = hit.Strike with { Damage = damage, Sword = cuts } }
                    : hit)]
            };
        }
        if (Colliders.IsEmpty) return character.Resolve(swing, speed);
        var mounted = Colliders.Select(c => CharacterCollider.OnMount(c, grip, "weapon"));
        return character.Resolve(swing, speed, [.. mounted, .. character.Colliders]);
    }
}
