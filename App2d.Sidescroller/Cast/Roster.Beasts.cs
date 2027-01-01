using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Flyers;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Library.Actors.Snakes;
using App2d.Core.Library.Actors.Spiders;
using App2d.Core.Library.Actors.Toads;
using App2d.Core.Library.Equipment.Armor;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>The beasts.</summary>
public static partial class Roster
{
    private const string BullKey = "bull";
    private const string BearKey = "bear";
    private const string BlackBearKey = "black-bear";
    private const string GrizzlyBearKey = "grizzly-bear";
    private const string PolarBearKey = "polar-bear";
    private const string WolfKey = "wolf";
    private const string DireWolfKey = "dire-wolf";
    private const string TimberWolfKey = "timber-wolf";
    private const string WhiteWolfKey = "white-wolf";
    private const string GiantToadKey = "giant-toad";
    private const string GiantRatKey = "giant-rat";
    private const string RatmanKey = "ratman";
    private const string LizardmanKey = "lizardman";
    private const string GiantSnakeKey = "giant-snake";
    private const string IceSerpentKey = "ice-serpent";
    private const string GiantSpiderKey = "giant-spider";
    private const string AlligatorKey = "alligator";
    private const string HawkKey = "hawk";

    /// <summary>A brown bull that lowers its head and charges.</summary>
    public static EnemyType Bull => ResolveEnemy(BullKey);

    private static Rectangle2D BullMovement => Rectangle2D.FromSize(1.8f, 1.3f, new(-.1f, .65f));

