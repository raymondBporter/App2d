using App2d.Animation;
using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Validation;
using App2d.Simulation.Player;
using App2d.Views.Audio;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>When an equipped weapon is drawn in the character's hand rather than stowed on the body.</summary>
internal enum WeaponPresence
{
    /// <summary>In hand while its action or draw runs; stowed on the body otherwise.</summary>
    WhileActive,
    /// <summary>Drawn and put away at the clip's draw/sheathe markers, staying out through combo recovery.</summary>
    Sheathed,
    /// <summary>Kept on the arm at rest and raised to guard or bash.</summary>
    AlwaysInHand,
    /// <summary>Hidden inside its carrier until a throw clip grabs and releases it.</summary>
    DrawnFromCarrier,
    /// <summary>Bare hands: no separate prop is stowed or drawn.</summary>
    Unarmed,
}

/// <summary>Where a weapon mounts in each hand, where it rides when stowed, and how it is presented.</summary>
internal sealed record WeaponRig(
    MountId RightHand,
    MountId LeftHand,
    MountId Stow = MountId.None,
    MountId StowBehind = MountId.None,
    WeaponHand PreferredHand = WeaponHand.Left,
    WeaponPresence Presence = WeaponPresence.WhileActive,
    bool BladeTrail = false,
    string? StateSlot = null)
{
    public static readonly WeaponRig Unarmed = new(PersonSkeleton.RightHandArt, PersonSkeleton.LeftHandArt, Presence: WeaponPresence.Unarmed);
    public static readonly WeaponRig Blade = new(PersonSkeleton.SwordHand, PersonSkeleton.LeftWeaponHand, PersonSkeleton.Back, PersonSkeleton.BackView, Presence: WeaponPresence.Sheathed, BladeTrail: true);
    public static readonly WeaponRig Heavy = new(PersonSkeleton.SwordHand, PersonSkeleton.LeftWeaponHand, PersonSkeleton.Back, PersonSkeleton.BackView);
    public static readonly WeaponRig Polearm = new(PersonSkeleton.RightGrip, PersonSkeleton.LeftGrip, PersonSkeleton.SpearSling, PersonSkeleton.SpearSlingBackView);
    public static readonly WeaponRig Shield = new(PersonSkeleton.RightGrip, PersonSkeleton.LeftGrip, PersonSkeleton.Back, PersonSkeleton.BackView, PreferredHand: WeaponHand.Right, Presence: WeaponPresence.AlwaysInHand);
    public static readonly WeaponRig Bow = new(PersonSkeleton.BowHand, PersonSkeleton.LeftWeaponHand, PersonSkeleton.SpearSling, PersonSkeleton.SpearSlingBackView, PreferredHand: WeaponHand.Right, StateSlot: "bow");
    public static readonly WeaponRig Crossbow = new(PersonSkeleton.BowHand, PersonSkeleton.LeftWeaponHand, PersonSkeleton.SpearSling, PersonSkeleton.SpearSlingBackView, PreferredHand: WeaponHand.Right, StateSlot: "crossbow");
    public static readonly WeaponRig Thrown = new(PersonSkeleton.RightGrip, PersonSkeleton.LeftGrip, PersonSkeleton.Back, PersonSkeleton.BackView, Presence: WeaponPresence.DrawnFromCarrier);

    public MountId HandMount(WeaponHand hand) => hand == WeaponHand.Left ? LeftHand : RightHand;
}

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
            new(size, new(damage), Speed: projectileSpeed, Lifetime: lifetime, Gravity: gravity, Pointed: pointed, Loft: loft),
            DrawSeconds: drawSeconds ?? HumanoidClips.BowDraw.Duration,
            RecoverySeconds: recoverySeconds ?? (HumanoidClips.BowDrawAndShoot.Duration - HumanoidClips.BowDraw.Duration),
            DrawRole: drawRole,
            ShootAction: shootAction,
            WallShootAction: wallShootAction);

    /// <summary>A thrown weapon (rocks, javelins, knives, bombs) played at <paramref name="throwSpeed"/> and released on the clip's launch cue.</summary>
    public static WeaponRanged Thrown(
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
            new(size, new(damage), Speed: projectileSpeed, Lifetime: lifetime, Gravity: gravity, Pointed: pointed, Loft: loft),
            ThrowSpeed: throwSpeed,
            DrawRole: null,
            ThrowAction: throwAction);

    public void Validate()
    {
        Ensure.NotNull(Projectile);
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

/// <summary>All sound effects associated with a weapon's swings, hits, blocks, draws, and projectiles.</summary>
internal readonly record struct WeaponSounds(
    SoundEffect? Swing = null,
    SoundEffect? Hit = null,
    SoundEffect? Block = null,
    SoundEffect? Draw = null,
    SoundEffect? CancelDraw = null,
    SoundEffect? Release = null,
    SoundEffect? ProjectileImpact = null)
{
    public static readonly WeaponSounds Unarmed = new(Swing: SoundEffect.SwordSwing);
    public static readonly WeaponSounds Blade = new(Swing: SoundEffect.SwordSwing, Hit: SoundEffect.SwordHit, Block: SoundEffect.HammerImpact);
    public static readonly WeaponSounds Polearm = new(Swing: SoundEffect.SwordSwing, Hit: SoundEffect.SwordHit);
    public static readonly WeaponSounds Heavy = new(Swing: SoundEffect.SwordSwing, Hit: SoundEffect.HammerImpact);
    public static readonly WeaponSounds Shield = new(Swing: SoundEffect.ShieldSwing, Block: SoundEffect.HammerImpact);
    public static readonly WeaponSounds Bow = new(
        Draw: SoundEffect.BowDraw,
        CancelDraw: SoundEffect.BowRelax,
        Release: SoundEffect.BowRelease,
        ProjectileImpact: SoundEffect.ArrowImpact);
    public static readonly WeaponSounds ThrownBlunt = new(Release: SoundEffect.SwordSwing, ProjectileImpact: SoundEffect.HammerImpact);
    public static readonly WeaponSounds ThrownPointed = new(Release: SoundEffect.SwordSwing, ProjectileImpact: SoundEffect.ArrowImpact);
}

/// <summary>
/// What a weapon comes with, worn the whole time the weapon is equipped: a sword's sheath, a bow's quiver, the bag a
/// thrower's rocks are in. With no <see cref="Mount"/> it rides wherever the weapon is put away, as a sheath does. One that
/// <see cref="HidesWeapon"/> has the weapon inside it, out of sight until it is in a hand.
/// </summary>
internal readonly record struct WeaponCarrier(CharacterPart Part, MountId? Mount = null, bool HidesWeapon = false);

/// <summary>
/// Complete definition of a weapon or shield: its visual part, rigging, capabilities (melee, ranged, shield), and sounds.
/// Tip is measured from the grip in model units. Speed is a multiplier on the shared clip.
/// </summary>
internal sealed record WeaponDefinition(
    WeaponId Kind,
    string Id,
    string Name,
    WeaponRig Rig,
    Vector2f Tip,
    Func<MountId, ImmutableArray<Attachment>> Art) : IValidatable
{
    public string? PartKey { get; init; }
    public CharacterPart? Part { get; init; }
    public RenderGraphic Icon { get; init; } = RenderGraphic.Empty;
    public WeaponCarrier? Carrier { get; init; }
    public WeaponMelee? Melee { get; init; }
    public WeaponRanged? Ranged { get; init; }
    public WeaponShieldSpec? ShieldSpec { get; init; }
    public WeaponSounds Sounds { get; init; }
    public Func<MountId, float, Worn>? CustomWear { get; init; }
    public PartCollider? Shield { get; private set; }

    public Vector2f Guard => Part?.EffectiveGuard ?? WeaponParts.SwordGuard;
    /// <summary>Parts use an authored release anchor. Procedural weapons supply an explicit tip instead.</summary>
    public Vector2f LaunchOffset => Part is null ? Tip : Part.LaunchPoint
        ?? throw new InvalidDataException($"Ranged weapon '{Id}' needs an explicit launch point on '{Part.Name}'.");
    public int Damage => Melee?.Damage ?? Ranged?.Projectile.Strike.Damage ?? 0;
    public float Speed => Melee?.Speed ?? Ranged?.ThrowSpeed ?? 1f;
    public Projectile? Projectile => Ranged?.Projectile;
    public bool IsShield => ShieldSpec is not null;
    public bool IsDrawRanged => Ranged is { Mode: RangedMode.Draw };
    public bool IsThrown => Ranged is { Mode: RangedMode.Throw };

    /// <summary>Bind the held item once. Its animation follows the same pose on any character.</summary>
    public Worn InHand(MountId mount, float scale = 1)
    {
        if (CustomWear is not null) return CustomWear(mount, scale);
        if (Part is null) return new(Id, mount, Art(mount));
        var held = Part.Wear(mount, Id, localTransform: Similarity2D.FromScale(scale), stateSlot: Rig.StateSlot);
        return Rig.Presence == WeaponPresence.DrawnFromCarrier ? ThrownItem.Animate(held) : held;
    }

    /// <summary>The skeleton mount that holds and swings this weapon for the given hand.</summary>
    public MountId HandMount(WeaponHand hand) => Rig.HandMount(hand);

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
        if (Part is null) return character.Resolve(swing, speed);
        var weaponColliders = CharacterCollider.FromPart(Part, grip, group: "weapon");
        return character.Resolve(swing, speed, [.. weaponColliders, .. character.Colliders]);
    }

    public void Validate()
    {
        Ensure.NotNullOrWhiteSpace(Id);
        Ensure.NotNullOrWhiteSpace(Name);
        Ensure.NotNull(Rig);
        Ensure.Finite(Tip);
        Melee?.Validate();
        Ranged?.Validate();
        ShieldSpec?.Validate();

        if (Ranged is not null) Ensure.Finite(LaunchOffset);

        Shield = null;
        if (Part is null)
        {
            if (IsShield) throw new InvalidDataException($"Shield weapon '{Id}' needs a character part.");
            return;
        }
        var geometry = Part.Colliders;
        var guard = geometry.FirstOrDefault(c => c.Collision.Overlaps(Layers.GuardRole));
        if (guard.Shape is null)
        {
            if (IsShield) throw new InvalidDataException($"Shield weapon '{Id}' part '{Part.Name}' needs a Guard collider.");
            return;
        }
        if (IsShield && Melee is not null)
        {
            var attack = geometry.FirstOrDefault(c => c.Collision.Overlaps(Layers.AttackRole));
            if (attack.Shape is null) throw new InvalidDataException($"Shield weapon '{Id}' part '{Part.Name}' needs an Attack collider for its bash.");
        }
        Shield = guard;
    }
}

