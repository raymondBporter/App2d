using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Elementals;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Simulation.Player;
using AirElementalRig = App2d.Core.Library.Actors.Elementals.AirElemental;

namespace App2d.Cast;

public static partial class Roster
{
    private const string EarthKey = "earth-elemental", AirKey = "air-elemental",
        WaterKey = "water-elemental", FireKey = "fire-elemental";

    public static EnemyType EarthElemental => ResolveEnemy(EarthKey);
    public static EnemyType AirElemental => ResolveEnemy(AirKey);
    public static EnemyType WaterElemental => ResolveEnemy(WaterKey);
    public static EnemyType FireElemental => ResolveEnemy(FireKey);

    private static Dictionary<string, SkeletonClip2D> ElementRoles(bool heavy = false) => new()
    {
        [CharacterAnimator.Idle] = HumanoidClips.Idle,
        [CharacterAnimator.Walk] = heavy ? HumanoidClips.HeavyWalk : HumanoidClips.Idle,
        [CharacterAnimator.Hit] = HumanoidClips.Hit,
        [CharacterAnimator.Death] = heavy ? HumanoidClips.HeavyDeath : HumanoidClips.Death,
    };

    private static CharacterAction Punch(string action, int damage) => new(action, HumanoidClips.RightPunch)
    {
        Hits = [Hit("fist", HumanoidClips.RightPunch, "strike", "recover", "right-hand", new(damage))],
    };

    private static EnemyType CreateEarth()
    {
        var build = new PersonBuild(Legs: 1.05f, Torso: 1.15f, Arms: 1.25f, Width: 1.65f);
        var character = new Combatant
        {
            Name = EarthKey,
            Skeleton = build.Skeleton(),
            Movement = Rectangle2D.FromSize(.89f, 2.02f, new(0, 1.01f)),
            Body = ElementalBodies.Earth(PersonBuild.CombatContacts),
            Colliders = PersonLegHurt(build.Legs, build.Width),
            Roles = ElementRoles(heavy: true),
            Actions = [Punch(CharacterAnimator.Attack, 3)],
        };
        return new("Earth elemental", character, new() { Range = 1.02f, WalkSpeed = 1.35f, RespectTerrain = true })
        {
            Health = 8,
            KnockbackResistance = 3,
            EditorColor = new(175, 135, 87)
        };
    }

    private static EnemyType CreateWater()
    {
        var character = new Combatant
        {
            Name = WaterKey,
            Skeleton = PersonSkeleton.Skeleton,
            Movement = PersonBuild.Standard.Movement(),
            Body = ElementalBodies.Water(PersonBuild.CombatContacts),
            Roles = ElementRoles(),
            Actions =
            [
                new(CharacterAnimator.Attack, HumanoidClips.EnergyBlast)
                {
                    Cues = [Cue(CharacterAnimator.Launch, HumanoidClips.EnergyBlast, "release")],
                    LaunchAnchor = (PersonSkeleton.RightGrip, default),
                    Projectile = new(new(.44f, .32f), new(2), Speed: 12, Lifetime: 1.25f, Pointed: true) { Id = ProjectileId.Water }
                },
                Punch(CharacterAnimator.CloseAttack, 1)
            ]
        };
        return new("Water elemental", character, new() { Range = 7, MeleeRange = .9f, Cooldown = 1.25f, RespectTerrain = true })
        {
            Health = 5,
            EditorColor = new(38, 173, 244)
        };
    }

    private static EnemyType CreateFire()
    {
        var character = new Combatant
        {
            Name = FireKey,
            Skeleton = PersonSkeleton.Skeleton,
            Movement = PersonBuild.Standard.Movement(),
            Body = ElementalBodies.Fire(new() { Torso = Layers.HurtRole, Head = Layers.HurtRole }),
            Roles = ElementRoles(),
            Actions = [new(CharacterAnimator.Attack, HumanoidClips.EnergyBlast)]
        };
        return new("Fire elemental", character, new() { Range = 8, Cooldown = 2.2f, RespectTerrain = true })
        {
            Spells = [SpellCatalog.Get(SpellId.Fireball), SpellCatalog.Get(SpellId.Explode), SpellCatalog.Get(SpellId.Flamestrike)],
            Health = 4,
            EditorColor = new(255, 86, 31)
        };
    }

    private static EnemyType CreateAir()
    {
        var character = new Combatant
        {
            Name = AirKey,
            Skeleton = AirElementalRig.Skeleton,
            Movement = Rectangle2D.FromSize(.75f, 1.8f, new(0, .9f)),
            Body = AirElementalRig.BuildBody(Layers.HurtRole),
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = AirElementalRig.Swirl,
                [CharacterAnimator.Walk] = AirElementalRig.Swirl,
                [CharacterAnimator.Death] = AirElementalRig.Dissipate
            },
            Actions = [new(CharacterAnimator.Attack, AirElementalRig.GatherStorm)]
        };
        return new("Air elemental", character, new() { Range = 8, WalkSpeed = 2.5f, Cooldown = 2, RespectTerrain = true })
        {
            Spells = [SpellCatalog.Get(SpellId.Lightning), SpellCatalog.Get(SpellId.EnergyBolt)],
            CastMount = AirElementalRig.Spark,
            Health = 4,
            EditorColor = new(185, 232, 255)
        };
    }
}