    private static EnemyType CreateBull()
    {
        var character = new Combatant
        {
            Name = BullKey,
            Skeleton = QuadrupedSkeleton.Bull,
            Body = CreatureBodies.Bull,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = QuadrupedClips.Idle,
                ["walk"] = QuadrupedClips.Walk,
                ["run"] = QuadrupedClips.Run,
                ["scrape"] = QuadrupedClips.Scrape,
                ["head-down"] = QuadrupedClips.HeadDown,
                ["rush"] = QuadrupedClips.Rush,
                ["brake"] = QuadrupedClips.Brake,
                ["recover"] = QuadrupedClips.Recover,
                ["hit"] = QuadrupedClips.Hit,
                ["death"] = QuadrupedClips.Death,
            },
            Actions =
            [
                new("attack", QuadrupedClips.Charge)
                {
                    Hits =
                    [
                        Hit("horns", QuadrupedClips.Charge, "rush", "brake", "horns", new(3, "hit"))
                    ],
                    Cues =
                    [
                        Cue("scrape", QuadrupedClips.Charge, "scrape", "charge-scrape"),
                        Cue("rush", QuadrupedClips.Charge, "rush", "charge-rush"),
                        Cue("brake", QuadrupedClips.Charge, "brake", "charge-stop")
                    ]
                },
            ],
            Movement = BullMovement,
        };
        return new("Bull", character, new()
        {
            WalkSpeed = 1.2f,
            Range = 4.5f,
            VerticalRange = .8f,
            Cooldown = .7f,
            ChargeSpeed = 5,
            ChargeStartSeconds = 1,
            ChargeEndSeconds = 1.85f,
            RespectTerrain = true
        })
        {
            Health = 8,
            KnockbackResistance = 1.5f,
            EditorColor = new(172, 93, 52)
        };
    }

    public static EnemyType Bear => ResolveEnemy(BearKey);
    public static EnemyType BlackBear => ResolveEnemy(BlackBearKey);
    public static EnemyType GrizzlyBear => ResolveEnemy(GrizzlyBearKey);
    public static EnemyType PolarBear => ResolveEnemy(PolarBearKey);

    private static EnemyType CreateBear(string key, string name, ImmutableArray<Attachment> body, Color4b editorColor)
    {
        var swipe = QuadrupedClips.Swipe;
        var pounce = QuadrupedClips.Pounce;
        var character = new Combatant
        {
            Name = key,
            Skeleton = QuadrupedSkeleton.Bear,
            Body = body,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = QuadrupedClips.Idle,
                [CharacterAnimator.Walk] = QuadrupedClips.Walk,
                [CharacterAnimator.Hit] = QuadrupedClips.Hit,
                [CharacterAnimator.Death] = QuadrupedClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, swipe)
                {
                    Hits = [Hit("swipe", swipe, "strike", "recover", "near-front-paw", new(3, "heavy"))],
                    Cues = [Cue("swing", swipe, "strike", "swing")],
                },
                new(CharacterAnimator.Pounce, pounce)
                {
                    Hits = [Hit("pounce", pounce, "strike", "recover", "claws", new(4, "heavy"))],
                    Cues = [Cue("takeoff", pounce, "takeoff"), Cue("land", pounce, "land", "land")],
                },
            ],
            Movement = Rectangle2D.FromSize(2.05f, 1.5f, new(-.1f, .75f)),
        };
        return new(name, character, new()
        {
            WalkSpeed = 1.3f,
            Range = 1.45f,
            PounceRange = 4f,
            VerticalRange = 1.1f,
            Cooldown = .95f,
            RespectTerrain = true,
        })
        {
            Health = 12,
            KnockbackResistance = 2f,
            EditorColor = editorColor
        };
    }

    public static EnemyType Wolf => ResolveEnemy(WolfKey);
    public static EnemyType DireWolf => ResolveEnemy(DireWolfKey);
    public static EnemyType TimberWolf => ResolveEnemy(TimberWolfKey);
    public static EnemyType WhiteWolf => ResolveEnemy(WhiteWolfKey);

    private static EnemyType CreateWolf(string key, string name, ImmutableArray<Attachment> body, Color4b editorColor)
    {
        var snap = QuadrupedClips.Snap;
        var leap = ScaleClip(QuadrupedClips.LeapingBite, .75f);
        var character = new Combatant
        {
            Name = key,
            Skeleton = QuadrupedSkeleton.Wolf,
            Body = body,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = QuadrupedClips.Idle,
                [CharacterAnimator.Walk] = QuadrupedClips.Run,
                [CharacterAnimator.Hit] = QuadrupedClips.Hit,
                [CharacterAnimator.Death] = QuadrupedClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, snap)
                {
                    Hits = [Hit("bite", snap, "strike", "recover", "bite", new(2, "hit"))],
                    Cues = [Cue("snap", snap, "strike", "swing")],
                },
                new(CharacterAnimator.Pounce, leap)
                {
                    Hits = [Hit("bite", leap, "strike", "recover", "bite", new(2, "hit"))],
                    Cues = [Cue("takeoff", leap, "takeoff"), Cue("land", leap, "land", "land")],
                },
            ],
            Movement = Rectangle2D.FromSize(1.46f, 1f, new(-.1f, .5f)),
        };
        return new(name, character, new()
        {
            WalkSpeed = 2.5f,
            Range = 1.35f,
            PounceRange = 4.6f,
            VerticalRange = 1.1f,
            Cooldown = .68f,
            RespectTerrain = true,
        })
        {
            Health = 4,
            KnockbackResistance = .8f,
            EditorColor = editorColor
        };
    }

    public static EnemyType GiantRat => ResolveEnemy(GiantRatKey);

    private static EnemyType CreateGiantRat()
    {
        var snap = QuadrupedClips.Snap;
        var character = new Combatant
        {
            Name = GiantRatKey,
            Skeleton = QuadrupedSkeleton.Wolf,
            Body = CreatureBodies.GiantRat,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = QuadrupedClips.Idle,
                [CharacterAnimator.Walk] = QuadrupedClips.Run,
                [CharacterAnimator.Hit] = QuadrupedClips.Hit,
                [CharacterAnimator.Death] = QuadrupedClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, snap)
                {
                    Hits = [Hit("bite", snap, "strike", "recover", "bite", new(1, "hit"))],
                    Cues = [new("squeak", .05f, "rat-squeak")],
                },
            ],
            Movement = Rectangle2D.FromSize(1.55f, 1.1f, new(-.1f, .55f)),
        };
        return new("Giant rat", character, new()
        {
            WalkSpeed = 1.9f, Range = 1.25f, VerticalRange = 1.1f, Cooldown = 1.15f, RespectTerrain = true,
        })
        {
            Health = 2, KnockbackResistance = .75f, EditorColor = new(119, 105, 89)
        };
    }

    public static EnemyType Ratman => ResolveEnemy(RatmanKey);

    private static EnemyType CreateRatman(GameResources resources, int? seed = null)
    {
        var random = new Random(seed ?? 0);
        var weapon = random.Next(2) == 0 ? "spear" : "sword";
        var armor = ScrapArmor(resources, random, ArmorSet.Leather, ArmorSet.StuddedLeather);
        if (!armor.Any(piece => piece.Mount == PersonSkeleton.BodyArt))
        {
            var leather = random.Next(2) == 0 ? ArmorSet.Leather : ArmorSet.StuddedLeather;
            armor = armor.Add(resources.Get<CharacterPart>(leather.PartKey("cuirass")).Bind(PersonSkeleton.BodyArt));
        }
        var ratman = new Humanoid(RatmanKey, "Ratman", weapon)
        {
            Look = new() { Wrap = "#844633" },
            Control = new() { WalkSpeed = 1.85f, Cooldown = .9f, RespectTerrain = true },
            Health = 5,
            EditorColor = new(190, 115, 67),
        };
        var type = CreateHumanoid(resources, ratman, [.. CreatureBodies.Ratman, .. armor]);
        return seed is null ? type with { Loadout = value => CreateRatman(resources, value) } : type;
    }

    public static EnemyType Lizardman => ResolveEnemy(LizardmanKey);

    private static EnemyType CreateLizardman(GameResources resources, int? seed = null)
    {
        var random = new Random(seed ?? 0);
        var weapon = random.Next(4) switch
        {
            0 => "spear",
            1 => "sword",
            2 => "axe",
            _ => "short-spear",
        };
        var armor = ScrapArmor(resources, random, ArmorSet.Ringmail);
        var lizardman = new Humanoid(LizardmanKey, "Lizardman", weapon)
        {
            Look = new() { Wrap = "#5a4630" },
            Control = new() { WalkSpeed = 1.95f, Cooldown = .85f, RespectTerrain = true },
            Health = 7,
            KnockbackResistance = 1.2f,
            EditorColor = new(78, 152, 86),
        };
        var type = CreateHumanoid(resources, lizardman, [.. CreatureBodies.Lizardman, .. armor]);
        return seed is null ? type with { Loadout = value => CreateLizardman(resources, value) } : type;
    }

    public static EnemyType Alligator => ResolveEnemy(AlligatorKey);

    private static EnemyType CreateAlligator()
    {
        var bite = QuadrupedClips.Chomp;
        var character = new Combatant
        {
            Name = AlligatorKey,
            Skeleton = QuadrupedSkeleton.Alligator,
            Body = CreatureBodies.Alligator,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = QuadrupedClips.Idle,
                [CharacterAnimator.Walk] = ScaleClip(QuadrupedClips.Walk, .5f),
                [CharacterAnimator.Hit] = QuadrupedClips.Hit,
                [CharacterAnimator.Death] = QuadrupedClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, bite)
                {
                    Hits = [Hit("bite", bite, "strike", "recover", "bite", new(2, "heavy"))],
                    Cues = [Cue("snap", bite, "strike", "swing")],
                },
            ],
            Movement = Rectangle2D.FromSize(2.4f, 1.25f, new(0, .625f)),
        };
        return new("Alligator", character, new()
        {
            WalkSpeed = 1.05f, Range = 2.15f, VerticalRange = 1f, Cooldown = 1.1f, RespectTerrain = true,
        })
        {
            Health = 6, KnockbackResistance = 1.4f, EditorColor = new(83, 135, 71)
        };
    }

    public static EnemyType GiantSnake => ResolveEnemy(GiantSnakeKey);
    public static EnemyType IceSerpent => ResolveEnemy(IceSerpentKey);

    private static EnemyType CreateSnake(string key, string name, ImmutableArray<Attachment> body, Color4b editorColor)
    {
        var bite = SnakeClips.Bite;
        var character = new Combatant
        {
            Name = key,
            Skeleton = SnakeSkeleton.Skeleton,
            Body = body,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = SnakeClips.Idle,
                [CharacterAnimator.Walk] = SnakeClips.Slither,
                [CharacterAnimator.Hit] = SnakeClips.Hit,
                [CharacterAnimator.Death] = SnakeClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, bite)
                {
                    Hits = [Hit("bite", bite, "strike", "recover", "bite", new(2, "hit"))],
                    Cues = [Cue("hiss", bite, "hiss", "snake-hiss")],
                },
            ],
            Movement = Rectangle2D.FromSize(2.6f, 1f, new(0, .5f)),
        };
        return new(name, character, new()
        {
            WalkSpeed = 1.65f, Range = 2f, VerticalRange = 1.25f, Cooldown = .87f, RespectTerrain = true,
        })
        {
            Health = 7, VenomousBite = new(20, 2), EditorColor = editorColor
        };
    }

    public static EnemyType GiantSpider => ResolveEnemy(GiantSpiderKey);

    private static EnemyType CreateGiantSpider()
    {
        var bite = SpiderClips.Bite;
        var character = new Combatant
        {
            Name = GiantSpiderKey,
            Skeleton = SpiderSkeleton.Skeleton,
            Body = CreatureBodies.GiantSpider,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = SpiderClips.Idle,
                [CharacterAnimator.Walk] = SpiderClips.Walk,
                [CharacterAnimator.Hit] = SpiderClips.Hit,
                [CharacterAnimator.Death] = SpiderClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, bite)
                {
                    Hits = [Hit("bite", bite, "strike", "recover", "bite", new(2, "hit"))],
                    Cues = [Cue("snap", bite, "strike", "swing")],
                },
            ],
            Movement = Rectangle2D.FromSize(1.75f, 1.3f, new(-.05f, .65f)),
        };
        return new("Giant spider", character, new()
        {
            WalkSpeed = 2f, Range = 1.25f, VerticalRange = 1.25f, Cooldown = .95f, RespectTerrain = true,
        })
        {
            Health = 6, KnockbackResistance = 1.1f, VenomousBite = new(10, 1), EditorColor = new(78, 56, 94)
        };
    }

    public static EnemyType GiantToad => ResolveEnemy(GiantToadKey);

    private static EnemyType CreateGiantToad()
    {
        var hop = ToadClips.Hop;
        var character = new Combatant
        {
            Name = GiantToadKey,
            Skeleton = ToadSkeleton.Skeleton,
            Body = CreatureBodies.GiantToad,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = ToadClips.Idle,
                [CharacterAnimator.Hit] = ToadClips.Hit,
                [CharacterAnimator.Death] = ToadClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Pounce, hop)
                {
                    Hits = [Hit("slam", hop, "strike", "recover", "slam", new(2, "heavy"))],
                    Cues = [Cue("takeoff", hop, "takeoff"), Cue("land", hop, "land", "land")],
                },
            ],
            Movement = Rectangle2D.FromSize(2.4f, 1.6f, new(0, .8f)),
        };
        return new("Giant toad", character, new()
        {
            Hops = true,
            WalkSpeed = 0,
            PounceRange = 4.6f,
            VerticalRange = 2.5f,
            Cooldown = .42f,
            RespectTerrain = true,
        })
        {
            Health = 6,
            KnockbackResistance = 1.4f,
            EditorColor = new(145, 183, 72)
        };
    }

    /// <summary>A hawk that hovers, then swoops.</summary>
    public static EnemyType Hawk => ResolveEnemy(HawkKey);

    private static EnemyType CreateHawk()
    {
        var character = new Combatant
        {
            Name = HawkKey,
            Skeleton = HawkSkeleton.Skeleton,
            Body = CreatureBodies.Hawk,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = FlyerClips.Hover,
                ["hover"] = FlyerClips.Hover,
                ["fold"] = FlyerClips.Fold,
                ["dive"] = FlyerClips.Dive,
                ["brake"] = FlyerClips.Brake,
                ["low-recovery"] = FlyerClips.LowRecovery,
                ["reset"] = FlyerClips.Reset,
                ["hit"] = FlyerClips.Hit,
                ["death"] = FlyerClips.Death,
            },
            Actions =
            [
                new("attack", FlyerClips.Swoop)
                {
                    Hits =
                    [
                        Hit("beak", FlyerClips.Swoop, "rush", "brake", "beak", new(2, "hit"))
                    ],
                    Cues =
                    [
                        Cue("screech", FlyerClips.Swoop, "screech", "hawk-screech"),
                        Cue("commit", FlyerClips.Swoop, "commit"),
                        Cue("rush", FlyerClips.Swoop, "rush", "hawk-rush"),
                        Cue("brake", FlyerClips.Swoop, "brake", "hawk-brake"),
                        Cue("low", FlyerClips.Swoop, "low"),
                        Cue("reset", FlyerClips.Swoop, "reset", "hawk-reset")
                    ]
                },
            ],
            Movement = Rectangle2D.FromSize(.85f, .6f, new(0, .7f)),
        };
        return new("Hawk", character, new() { Range = 3.2f, Cooldown = .8f, Flight = new() }) { Health = 4, KnockbackResistance = .8f, EditorColor = new(208, 148, 78) };
    }
}
