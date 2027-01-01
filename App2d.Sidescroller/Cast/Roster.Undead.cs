using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors;
using App2d.Core.Kinematics;
using App2d.Core.Library.Equipment.Armor;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Simulation.Player;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

namespace App2d.Cast;

public static partial class Roster
{
    private const string GhostKey = "ghost";
    public static EnemyType Ghost => ResolveEnemy(GhostKey);

    private static EnemyType CreateGhost()
    {
        var character = new Combatant
        {
            Name = GhostKey,
            Skeleton = GhostRig.Skeleton,
            Movement = Rectangle2D.FromSize(.66f, 1.8f, new(0, .9f)),
            Body = GhostRig.Body,
            Colliders =
            [
                CharacterCollider.OnMount("sheet", Layers.HurtRole, Ellipse2D.Create(new(.4f, .76f), new(0, 1.08f)), GhostRig.Sheet),
                CharacterCollider.OnMount("sleeve", Layers.AttackRole, Ellipse2D.Create(new(.24f, .19f)), GhostRig.Hand),
            ],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = GhostRig.Float,
                [CharacterAnimator.Walk] = GhostRig.Float,
                [CharacterAnimator.Death] = GhostRig.Collapse,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, GhostRig.Cast),
                new(CharacterAnimator.CloseAttack, GhostRig.Swipe)
                {
                    Hits = [Hit("swipe", GhostRig.Swipe, "strike", "recover", "sleeve", new(2))],
                },
            ],
        };
        return new("Ghost", character, new()
        {
            Range = 7.5f, MeleeRange = 1.08f, WalkSpeed = 2f, Cooldown = 1.15f, RespectTerrain = true,
            RetreatRange = 3.2f, RetreatSeconds = .68f, RetreatPause = .12f,
        })
        {
            Spells = [SpellCatalog.Get(SpellId.MagicDart), SpellCatalog.Get(SpellId.Curse), SpellCatalog.Get(SpellId.Fireball)],
            SpellIndex = static (random, cursed) => random.Next(100) switch
            {
                < 10 => 2, // Fireball
                < 35 when !cursed => 1, // Curse
                _ => 0, // Magic Dart
            },
            CastMount = GhostRig.Hand,
            Health = 6,
            EditorColor = new(205, 222, 255),
        };
    }

    private const string ZombieKey = "zombie", DiseasedCorpseKey = "diseased-corpse", MutantKey = "mutant",
        LichKey = "lich", SkeletonKey = "skeleton", SkeletonKnightKey = "skeleton-knight",
        SkeletonMageKey = "skeleton-mage", SkeletonMagiKey = "skeleton-magi", SkeletonArcherKey = "skeleton-archer";

    public static EnemyType Zombie => ResolveEnemy(ZombieKey);
    public static EnemyType DiseasedCorpse => ResolveEnemy(DiseasedCorpseKey);
    public static EnemyType Mutant => ResolveEnemy(MutantKey);
    public static EnemyType Lich => ResolveEnemy(LichKey);
    public static EnemyType Skeleton => ResolveEnemy(SkeletonKey);
    public static EnemyType SkeletonKnight => ResolveEnemy(SkeletonKnightKey);
    public static EnemyType SkeletonMage => ResolveEnemy(SkeletonMageKey);
    public static EnemyType SkeletonMagi => ResolveEnemy(SkeletonMagiKey);
    public static EnemyType SkeletonArcher => ResolveEnemy(SkeletonArcherKey);

    private static EnemyType CreateZombie()
    {
        var character = new Combatant
        {
            Name = ZombieKey,
            Skeleton = PersonSkeleton.Skeleton,
            Body = CreatureBodies.Zombie,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = ZombieClips.Idle,
                [CharacterAnimator.Walk] = ZombieClips.Walk,
                [CharacterAnimator.Hit] = HumanoidClips.Hit,
                [CharacterAnimator.Death] = HumanoidClips.Death,
            },
            Actions = [new(CharacterAnimator.Attack, ZombieClips.Swipe)
            {
                Hits = [Hit("swipe", ZombieClips.Swipe, "strike", "recover", "right-hand", new(1))],
            }],
            Movement = PersonBuild.Standard.Movement(),
            Colliders = PersonLegHurt(),
        };
        return new("Zombie", character, new EnemyControl
        {
            WalkSpeed = .75f, Range = .9f, Cooldown = 1.4f, RespectTerrain = true,
        })
        {
            Health = 2,
            EditorColor = new(148, 182, 108),
        };
    }

    private static EnemyType CreateDiseasedCorpse()
    {
        var character = new Combatant
        {
            Name = DiseasedCorpseKey,
            Skeleton = PersonSkeleton.Skeleton,
            Body = CreatureBodies.DiseasedCorpse,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = ZombieClips.Idle,
                [CharacterAnimator.Walk] = ZombieClips.Walk,
                [CharacterAnimator.Hit] = HumanoidClips.Hit,
                [CharacterAnimator.Death] = HumanoidClips.Death,
            },
            Actions = [new(CharacterAnimator.Attack, ZombieClips.Swipe)
            {
                Hits = [Hit("swipe", ZombieClips.Swipe, "strike", "recover", "right-hand", new(1))],
            }],
            Movement = PersonBuild.Standard.Movement(),
            Colliders = PersonLegHurt(),
        };
        return new("Diseased corpse", character, new EnemyControl
        {
            WalkSpeed = .72f, Range = .9f, Cooldown = 1.4f, RespectTerrain = true,
        })
        {
            Health = 3,
            VenomousBite = new(20, 2, "swipe"),
            EditorColor = new(100, 156, 73),
        };
    }

    private static EnemyType CreateMutant()
    {
        var character = new Combatant
        {
            Name = MutantKey,
            Skeleton = PersonSkeleton.Skeleton,
            Body = CreatureBodies.Mutant,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = HumanoidClips.Idle,
                [CharacterAnimator.Walk] = HumanoidClips.HeavyWalk,
                [CharacterAnimator.Run] = HumanoidClips.Run,
                [CharacterAnimator.Hit] = HumanoidClips.Hit,
                [CharacterAnimator.Death] = HumanoidClips.HeavyDeath,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, HumanoidClips.RightPunch)
                {
                    Hits = [Hit("fist", HumanoidClips.RightPunch, "strike", "recover", "right-hand", new(2))],
                    Cues = [Cue("swing", HumanoidClips.RightPunch, "strike", "swing")],
                    Next = "follow-up",
                },
                new("follow-up", HumanoidClips.LeftPunch)
                {
                    Hits = [Hit("fist", HumanoidClips.LeftPunch, "strike", "recover", "left-hand", new(2))],
                    Cues = [Cue("swing", HumanoidClips.LeftPunch, "strike", "swing")],
                },
            ],
            Movement = Rectangle2D.FromSize(.66f, 1.45f, new(0, .725f)),
            Colliders = PersonLegHurt(),
        };
        return new("Mutant", character, new EnemyControl
        {
            WalkSpeed = 1.25f, Range = .9f, Cooldown = 1f, Combo = 2, RespectTerrain = true,
        })
        {
            Health = 5,
            KnockbackResistance = 1.25f,
            EditorColor = new(226, 164, 141),
        };
    }

    private static EnemyType CreateLich()
    {
        var build = new PersonBuild(1, .94f, 1, .82f, .96f, LichBody.Skin);
        var swing = ScaleClip(HumanoidClips.OverheadSwing, .72f);
        var character = new Combatant
        {
            Name = LichKey,
            Skeleton = build.Skeleton(),
            Movement = build.Movement(),
            Colliders = PersonLegHurt(build.Legs, build.Width),
            Body = CreatureBodies.Lich,
            Worn = [new("weapon", SwordHand, OrcStaff.Build(Layers.AttackRole))],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = LichClips.Idle,
                [CharacterAnimator.Walk] = LichClips.Walk,
                [CharacterAnimator.Hit] = HumanoidClips.Hit,
                [CharacterAnimator.Death] = HumanoidClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, LichClips.Cast),
                new(CharacterAnimator.CloseAttack, swing)
                {
                    Hits = [Hit("staff", swing, "strike", "recover", "weapon", new(2, "hit"))],
                    Cues = [Cue("swing", swing, "strike", "swing")],
                },
            ],
        };
        return new("Lich", character, new()
        {
            Range = 8f, MeleeRange = 1.45f, WalkSpeed = .95f, Cooldown = 1.6f, RetreatRange = 2.2f, RespectTerrain = true,
        })
        {
            Health = 8,
            KnockbackResistance = 1.1f,
            Spells = SpellCatalog.Offensive,
            EditorColor = new(134, 146, 156),
        };
    }

    private static readonly (string Piece, MountId Mount)[] ScrapSlots =
    [
        ("pauldron", LeftShoulderArt), ("pauldron", RightShoulderArt),
        ("rerebrace", LeftUpperArmArt), ("rerebrace", RightUpperArmArt),
        ("vambrace", LeftForearmArt), ("vambrace", RightForearmArt),
        ("gauntlet", LeftHandArt), ("gauntlet", RightHandArt),
        ("cuisse", LeftThighArt), ("cuisse", RightThighArt),
        ("greave", LeftShinArt), ("greave", RightShinArt),
        ("fauld", HipsArt), ("cuirass", BodyArt), ("gorget", NeckArt),
    ];

    private static ImmutableArray<Attachment> ScrapArmor(GameResources resources, Random random, params ReadOnlySpan<ArmorSet> sets)
    {
        // Sample mounts without replacement. Keep the skull visible even with a full three pieces.
        var slots = ScrapSlots.ToArray();
        random.Shuffle(slots);
        var pieces = ImmutableArray.CreateBuilder<Attachment>(random.Next(1, 4));
        for (var i = 0; i < pieces.Capacity; i++)
        {
            var (piece, mount) = slots[i];
            var key = sets[random.Next(sets.Length)].PartKey(piece);
            pieces.Add(resources.Get<CharacterPart>(key).Bind(mount));
        }
        return pieces.MoveToImmutable();
    }

    private static EnemyType CreateUndead(GameResources resources, string key, int? seed = null)
    {
        var random = new Random(seed ?? 0);
        Armament? kit = null;
        ImmutableArray<Attachment> clothes = [];
        var control = new EnemyControl { WalkSpeed = 1.15f, RespectTerrain = true };
        var mage = key == SkeletonMageKey;
        var magi = key == SkeletonMagiKey;
        var caster = mage || magi;
        if (key == SkeletonKnightKey)
        {
            // Keep a one-in-five shield roll as more shield designs are added.
            var weapon = random.Next(5) switch
            {
                0 => WeaponId.Sword,
                1 => WeaponId.Falchion,
                2 => WeaponId.Spear,
                3 => WeaponId.ShortSpear,
                _ => MetalShields.All[random.Next(MetalShields.All.Length)].Kind,
            };
            kit = Equip(weapon);
            if (weapon == WeaponId.ShortSpear) kit = kit with { Range = 1.45f };
            clothes = ScrapArmor(resources, random, ArmorSet.Chainmail, ArmorSet.Platemail);
        }
        else if (key == SkeletonArcherKey)
        {
            kit = Equip(WeaponId.Bow);
            clothes = ScrapArmor(resources, random, ArmorSet.Leather, ArmorSet.StuddedLeather, ArmorSet.Ringmail);
            control = control with { RetreatRange = 1.6f, VerticalRange = 2.5f, Cooldown = 1.35f };
        }
        else if (caster)
        {
            if (mage) clothes = PersonWizardClothing.Robe;
            control = control with { RetreatRange = 2f, Cooldown = magi ? 2f : 2.2f };
        }

        var (name, health, color) = key switch
        {
            SkeletonKnightKey => ("Skeleton knight", 6, new Color4b(154, 177, 199)),
            SkeletonArcherKey => ("Skeleton archer", 3, new Color4b(195, 151, 98)),
            SkeletonMageKey => ("Skeleton mage", 3, new Color4b(109, 214, 204)),
            SkeletonMagiKey => ("Skeleton magi", 4, new Color4b(230, 128, 120)),
            _ => ("Skeleton", 1, new Color4b(255, 241, 204)),
        };
        var bones = magi ? CreatureBodies.RedUndead : CreatureBodies.Undead;
        var character = new Combatant
        {
            Name = key,
            Skeleton = PersonSkeleton.Skeleton,
            Body = [.. bones, .. clothes, .. kit?.Carrier ?? []],
            Worn = kit is null ? [] : [kit.Held],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = kit?.Idle ?? HumanoidClips.Idle,
                [CharacterAnimator.Walk] = kit?.Walk ?? HumanoidClips.Walk,
                [CharacterAnimator.Run] = HumanoidClips.Run,
                [CharacterAnimator.Hit] = HumanoidClips.Hit,
                [CharacterAnimator.Death] = HumanoidClips.Death,
            },
            Actions = kit?.Actions ?? (caster
                ? [new(CharacterAnimator.Attack, HumanoidClips.EnergyBlast)]
                : [new(CharacterAnimator.Attack, HumanoidClips.RightPunch)
                {
                    Hits = [Hit("fist", HumanoidClips.RightPunch, "strike", "recover", "right-hand", new(1))],
                }]),
            Movement = PersonBuild.Standard.Movement(),
            Colliders = PersonLegHurt(),
        };
        return new(name, character, control with { Range = kit?.Range ?? (caster ? 8f : .85f), Combo = kit?.Combo ?? 1 })
        {
            Health = health,
            EditorColor = color,
            Spells = caster ? SpellCatalog.Offensive : [],
            Loadout = kit is not null && seed is null ? value => CreateUndead(resources, key, value) : null,
        };

        Armament Equip(WeaponId weapon) => Arm(resources.Get<WeaponDefinition>(weapon.Id), PersonMounts, 1,
            static clip => clip, null, centaurCharge: false, scrapeTime: 0);
    }
}
