using App2d.Animation;
using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Simulation.Player;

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
            Body = ElementalBody.Earth(),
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
            Body = ElementalBody.Water(),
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
            Body = ElementalBody.Fire(),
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
        const JointId funnel = (JointId)0;
        const MountId wind = (MountId)0, spark = (MountId)1;
        var swirl = new SkeletonClip2D("swirl", 1.2f, loop: true)
        {
            Joints = [new(funnel, Turn: Track.Angle(new(0, -.06f), new(.6f, .06f), new(1.2f, -.06f)))]
        };
        var cast = new SkeletonClip2D("gather-storm", .6f)
        {
            Joints = [new(funnel, Turn: Track.Angle(new(0, 0), new(.45f, .14f), new(.6f, -.2f)))]
        };
        var dissipate = new SkeletonClip2D("dissipate", .55f)
        {
            AttachmentStates = [new("vortex", Track.Held<string>(new(0, "weak"), new(.18f, "gust"), new(.38f, "dust")))]
        };
        var character = new Combatant
        {
            Name = AirKey,
            Skeleton = new(new Joint2D("funnel", Skeleton2D.NoParent, default))
            {
                Mounts = [Mount2D.On("wind", funnel), Mount2D.On("spark", funnel, new(new(.43f, 1.25f)))]
            },
            Movement = Rectangle2D.FromSize(.75f, 1.8f, new(0, .9f)),
            Body = [Attachment.Graphic("twister", wind, ElementalBody.Air(), stateSlot: "vortex",
                colliders: [PartCollider.Of("wind", Layers.HurtRole,
                    ConvexPolygon2D.Create([new(-.12f, .1f), new(.12f, .1f), new(.68f, 1.8f), new(-.68f, 1.8f)]))])],
            Roles = new Dictionary<string, SkeletonClip2D>
            {
                [CharacterAnimator.Idle] = swirl,
                [CharacterAnimator.Walk] = swirl,
                [CharacterAnimator.Death] = dissipate
            },
            Actions = [new(CharacterAnimator.Attack, cast)]
        };
        return new("Air elemental", character, new() { Range = 8, WalkSpeed = 2.5f, Cooldown = 2, RespectTerrain = true })
        {
            Spells = [SpellCatalog.Get(SpellId.Lightning), SpellCatalog.Get(SpellId.EnergyBolt)],
            CastMount = spark,
            Health = 4,
            EditorColor = new(185, 232, 255)
        };
    }
}