/// <summary>
/// Single source of truth for every player/cast weapon and shield: stats, animations, rigging, projectiles, carriers, and sounds.
/// </summary>
internal static class WeaponCatalog
{
    private sealed record Comes(string PartKey, MountId? Mount = null, bool HidesWeapon = false);

    private sealed record Entry(
        WeaponId Kind,
        string Id,
        string Name,
        WeaponRig Rig,
        string? PartKey = null)
    {
        public Comes? With { get; init; }
        public string? ProjectilePartKey { get; init; }
        public WeaponMelee? Melee { get; init; }
        public WeaponRanged? Ranged { get; init; }
        public WeaponShieldSpec? Shield { get; init; }
        public WeaponSounds Sounds { get; init; }
    }

    // =================================================================================================
    // WEAPON TUNING TABLE — Add or tune any melee weapon, shield, bow, crossbow, or thrown item here!
    // =================================================================================================
    private static readonly Entry[] Entries =
    [
        // --- Unarmed ---
        new(WeaponId.None, "punch", "Punch", WeaponRig.Unarmed)
        {
            Melee = WeaponMelee.Unarmed(damage: 1, speed: 1f),
            Sounds = WeaponSounds.Unarmed,
        },

        // --- Slashing Blades (combo + downward pogo + blade swoosh + sheath support) ---
        new(WeaponId.Sword, "sword", "Sword", WeaponRig.Blade, "weapons/sword")
        {
            With = new("props/sheath"),
            Melee = WeaponMelee.Slash(damage: 2, speed: 1f),
            Sounds = WeaponSounds.Blade,
        },
        new(WeaponId.Falchion, "falchion", "Falchion", WeaponRig.Blade, FalchionAssets.Key)
        {
            Melee = WeaponMelee.Slash(damage: 3, speed: .8f),
            Sounds = WeaponSounds.Blade,
        },

        // --- Polearms / Thrusting ---
        new(WeaponId.Spear, "spear", "Spear", WeaponRig.Polearm, "weapons/spear")
        {
            Melee = WeaponMelee.Thrust(damage: 2, speed: 1f),
            Sounds = WeaponSounds.Polearm,
        },
        new(WeaponId.ShortSpear, "short-spear", "Short spear", WeaponRig.Polearm, "weapons/short-spear")
        {
            Melee = WeaponMelee.Thrust(damage: 2, speed: 1.4f),
            Sounds = WeaponSounds.Polearm,
        },

        // --- Heavy / Overhead ---
        new(WeaponId.Axe, "axe", "Bearded axe", WeaponRig.Heavy, "weapons/axe")
        {
            Melee = WeaponMelee.Overhead(damage: 3, speed: 2.2f),
            Sounds = WeaponSounds.Blade,
        },
        new(WeaponId.Hammer, "hammer", "War hammer", WeaponRig.Heavy, "weapons/hammer")
        {
            Melee = WeaponMelee.Overhead(damage: 5, speed: 1.45f) with { Knockback = new(640f, 320f) },
            Sounds = WeaponSounds.Heavy,
        },
        new(WeaponId.WoodenClub, "wooden-club", "Wooden club", WeaponRig.Heavy, "weapons/wooden-club")
        {
            Melee = WeaponMelee.Overhead(damage: 3, speed: 1.55f),
            Sounds = WeaponSounds.Heavy,
        },

        // --- Shields (hold to guard + tap to bash) ---
        new(WeaponId.ScavengedShell, "scavenged-shell", "Scavenged shell", WeaponRig.Shield, "shields/scavenged-shell")
        {
            Shield = WeaponShieldSpec.Default,
            Melee = WeaponMelee.Bash(damage: 2, speed: 1f),
            Sounds = WeaponSounds.Shield,
        },

        // --- Drawn / Triggered Ranged (Bows & Crossbows) ---
        new(WeaponId.Bow, "bow", "Bow", WeaponRig.Bow)
        {
            With = new("props/quiver", PersonSkeleton.BodyArt),
            ProjectilePartKey = "props/arrow",
            Ranged = WeaponRanged.Draw(
                damage: 2,
                size: new(.75f, .14f),
                projectileSpeed: 24f,
                lifetime: 1.5f,
                gravity: 5f,
                pointed: true),
            Sounds = WeaponSounds.Bow,
        },
        new(WeaponId.Crossbow, "crossbow", "Crossbow", WeaponRig.Crossbow, "weapons/crossbow")
        {
            With = new("props/bolt-quiver", PersonSkeleton.BodyArt),
            ProjectilePartKey = "props/crossbow-bolt",
            Ranged = WeaponRanged.Draw(
                damage: 3,
                size: new(.72f, .17f),
                projectileSpeed: 30f,
                lifetime: 1.5f,
                gravity: 2.5f,
                pointed: true,
                drawSeconds: 0.48f,
                recoverySeconds: HumanoidClips.CrossbowShot.Duration,
                drawRole: HeroMoves.CrossbowDraw,
                shootAction: HeroCombat.CrossbowShot,
                wallShootAction: HeroCombat.CrossbowWallShot),
            Sounds = WeaponSounds.Bow,
        },
        new(WeaponId.HeavyCrossbow, "heavy-crossbow", "Heavy crossbow", WeaponRig.Crossbow, "weapons/heavy-crossbow")
        {
            With = new("props/bolt-quiver", PersonSkeleton.BodyArt),
            ProjectilePartKey = "props/heavy-crossbow-bolt",
            Ranged = WeaponRanged.Draw(
                damage: 5,
                size: new(1.05f, .28f),
                projectileSpeed: 36f,
                lifetime: 1.6f,
                gravity: 1.5f,
                pointed: true,
                drawSeconds: 0.85f,
                recoverySeconds: 0.34f,
                drawRole: HeroMoves.CrossbowDraw,
                shootAction: HeroCombat.CrossbowShot,
                wallShootAction: HeroCombat.CrossbowWallShot),
            Sounds = WeaponSounds.Bow,
        },

        // --- Thrown Ranged (windup clip + flies as the weapon's own CharacterPart) ---
        new(WeaponId.RockBag, "rock-bag", "Rock bag", WeaponRig.Thrown, "weapons/throwing-rock")
        {
            With = new("props/rock-thrower-bag", PersonSkeleton.BodyArt, HidesWeapon: true),
            Ranged = WeaponRanged.Thrown(
                damage: 2,
                throwSpeed: 2.2f,
                size: new(.36f, .36f),
                projectileSpeed: 9f,
                gravity: 15f,
                loft: 5f),
            Sounds = WeaponSounds.ThrownBlunt,
        },
        new(WeaponId.ThrowingSpears, "throwing-spears", "Throwing spears", WeaponRig.Thrown, "weapons/short-spear")
        {
            With = new("props/spear-quiver", PersonSkeleton.BodyArt, HidesWeapon: true),
            Ranged = WeaponRanged.Thrown(
                damage: 3,
                throwSpeed: 1.8f,
                size: new(.9f, .16f),
                projectileSpeed: 17f,
                gravity: 9f,
                loft: 2.5f,
                pointed: true),
            Sounds = WeaponSounds.ThrownPointed,
        },
    ];

