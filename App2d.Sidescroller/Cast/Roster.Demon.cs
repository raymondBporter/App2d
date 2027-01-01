using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Player;

namespace App2d.Cast;

public static partial class Roster
{
    private const string DemonKey = "demon";
    public static EnemyType Demon => ResolveEnemy(DemonKey);

    private static EnemyType CreateDemon(GameResources resources)
    {
        var build = new PersonBuild(DemonBody.Legs, DemonBody.Torso, DemonBody.Arms, DemonBody.Width);
        var sword = resources.Get<WeaponDefinition>("sword");
        var held = sword.InHand(PersonSkeleton.SwordHand, 1.65f, "weapon");
        // Lift the tip of the longer blade clear of the ground, including its hit shape.
        var grip = Similarity2D.FromRotation(.27f);
        held = held with { Pieces = [.. held.Pieces.Select(p => p.Transformed(grip)),
            DemonBody.SwordTrim().Transformed(Similarity2D.FromScale(1.65f).Then(grip))] };
        var swing = DemonClips.Slash;
        var dive = DemonClips.Swoop;
        var slash = new Strike(sword.Damage, "hit", Sword: true);
        var character = new Combatant
        {
            Name = DemonKey,
            Skeleton = DemonBody.Skeleton,
            Body = DemonBody.Build(PersonBuild.CombatContacts),
            Worn = [held],
            Movement = build.Movement(),
            Colliders = PersonLegHurt(build.Legs, build.Width),
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = DemonClips.WithWings(OrcClips.Idle, -.16f),
                [CharacterAnimator.Walk] = DemonClips.WithWings(OrcClips.HeavyWalk, .23f),
                [CharacterAnimator.Hit] = DemonClips.WithWings(HumanoidClips.Hit, -.47f),
                [CharacterAnimator.Death] = DemonClips.WithWings(HumanoidClips.HeavyDeath, .86f),
            },
            Actions =
            [
                new(CharacterAnimator.Attack, DemonClips.Cast),
                new(CharacterAnimator.CloseAttack, swing)
                {
                    Hits = [Hit("blade", swing, "strike", "recover", "weapon", slash)],
                    Cues = [Cue("swing", swing, "strike", "swing")],
                },
                new(CharacterAnimator.Pounce, dive)
                {
                    Hits = [Hit("blade", dive, "strike", "recover", "weapon", slash)],
                    Cues = [Cue("takeoff", dive, "takeoff"), Cue("swing", dive, "strike", "swing"), Cue("land", dive, "land", "land")],
                },
            ],
        };
        return new("Demon", character, new()
        {
            WalkSpeed = 1.95f, Range = 1.7f, MeleeRange = 1.7f, PounceRange = 7f,
            ApproachCastRange = 10f, VerticalRange = 1.5f, Cooldown = 1.2f, RespectTerrain = true,
        })
        {
            Health = 24,
            KnockbackResistance = 2.5f,
            Spells = [SpellCatalog.Get(SpellId.Fireball)],
            CastMount = PersonSkeleton.LeftGrip,
            EditorColor = new(220, 48, 42),
        };
    }
}
