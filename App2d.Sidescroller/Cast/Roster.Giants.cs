using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Mathematics.Transforms;
using System.Collections.Immutable;

namespace App2d.Cast;

public static partial class Roster
{
    private const string JotunKey = "jotun";
    private const string OgreKey = "ogre";
    private const string IceOgreKey = "ice-ogre";
    private const string TrollKey = "troll";
    private const string IceTrollKey = "ice-troll";
    public static EnemyType Jotun => ResolveEnemy(JotunKey);
    public static EnemyType Ogre => ResolveEnemy(OgreKey);
    public static EnemyType IceOgre => ResolveEnemy(IceOgreKey);
    public static EnemyType Troll => ResolveEnemy(TrollKey);
    public static EnemyType IceTroll => ResolveEnemy(IceTrollKey);

    private static EnemyType CreateGiant(GameResources resources, GiantKind kind)
    {
        var (key, name, club, fat, color) = kind switch
        {
            GiantKind.Jotun => (JotunKey, "Jotun", true, true, new Color4b(148, 168, 186)),
            GiantKind.Ogre => (OgreKey, "Ogre", true, true, new Color4b(232, 162, 125)),
            GiantKind.IceOgre => (IceOgreKey, "Ice ogre", true, true, new Color4b(186, 218, 240)),
            GiantKind.IceTroll => (IceTrollKey, "Ice troll", false, false, new Color4b(220, 238, 248)),
            _ => (TrollKey, "Troll", false, false, new Color4b(150, 164, 171)),
        };

        var weapon = resources.Get<WeaponDefinition>(club ? "wooden-club" : "hammer");
        var kit = Arm(weapon, PersonMounts, 1.5f, static clip => clip, null, centaurCharge: false, scrapeTime: 0);
        var slam = kit.Actions.Single();
        var hit = slam.Hits.Single();
        // Tip the longer weapon up at the wrist so its striking end finishes at ground level.
        var grip = Similarity2D.FromRotation(club ? .37f : .32f);
        var held = kit.Held with { Pieces = [.. kit.Held.Pieces.Select(piece => piece.Transformed(grip))] };

        var worn = ImmutableArray.CreateBuilder<Worn>();
        if (kind == GiantKind.Jotun)
        {
            var boot = resources.Get<CharacterPart>("gear/boot");
            var bootScale = Similarity2D.FromScale(1.65f);
            worn.Add(new Worn("torn-shirt", PersonSkeleton.BodyArt, GiantBody.TornShirt(PersonSkeleton.BodyArt)));
            worn.Add(new Worn("boot-left", PersonSkeleton.LeftFootArt, boot.Bind(PersonSkeleton.LeftFootArt).Transformed(bootScale)));
            worn.Add(new Worn("boot-right", PersonSkeleton.RightFootArt, boot.Bind(PersonSkeleton.RightFootArt).Transformed(bootScale)));
        }
        else
        {
            var wrapColor = kind switch
            {
                GiantKind.Ogre => PersonWardrobe.HideOchre,
                GiantKind.IceOgre => GiantBody.IceOgreWrapColor,
                GiantKind.IceTroll => GiantBody.IceTrollWrapColor,
                _ => PersonWardrobe.HideRusset,
            };
            var wrap = PersonWardrobe.HideWrap(PersonSkeleton.BodyArt, wrapColor,
                wide: true, layer: -.12f).Transformed(Similarity2D.FromScale(fat ? 1.95f : 1.4f));
            worn.Add(new Worn("hide-wrap", PersonSkeleton.BodyArt, wrap));
        }
        worn.Add(held);

        var character = new Combatant
        {
            Name = key,
            Skeleton = GiantBody.Skeleton(kind),
            Body = GiantBody.Build(kind, PersonBuild.CombatContacts),
            Worn = worn.ToImmutable(),
            Movement = Rectangle2D.FromSize(fat ? 1.03f : .83f, 2.56f, new(0, 1.28f)),
            Colliders = PersonLegHurt(GiantBody.Legs, 1.5f),
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = HumanoidClips.Idle,
                [CharacterAnimator.Walk] = HumanoidClips.HeavyWalk,
                [CharacterAnimator.Run] = HumanoidClips.Run,
                [CharacterAnimator.Hit] = HumanoidClips.Hit,
                [CharacterAnimator.Death] = HumanoidClips.HeavyDeath,
                ["jump"] = HumanoidClips.StandingJump,
            },
            // A giant can take a hit through the downswing, then is vulnerable during recovery.
            Actions = [slam with
            {
                UninterruptibleUntil = hit.Finish,
                Hits = [hit with { Strike = hit.Strike with { Damage = 6 } }],
            }],
        };
        return new(name, character, new()
        {
            WalkSpeed = 1.45f, Range = 1.85f, VerticalRange = 1.25f, Cooldown = .65f, RespectTerrain = true,
        })
        {
            Health = 32,
            KnockbackResistance = 4,
            EditorColor = color,
        };
    }
}
