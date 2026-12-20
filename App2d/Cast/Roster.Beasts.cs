using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Cast.Stalker;
using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;

namespace App2d.Cast;

/// <summary>The enemies that are not people: a three-legged pest, a quadruped and a flier.</summary>
public static partial class Roster
{
    private const string StalkerPestKey = "stalker-pest";
    private const string BabyTriceratopsKey = "baby-triceratops";
    private const string FlyingPterosaurKey = "pterosaur";

    /// <summary>A three-legged pest that lunges with its stinger.</summary>
    public static EnemyType StalkerPest => ResolveEnemy(StalkerPestKey);

    private static EnemyType CreateStalkerPest()
    {
        var character = new Combatant
        {
            Name = StalkerPestKey,
            Skeleton = StalkerSkeleton.Skeleton,
            Body = StalkerBody.Body,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                ["idle"] = TripodClips.Idle,
                ["walk"] = TripodClips.Walk,
                ["hit"] = TripodClips.Hit,
                ["death"] = TripodClips.Death,
            },
            Actions =
            [
                new("attack", TripodClips.Lunge)
                {
                    Hits = [Hit("sting", TripodClips.Lunge, "strike", "recover", "sting", new())],
                    Cues = [Cue("bite", TripodClips.Lunge, "strike", "bite")]
                },
            ],
            Movement = Rectangle2D.FromSize(1, 1.1f, new(0, .55f)),
            Colliders =
            [
                CharacterCollider.OnMount("sting", Layers.AttackRole, Circle2D.Create(.16f), StalkerSkeleton.Stinger),
            ],
        };
        return new("Stalker pest", character, new() { WalkSpeed = .6f, Range = 1.05f, Cooldown = 1.4f }) { Health = 2, EditorColor = new(142, 205, 92) };
    }

    /// <summary>A baby triceratops that lowers its head and charges.</summary>
    public static EnemyType BabyTriceratops => ResolveEnemy(BabyTriceratopsKey);

    private static EnemyType CreateBabyTriceratops()
    {
        var character = new Combatant
        {
            Name = BabyTriceratopsKey,
            Skeleton = QuadrupedSkeleton.Baby,
            Body = QuadrupedBodies.BabyTriceratops,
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
            Movement = Rectangle2D.FromSize(1.6f, .95f, new(-.1f, .475f)),
        };
        return new("Baby triceratops", character, new()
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
            EditorColor = new(121, 189, 176)
        };
    }

    /// <summary>A pterosaur that hovers, then swoops.</summary>
    public static EnemyType FlyingPterosaur => ResolveEnemy(FlyingPterosaurKey);

    private static EnemyType CreateFlyingPterosaur()
    {
        var character = new Combatant
        {
            Name = FlyingPterosaurKey,
            Skeleton = PterosaurSkeleton.Skeleton,
            Body = PterosaurBody.Body,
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
                        Cue("screech", FlyerClips.Swoop, "screech", "pterosaur-screech"),
                        Cue("commit", FlyerClips.Swoop, "commit"),
                        Cue("rush", FlyerClips.Swoop, "rush", "pterosaur-rush"),
                        Cue("brake", FlyerClips.Swoop, "brake", "pterosaur-brake"),
                        Cue("low", FlyerClips.Swoop, "low"),
                        Cue("reset", FlyerClips.Swoop, "reset", "pterosaur-reset")
                    ]
                },
            ],
            Movement = Rectangle2D.FromSize(.85f, .6f, new(0, .7f)),
        };
        return new("Pterosaur", character, new() { Range = 3.2f, Cooldown = .8f, Flight = new() }) { Health = 4, KnockbackResistance = .8f, EditorColor = new(181, 110, 139) };
    }
}
