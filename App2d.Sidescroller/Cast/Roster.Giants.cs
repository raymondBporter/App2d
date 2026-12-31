using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Cast;

public static partial class Roster
{
    private const string JotunKey = "jotun";
    private const string TrollKey = "troll";
    public static EnemyType Jotun => ResolveEnemy(JotunKey);
    public static EnemyType Troll => ResolveEnemy(TrollKey);

    private static EnemyType CreateGiant(GameResources resources, string key)
    {
        var jotun = key == JotunKey;
        var weapon = resources.Get<WeaponDefinition>(jotun ? "wooden-club" : "hammer");
        var kit = Arm(weapon, PersonMounts, 1.5f, static clip => clip, null, centaurCharge: false, scrapeTime: 0);
        var slam = kit.Actions.Single();
        var hit = slam.Hits.Single();
        // Tip the longer weapon up at the wrist so its striking end finishes at ground level.
        var grip = Similarity2D.FromRotation(jotun ? .37f : .32f);
        var held = kit.Held with { Pieces = [.. kit.Held.Pieces.Select(piece => piece.Transformed(grip))] };
        var wrap = PersonWardrobe.HideWrap(PersonSkeleton.BodyArt, jotun ? PersonWardrobe.HideOchre : PersonWardrobe.HideRusset,
            wide: true, layer: -.12f).Transformed(Similarity2D.FromScale(jotun ? 1.95f : 1.4f));

        var character = new Combatant
        {
            Name = key,
            Skeleton = GiantBody.Skeleton(jotun),
            Body = GiantBody.Build(jotun, PersonBuild.CombatContacts),
            Worn = [new Worn("hide-wrap", PersonSkeleton.BodyArt, wrap), held],
            Movement = Rectangle2D.FromSize(jotun ? 1.03f : .83f, 2.56f, new(0, 1.28f)),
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
        return new(jotun ? "Jotun" : "Troll", character, new()
        {
            WalkSpeed = 1.45f, Range = 1.85f, VerticalRange = 1.25f, Cooldown = .65f, RespectTerrain = true,
        })
        {
            Health = 32,
            KnockbackResistance = 4,
            EditorColor = jotun ? new(232, 162, 125) : new(150, 164, 171),
        };
    }
}
