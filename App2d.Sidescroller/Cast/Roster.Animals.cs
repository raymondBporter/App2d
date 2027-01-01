using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors;
using App2d.Core.Library.Actors.Flyers;
using App2d.Core.Library.Actors.Quadrupeds;
using System.Collections.Immutable;

namespace App2d.Cast;

public static partial class Roster
{
    private static IEnumerable<(string Key, Func<GameResources, EnemyType> Create)> AnimalDefinitions()
    {
        yield return ("bird", _ => CreateBird());
        yield return ("cow", _ => CreateGrazer("cow", "Cow", QuadrupedSkeleton.Bull, CreatureBodies.Cow, QuadrupedSkeleton.BullScale, 4, 2));
        yield return ("gorilla", _ => CreateGorilla());
        yield return ("chicken", _ => CreateChicken());
        yield return ("walrus", _ => CreateWalrus());
        yield return ("cougar", _ => CreateBigCat("cougar", "Cougar", BigCatKind.Cougar, new(209, 154, 90)));
        yield return ("panther", _ => CreateBigCat("panther", "Panther", BigCatKind.Panther, new(66, 65, 88)));
        yield return ("snow-panther", _ => CreateBigCat("snow-panther", "Snow panther", BigCatKind.SnowPanther, new(245, 250, 255)));
        foreach (var kind in Enum.GetValues<AnimalKind>())
        {
            var key = kind == AnimalKind.MountainGoat ? "mountain-goat" : kind.ToString().ToLowerInvariant();
            yield return (key, _ => CreateAnimal(key, kind));
        }
    }

    private static EnemyType CreateAnimal(string key, AnimalKind kind)
    {
        var (size, hp) = kind switch
        {
            AnimalKind.Rabbit => (.23f, 1),
            AnimalKind.Cat => (.29f, 1),
            AnimalKind.Dog => (.43f, 2),
            AnimalKind.Pig => (.46f, 2),
            AnimalKind.Sheep or AnimalKind.Goat => (.51f, 2),
            AnimalKind.MountainGoat => (.57f, 2),
            AnimalKind.Deer => (.65f, 2),
            AnimalKind.Stag => (.72f, 3),
            AnimalKind.Llama => (.7f, 3),
            AnimalKind.Boar => (.54f, 3),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        var (rig, art) = QuadrupedBodies.Animal(kind, size, new()
        {
            Torso = Layers.HurtRole, Legs = Layers.HurtRole,
            Head = new(Layers.HurtRole | Layers.AttackRole),
        });
        var damage = kind is AnimalKind.Stag or AnimalKind.Boar ? 2 : 1;
        return CreateGrazer(key, kind == AnimalKind.MountainGoat ? "Mountain goat" : kind.ToString(), rig, art, size, hp, damage);
    }

    private static EnemyType CreateGrazer(string key, string name, Skeleton2D rig, ImmutableArray<Attachment> art,
        float size, int hp, int damage)
    {
        var nod = new SkeletonClip2D("nudge", .8f)
        {
            Joints =
            [
                new(QuadrupedSkeleton.Head,
                    Move: Track.Of<Vector2f>(new(0, default), new(.2f, new(-.08f, .09f)),
                        new(.38f, new(.24f, -.19f)), new(.55f, new(.15f, .13f)), new(.8f, default)),
                    Turn: Track.Angle(new(0, 0), new(.23f, -.38f), new(.48f, .23f), new(.8f, 0))),
            ]
        };
        var character = new Combatant
        {
            Name = key, Skeleton = rig, Body = art,
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = QuadrupedClips.Idle,
                [CharacterAnimator.Walk] = QuadrupedClips.Walk,
                [CharacterAnimator.Hit] = QuadrupedClips.Hit,
                [CharacterAnimator.Death] = QuadrupedClips.Death,
            },
            Actions =
            [
                new(CharacterAnimator.Attack, nod)
                {
                    Hits = [new("nudge", .28f, .54f, "head", new(damage, "hit"))],
                },
            ],
            Movement = key == "cow" ? BullMovement : Rectangle2D.FromSize(2 * size, 1.45f * size, new(0, .725f * size)),
        };
        var rabbit = key == "rabbit";
        return new(name, character, new()
        {
            Disposition = Disposition.Defensive,
            Roaming = rabbit ? RoamingMotion.Hop : RoamingMotion.Walk,
            WalkSpeed = rabbit ? 2.4f : .85f,
            Range = size * 1.25f, VerticalRange = 1.05f, Cooldown = 1.15f, RespectTerrain = true,
        }) { Health = hp, EditorColor = new(102, 197, 146) };
    }

