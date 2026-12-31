using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Dragons;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>The dragons: fire, ice, and bone. They hover, mostly breathe elemental bolts, and occasionally swoop.</summary>
public static partial class Roster
{
    private const string FireDragonKey = "fire-dragon";
    private const string IceDragonKey = "ice-dragon";
    private const string BoneDragonKey = "bone-dragon";
    private const string DrakeKey = "drake";

    public static EnemyType FireDragon => ResolveEnemy(FireDragonKey);
    public static EnemyType IceDragon => ResolveEnemy(IceDragonKey);
    public static EnemyType BoneDragon => ResolveEnemy(BoneDragonKey);
    public static EnemyType Drake => ResolveEnemy(DrakeKey);

    private static EnemyType CreateFireDragon() => CreateDragon(
        FireDragonKey,
        "Fire dragon",
        CreatureBodies.FireDragon,
        new(new(0.55f, 0.36f), new(3, "heavy"), Speed: 11.5f, Lifetime: 2.2f, Pointed: true) { Id = ProjectileId.DragonFire },
        health: 16,
        editorColor: new(214, 58, 44));

    private static EnemyType CreateIceDragon() => CreateDragon(
        IceDragonKey,
        "Ice dragon",
        CreatureBodies.IceDragon,
        new(new(0.56f, 0.32f), new(3, "hit"), Speed: 12.5f, Lifetime: 2.2f, Pointed: true) { Id = ProjectileId.DragonIce },
        health: 16,
        editorColor: new(220, 240, 255));

    private static EnemyType CreateBoneDragon() => CreateDragon(
        BoneDragonKey,
        "Bone dragon",
        CreatureBodies.BoneDragon,
        new(new(0.56f, 0.30f), new(3, "heavy"), Speed: 12f, Lifetime: 2.2f, Pointed: true) { Id = ProjectileId.DragonBone },
        health: 18,
        editorColor: new(216, 206, 180));

    private static EnemyType CreateDrake()
    {
        var swoop = DragonClips.Swoop;
        var character = new Combatant
        {
            Name = DrakeKey,
            Skeleton = DragonSkeleton.Skeleton,
            Body = CreatureBodies.Drake,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = DragonClips.Hover,
                [CharacterAnimator.Hit] = DragonClips.Hit,
                [CharacterAnimator.Death] = DragonClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, swoop)
                {
                    UninterruptibleUntil = swoop.Marker("brake")!.Value,
                    Hits =
                    [
                        Hit("bite", swoop, "rush", "brake", "bite", new(2, "heavy")),
                        Hit("claws", swoop, "rush", "brake", "claws", new(2, "hit")),
                    ],
                    Cues =
                    [
                        Cue("roar", swoop, "roar", "dragon-roar"),
                        Cue("commit", swoop, "commit"),
                        Cue("rush", swoop, "rush", "dragon-wing"),
                        Cue("brake", swoop, "brake", "hawk-brake"),
                        Cue("low", swoop, "low"),
                        Cue("reset", swoop, "reset", "dragon-wing"),
                    ],
                },
            ],
            Movement = Rectangle2D.FromSize(2.0f, 1.35f, new(0f, 1.05f)),
        };

        return new("Drake", character, new()
        {
            Range = 5.4f,
            Cooldown = 1.35f,
            Flight = new(HoverHeight: 3.1f, Speed: 3.5f, DiveSpeed: 11f, LowSpeed: 1.5f, ReadyDistance: 2.0f),
        })
        {
            Health = 12,
            KnockbackResistance = 2.0f,
            EditorColor = new(148, 96, 56),
        };
    }

    private static EnemyType CreateDragon(
        string key,
        string name,
        ImmutableArray<Attachment> body,
        Projectile breathProjectile,
        int health,
        Color4b editorColor)
    {
        var breath = DragonClips.Breath;
        var swoop = DragonClips.Swoop;
        var character = new Combatant
        {
            Name = key,
            Skeleton = DragonSkeleton.Skeleton,
            Body = body,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = DragonClips.Hover,
                [CharacterAnimator.Hit] = DragonClips.Hit,
                [CharacterAnimator.Death] = DragonClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, breath)
                {
                    Cues =
                    [
                        Cue("roar", breath, "roar", "dragon-roar"),
                        Cue(CharacterAnimator.Launch, breath, "release", "dragon-breath"),
                    ],
                    LaunchAnchor = (DragonSkeleton.Mouth, default),
                    Projectile = breathProjectile,
                },
                new(CharacterAnimator.CloseAttack, swoop)
                {
                    UninterruptibleUntil = swoop.Marker("brake")!.Value,
                    Hits =
                    [
                        Hit("bite", swoop, "rush", "brake", "bite", new(3, "heavy")),
                        Hit("claws", swoop, "rush", "brake", "claws", new(3, "hit")),
                    ],
                    Cues =
                    [
                        Cue("roar", swoop, "roar", "dragon-roar"),
                        Cue("commit", swoop, "commit"),
                        Cue("rush", swoop, "rush", "dragon-wing"),
                        Cue("brake", swoop, "brake", "hawk-brake"),
                        Cue("low", swoop, "low"),
                        Cue("reset", swoop, "reset", "dragon-wing"),
                    ],
                },
            ],
            Movement = Rectangle2D.FromSize(2.0f, 1.35f, new(0f, 1.05f)),
        };

        return new(name, character, new()
        {
            Range = 6.8f,
            Cooldown = 1.6f,
            Flight = new(HoverHeight: 3.4f, Speed: 3.2f, DiveSpeed: 10.5f, LowSpeed: 1.4f, ReadyDistance: 2.6f, SwoopChance: 0.28f),
        })
        {
            Health = health,
            KnockbackResistance = 2.8f,
            EditorColor = editorColor,
        };
    }
}
