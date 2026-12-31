using App2d.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Weapons;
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
    WeaponRules Rules,
    string Name,
    Vector2f Tip,
    Func<MountId, ImmutableArray<Attachment>> Art) : IValidatable
{
    public WeaponId Kind => Rules.Kind;
    public string Id => Kind.Id;
    public WeaponRig Rig => Rules.Rig;
    public string? PartKey { get; init; }
    public CharacterPart? Part { get; init; }
    public RenderGraphic Icon { get; init; } = RenderGraphic.Empty;
    public WeaponCarrier? Carrier { get; init; }
    public WeaponSounds Sounds { get; init; }
    public Func<MountId, float, Worn>? CustomWear { get; init; }
    public Vector2f Guard => Part?.EffectiveGuard ?? WeaponShapes.SwordGuard;

    public bool IsShield => Rules.ShieldSpec is not null;
    public bool IsDrawRanged => Rules.IsDrawRanged;
    public bool IsThrown => Rules.Ranged is { Mode: RangedMode.Throw };
    public WeaponMelee? Melee => Rules.Melee;
    public WeaponRanged? Ranged => Rules.Ranged;
    public Projectile? Projectile => Rules.Projectile;
    public int Damage => Rules.Damage;
    public float Speed => Rules.Speed;

    /// <summary>Bind the held item once. Its animation follows the same pose on any character.</summary>
    public Worn InHand(MountId mount, float scale = 1, string? slot = null)
    {
        slot ??= Id;
        if (CustomWear is not null) return CustomWear(mount, scale) with { Name = slot, LaunchPoint = Rules.LaunchPoint * scale };
        if (Part is null) return new(slot, mount, Art(mount));
        var functional = Part with { Colliders = Rules.Colliders, LaunchPoint = Rules.LaunchPoint };
        var held = functional.Wear(mount, slot, localTransform: Similarity2D.FromScale(scale), stateSlot: Rig.StateSlot);
        return Rig.Presence == WeaponPresence.DrawnFromCarrier ? ThrownItem.Animate(held) : held;
    }

    /// <summary>The skeleton mount that holds and swings this weapon for the given hand.</summary>
    public MountId HandMount(WeaponHand hand) => Rig.HandMount(hand);

    public void Validate()
    {
        Ensure.NotNullOrWhiteSpace(Name);
        Ensure.Finite(Tip);
        if (IsShield && Part is null) throw new InvalidDataException($"Shield weapon '{Id}' needs a character part.");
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
        public ImmutableArray<PartCollider> Colliders { get; init; } = [];
        public Vector2f? LaunchPoint { get; init; }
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
            Colliders = WeaponGeometry.Sword,
            With = new("props/sheath"),
            Melee = WeaponMelee.Slash(damage: 2, speed: 1f),
            Sounds = WeaponSounds.Blade,
        },
        new(WeaponId.Falchion, "falchion", "Falchion", WeaponRig.Blade, WeaponParts.FalchionKey)
        {
            Colliders = WeaponGeometry.Falchion,
            Melee = WeaponMelee.Slash(damage: 3, speed: .8f),
            Sounds = WeaponSounds.Blade,
        },

        // --- Polearms / Thrusting ---
        new(WeaponId.Spear, "spear", "Spear", WeaponRig.Polearm, "weapons/spear")
        {
            Colliders = WeaponGeometry.Spear,
            Melee = WeaponMelee.Thrust(damage: 2, speed: 1f),
            Sounds = WeaponSounds.Polearm,
        },
        new(WeaponId.ShortSpear, "short-spear", "Short spear", WeaponRig.Polearm, "weapons/short-spear")
        {
            Colliders = WeaponGeometry.ShortSpear,
            Melee = WeaponMelee.Thrust(damage: 2, speed: 1.4f),
            Sounds = WeaponSounds.Polearm,
        },

        // --- Heavy / Overhead ---
        new(WeaponId.Axe, "axe", "Bearded axe", WeaponRig.Heavy, "weapons/axe")
        {
            Colliders = WeaponGeometry.Axe,
            Melee = WeaponMelee.Overhead(damage: 3, speed: 2.2f),
            Sounds = WeaponSounds.Blade,
        },
        new(WeaponId.Hammer, "hammer", "War hammer", WeaponRig.Heavy, "weapons/hammer")
        {
            Colliders = WeaponGeometry.Hammer,
            Melee = WeaponMelee.Overhead(damage: 5, speed: 1.45f) with { Knockback = new(640f, 320f) },
            Sounds = WeaponSounds.Heavy,
        },
        new(WeaponId.WoodenClub, "wooden-club", "Wooden club", WeaponRig.Heavy, "weapons/wooden-club")
        {
            Colliders = WeaponGeometry.WoodenClub,
            Melee = WeaponMelee.Overhead(damage: 3, speed: 1.55f),
            Sounds = WeaponSounds.Heavy,
        },

        // --- Shields (hold to guard + tap to bash) ---
        .. MetalShields.All.Select(shield => new Entry(shield.Kind, shield.Kind.Id, shield.Name, WeaponRig.Shield, shield.PartKey)
        {
            Colliders = shield.Colliders,
            Shield = WeaponShieldSpec.Default,
            Melee = WeaponMelee.Bash(damage: 2, speed: 1f),
            Sounds = WeaponSounds.Shield,
        }),

        // --- Drawn / Triggered Ranged (Bows & Crossbows) ---
        new(WeaponId.Bow, "bow", "Bow", WeaponRig.Bow)
        {
            With = new("props/quiver", PersonSkeleton.BodyArt),
            LaunchPoint = WeaponShapes.ArrowRest,
            Ranged = WeaponRanged.Draw(
                ammunition: ProjectileId.Arrow,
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
            LaunchPoint = WeaponShapes.CrossbowLaunch,
            Ranged = WeaponRanged.Draw(
                ammunition: ProjectileId.Bolt,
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
            LaunchPoint = WeaponShapes.HeavyCrossbowLaunch,
            Ranged = WeaponRanged.Draw(
                ammunition: ProjectileId.HeavyBolt,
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
            LaunchPoint = WeaponShapes.RockLaunch,
            Ranged = WeaponRanged.Thrown(
                ammunition: ProjectileId.Rock,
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
            LaunchPoint = WeaponShapes.JavelinLaunch,
            Ranged = WeaponRanged.Thrown(
                ammunition: ProjectileId.Javelin,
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

    // A short spear and a throwing spear share art. The held part uses the melee contacts.
    internal static ImmutableArray<PartCollider> PartContacts(string key) =>
        Entries.FirstOrDefault(entry => entry.PartKey == key && !entry.Colliders.IsEmpty)?.Colliders ?? [];

    internal static void Register(GameResources resources)
    {
        foreach (var entry in Entries)
        {
            var captured = entry;
            resources.Register(captured.Id, () => new WeaponRules(captured.Kind, captured.Rig)
            {
                Melee = captured.Melee,
                Ranged = captured.Ranged,
                ShieldSpec = captured.Shield,
                Colliders = captured.Colliders,
                LaunchPoint = captured.LaunchPoint
            }, nameof(WeaponCatalog));
            resources.Register(captured.Id, () =>
            {
                var part = captured.PartKey is null ? null : resources.Get<CharacterPart>(captured.PartKey);
                var proceduralBow = part is null && captured.Kind == WeaponId.Bow;
                Func<MountId, ImmutableArray<Attachment>> art = part is not null
                    ? mount => [part.Bind(mount, stateSlot: captured.Rig.StateSlot)]
                    : proceduralBow ? mount => [WeaponParts.Bow(mount)] : _ => [];
                var icon = part is not null ? part.Visual : proceduralBow ? WeaponParts.BowGraphic() : RenderGraphic.Empty;
                var tip = part?.EffectiveTip ?? (proceduralBow ? WeaponShapes.ArrowRest : default);
                var rules = resources.Get<WeaponRules>(captured.Id);
                return new WeaponDefinition(rules, captured.Name, tip, art)
                {
                    PartKey = captured.PartKey,
                    Part = part,
                    Icon = icon,
                    Carrier = captured.With is { } with ? new(resources.Get<CharacterPart>(with.PartKey), with.Mount, with.HidesWeapon) : null,
                    Sounds = captured.Sounds,
                    CustomWear = proceduralBow ? WeaponParts.WearBow : null,
                };
            }, nameof(WeaponCatalog));
        }
    }

    public static ImmutableArray<WeaponDefinition> All => AllCached.Value;
    public static IEnumerable<WeaponId> Kinds => Entries.Select(entry => entry.Kind);

    public static bool IsKnown(WeaponId weapon) => GameResources.Shared.IsRegistered<WeaponDefinition>(weapon.Id);

    public static bool HasRules(WeaponId weapon) => GameResources.Shared.IsRegistered<WeaponRules>(weapon.Id);

    public static WeaponRules Rules(WeaponId weapon) => GameResources.Shared.Get<WeaponRules>(weapon.Id);

    public static WeaponDefinition Get(WeaponId weapon) => GameResources.Shared.Get<WeaponDefinition>(weapon.Id);
}