    private static EnemyType CreateBigCat(string key, string name, BigCatKind kind, Color4b editorColor)
    {
        var cat = CreateWolf(key, name, CreatureBodies.BigCat(kind), editorColor);
        return cat with { Health = 6, Control = cat.Control with { WalkSpeed = 2.85f, Range = 1.14f } };
    }

    private static EnemyType CreateGorilla()
    {
        var slam = Gorilla.Slam;
        var character = new Combatant
        {
            Name = "gorilla", Skeleton = Gorilla.Skeleton, Body = Gorilla.Build(Layers.HurtRole, Layers.AttackRole),
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = Gorilla.Idle, [CharacterAnimator.Walk] = Gorilla.Walk,
                [CharacterAnimator.Hit] = Gorilla.Hit, [CharacterAnimator.Death] = Gorilla.Death,
            },
            Actions = [new(CharacterAnimator.Attack, slam)
            {
                Hits = [Hit("slam", slam, "strike", "recover", "fists", new(6, "heavy"))],
                UninterruptibleUntil = slam.Marker("recover")!.Value,
            }],
            Movement = Rectangle2D.FromSize(1.64f, 1.8f, new(0, .9f)),
        };
        return new("Gorilla", character, new()
        {
            Disposition = Disposition.Defensive, WalkSpeed = 1.85f, Range = 1.36f,
            VerticalRange = 1.35f, Cooldown = .7f, RespectTerrain = true,
        }) { Health = 16, KnockbackResistance = 2.5f, EditorColor = new(104, 105, 126) };
    }

    private static EnemyType CreateWalrus()
    {
        var character = new Combatant
        {
            Name = "walrus", Skeleton = Walrus.Skeleton, Body = Walrus.Build(Layers.HurtRole, Layers.AttackRole),
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = Walrus.Idle, [CharacterAnimator.Walk] = Walrus.Walk,
                [CharacterAnimator.Death] = Walrus.Death,
            },
            Actions = [new(CharacterAnimator.Attack, Walrus.Jab) { Hits = [new("jab", .32f, .56f, "tusks", new(2, "hit"))] }],
            Movement = Rectangle2D.FromSize(1.96f, 1.24f, new(0, .62f)),
        };
        return new("Walrus", character, new()
        {
            Disposition = Disposition.Defensive, WalkSpeed = .68f, Range = 1.27f,
            VerticalRange = 1.05f, Cooldown = 1.3f, RespectTerrain = true,
        }) { Health = 4, EditorColor = new(167, 105, 86) };
    }

    private static EnemyType CreateChicken()
    {
        var character = new Combatant
        {
            Name = "chicken", Skeleton = Chicken.Skeleton, Body = Chicken.Build(Layers.HurtRole, Layers.AttackRole),
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = Chicken.Idle, [CharacterAnimator.Walk] = Chicken.Walk,
                [CharacterAnimator.Death] = Chicken.Death,
            },
            Actions = [new(CharacterAnimator.Attack, Chicken.Peck) { Hits = [new("peck", .14f, .28f, "beak", new(1, "hit"))] }],
            Movement = Rectangle2D.FromSize(.65f, .7f, new(0, .35f)),
        };
        return new("Chicken", character, new()
        {
            Disposition = Disposition.Defensive, Roaming = RoamingMotion.OccasionalHop, WalkSpeed = 1.02f,
            Range = .54f, RespectTerrain = true,
        }) { Health = 2, EditorColor = new(240, 190, 106) };
    }

    private static EnemyType CreateBird()
    {
        var bird = new Combatant
        {
            Name = "bird", Skeleton = Songbird.Skeleton, Body = Songbird.Build(Layers.HurtRole, Layers.AttackRole),
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = Songbird.Perch, [CharacterAnimator.Walk] = Songbird.Perch,
                ["flit"] = Songbird.Flit, [CharacterAnimator.Death] = Songbird.Fall,
            },
            Actions = [new(CharacterAnimator.Attack, Songbird.Peck) { Hits = [new("peck", .16f, .25f, "beak", new(1, "hit"))] }],
            Movement = Rectangle2D.FromSize(.51f, .42f, new(0, .21f)),
        };
        return new("Bird", bird, new()
        {
            Disposition = Disposition.Defensive, Roaming = RoamingMotion.Flit, WalkSpeed = 1.65f,
            Range = .38f, RespectTerrain = true,
        }) { Health = 1, EditorColor = new(102, 192, 226) };
    }
}