    private static readonly Lazy<ImmutableArray<WeaponDefinition>> AllCached =
        new(() => [.. Entries.Select(item => GameResources.Shared.Get<WeaponDefinition>(item.Id))]);

    internal static void Register(GameResources resources)
    {
        foreach (var entry in Entries)
        {
            var captured = entry;
            resources.Register(captured.Id, () =>
            {
                var part = captured.PartKey is null ? null : resources.Get<CharacterPart>(captured.PartKey);
                var proceduralBow = part is null && captured.Kind == WeaponId.Bow;
                Func<MountId, ImmutableArray<Attachment>> art = part is not null
                    ? mount => [part.Bind(mount, stateSlot: captured.Rig.StateSlot)]
                    : proceduralBow ? mount => [WeaponParts.Bow(mount)] : _ => [];
                var icon = part is not null ? part.Visual : proceduralBow ? WeaponParts.BowGraphic() : RenderGraphic.Empty;
                var tip = part?.EffectiveTip ?? (proceduralBow ? WeaponParts.ArrowRest : default);
                var ranged = captured.Ranged;
                if (ranged is not null && ranged.Projectile.Part is null)
                {
                    var projectilePart = captured.ProjectilePartKey is not null
                        ? resources.Get<CharacterPart>(captured.ProjectilePartKey)
                        : ranged.Mode == RangedMode.Throw ? part : null;
                    if (projectilePart is not null)
                    {
                        ranged = ranged with { Projectile = ranged.Projectile with { Part = projectilePart } };
                    }
                }
                return new WeaponDefinition(captured.Kind, captured.Id, captured.Name, captured.Rig, tip, art)
                {
                    PartKey = captured.PartKey,
                    Part = part,
                    Icon = icon,
                    Carrier = captured.With is { } with ? new(resources.Get<CharacterPart>(with.PartKey), with.Mount, with.HidesWeapon) : null,
                    Melee = captured.Melee,
                    Ranged = ranged,
                    ShieldSpec = captured.Shield,
                    Sounds = captured.Sounds,
                    CustomWear = proceduralBow ? WeaponParts.WearBow : null,
                };
            }, nameof(WeaponCatalog));
        }
    }

    public static ImmutableArray<WeaponDefinition> All => AllCached.Value;

    public static bool IsKnown(WeaponId weapon) => GameResources.Shared.IsRegistered<WeaponDefinition>(weapon.Id);

    public static WeaponDefinition Get(WeaponId weapon) => GameResources.Shared.Get<WeaponDefinition>(weapon.Id);
}
