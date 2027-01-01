using App2d.Core.Animation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>
/// The game's cast: the player and every kind of enemy. Each is a skeleton, what is drawn on it, the clips it plays, its
/// actions with their hits, and the shapes that follow it. Lengths are in the skeleton's units, about 1.8 for a standing
/// person. Register an enemy's key and factory in <c>EnemyDefinitions</c> to make it available to levels and the map editor.
/// </summary>
public static partial class Roster
{
    private static readonly (string Key, Func<GameResources, EnemyType> Create)[] EnemyDefinitions =
    [
        (SpearGuardKey, resources => CreateHumanoid(resources, SpearGuardRecipe())),
        (CinderArcherKey, resources => CreateHumanoid(resources, CinderArcherRecipe())),
        (MaulBruteKey, resources => CreateHumanoid(resources, MaulBruteRecipe())),
        (ClubCavemanKey, resources => CreateHumanoid(resources, ClubCavemanRecipe())),
        (JotunKey, resources => CreateGiant(resources, GiantKind.Jotun)),
        (OgreKey, resources => CreateGiant(resources, GiantKind.Ogre)),
        (IceOgreKey, resources => CreateGiant(resources, GiantKind.IceOgre)),
        (TrollKey, resources => CreateGiant(resources, GiantKind.Troll)),
        (IceTrollKey, resources => CreateGiant(resources, GiantKind.IceTroll)),
        (DemonKey, CreateDemon),
        (OrcKey, resources => CreateOrc(resources, knight: false)),
        (OrcKnightKey, resources => CreateOrc(resources, knight: true)),
        (OrcMagiKey, _ => CreateOrcMagi()),
        (RockThrowerKey, resources => CreateHumanoid(resources, RockThrowerRecipe())),
        .. AnimalDefinitions(),
        (BullKey, _ => CreateBull()),
        (BearKey, _ => CreateBear(BearKey, "Brown bear", CreatureBodies.Bear, new(125, 83, 59))),
        (BlackBearKey, _ => CreateBear(BlackBearKey, "Black bear", CreatureBodies.BlackBear, new(34, 39, 51))),
        (GrizzlyBearKey, _ => CreateBear(GrizzlyBearKey, "Grizzly bear", CreatureBodies.GrizzlyBear, new(70, 51, 49))),
        (PolarBearKey, _ => CreateBear(PolarBearKey, "Polar bear", CreatureBodies.PolarBear, new(255, 249, 230))),
        (WolfKey, _ => CreateWolf(WolfKey, "Grey wolf", CreatureBodies.Wolf, new(145, 150, 156))),
        (DireWolfKey, _ => CreateWolf(DireWolfKey, "Dire wolf", CreatureBodies.DireWolf, new(72, 68, 82))),
        (TimberWolfKey, _ => CreateWolf(TimberWolfKey, "Timber wolf", CreatureBodies.TimberWolf, new(189, 131, 80))),
        (WhiteWolfKey, _ => CreateWolf(WhiteWolfKey, "White wolf", CreatureBodies.WhiteWolf, new(237, 245, 252))),
        (GiantToadKey, _ => CreateGiantToad()),
        (GiantRatKey, _ => CreateGiantRat()),
        (RatmanKey, resources => CreateRatman(resources)),
        (LizardmanKey, resources => CreateLizardman(resources)),
        (GiantSnakeKey, _ => CreateSnake(GiantSnakeKey, "Giant snake", CreatureBodies.GiantSnake, new(65, 140, 96))),
        (IceSerpentKey, _ => CreateSnake(IceSerpentKey, "Ice serpent", CreatureBodies.IceSerpent, new(64, 157, 210))),
        (GiantSpiderKey, _ => CreateGiantSpider()),
        (AlligatorKey, _ => CreateAlligator()),
        (ShieldDefenderKey, resources => CreateHumanoid(resources, ShieldDefenderRecipe())),
        (SwordsmanKey, resources => CreateHumanoid(resources, SwordsmanRecipe())),
        (SkeletonKey, resources => CreateUndead(resources, SkeletonKey)),
        (ZombieKey, _ => CreateZombie()),
        (DiseasedCorpseKey, _ => CreateDiseasedCorpse()),
        (MutantKey, _ => CreateMutant()),
        (LichKey, _ => CreateLich()),
        (GhostKey, _ => CreateGhost()),
        (SkeletonKnightKey, resources => CreateUndead(resources, SkeletonKnightKey)),
        (SkeletonMageKey, resources => CreateUndead(resources, SkeletonMageKey)),
        (SkeletonMagiKey, resources => CreateUndead(resources, SkeletonMagiKey)),
        (SkeletonArcherKey, resources => CreateUndead(resources, SkeletonArcherKey)),
        (EarthKey, _ => CreateEarth()),
        (AirKey, _ => CreateAir()),
        (WaterKey, _ => CreateWater()),
        (FireKey, _ => CreateFire()),
        (WingedThrowerKey, resources => CreateHumanoid(resources, WingedThrowerRecipe())),
        (WingedCentaurKey, resources => CreateCentaur(resources, WeaponId.Bow, winged: true)),
        (HawkKey, _ => CreateHawk()),
        (FireDragonKey, _ => CreateFireDragon()),
        (IceDragonKey, _ => CreateIceDragon()),
        (BoneDragonKey, _ => CreateBoneDragon()),
        (DrakeKey, _ => CreateDrake()),
        (CentaurKey, resources => CreateCentaur(resources, WeaponId.Spear)),
        (CentaurArcherKey, resources => CreateCentaur(resources, WeaponId.Bow)),
        (CentaurSwordKey, resources => CreateArmoredCentaur(resources, CentaurSwordKey, "Centaur swordsman", WeaponId.Sword, armorSeed: 101)),
        (CentaurFalchionKey, resources => CreateArmoredCentaur(resources, CentaurFalchionKey, "Centaur reaver", WeaponId.Falchion, armorSeed: 203)),
        (CentaurSpearKey, resources => CreateArmoredCentaur(resources, CentaurSpearKey, "Centaur lancer", WeaponId.ShortSpear, armorSeed: 409)),
        (CentaurJavelinKey, resources => CreateArmoredCentaur(resources, CentaurJavelinKey, "Centaur javelineer", WeaponId.ThrowingSpears, armorSeed: 517)),
        (CentaurHammerKey, resources => CreateArmoredCentaur(resources, CentaurHammerKey, "Centaur mauler", WeaponId.Hammer, armorSeed: 623)),
        (CentaurAxeKey, resources => CreateArmoredCentaur(resources, CentaurAxeKey, "Centaur axeman", WeaponId.Axe, armorSeed: 731)),
        (MinotaurSwordKey, resources => CreateHumanoid(resources, MinotaurRecipe(MinotaurSwordKey, "Minotaur swordsman", WeaponId.Sword, armorSeed: 811))),
        (MinotaurFalchionKey, resources => CreateHumanoid(resources, MinotaurRecipe(MinotaurFalchionKey, "Minotaur reaver", WeaponId.Falchion, armorSeed: 929))),
        (MinotaurHammerKey, resources => CreateHumanoid(resources, MinotaurRecipe(MinotaurHammerKey, "Minotaur mauler", WeaponId.Hammer, armorSeed: 1033))),
        (MinotaurClubKey, resources => CreateHumanoid(resources, MinotaurRecipe(MinotaurClubKey, "Minotaur bruiser", WeaponId.WoodenClub, armorSeed: 1151))),
        (MinotaurAxeKey, resources => CreateHumanoid(resources, MinotaurRecipe(MinotaurAxeKey, "Minotaur chopper", WeaponId.Axe, armorSeed: 1277))),
        (MinotaurSpearKey, resources => CreateHumanoid(resources, MinotaurRecipe(MinotaurSpearKey, "Minotaur pikeman", WeaponId.Spear, armorSeed: 1399))),
        .. Enumerable.Range(1, RabbleCount).Select(RabbleDefinition),
    ];

    private static readonly Lazy<EnemyType[]> AllEnemies = new(() => [.. EnemyDefinitions.Select(definition => ResolveEnemy(definition.Key))]);

    internal static void RegisterCharacters(GameResources resources)
    {
        resources.Register(HeroKey, () => CreateHero(resources), source: "Roster.Hero.cs");
        foreach (var (key, create) in EnemyDefinitions)
        {
            resources.Register(key, () => create(resources), source: nameof(Roster));
        }
        foreach (var (key, create) in MountDefinitions)
        {
            resources.Register(key, () => create(resources), source: nameof(Roster));
        }
    }

    /// <summary>Every kind of enemy.</summary>
    public static IReadOnlyList<EnemyType> Enemies => AllEnemies.Value;

    private static EnemyType ResolveEnemy(string key) => GameResources.Shared.Get<EnemyType>(key);

    /// <summary>
    /// The three-swing sword combo for anyone on the standard person skeleton: each swing goes on to the next and strikes with
    /// the equipped weapon's blade collider on the swinging hand mount.
    /// </summary>
    private static ImmutableArray<CharacterAction> SwordCombo(Strike blade, string collider = "weapon")
    {
        CharacterAction Swing(string name, SkeletonClip2D clip, string next, SkeletonClip2D recovery) => new(name, clip)
        {
            Hits = [Hit("blade", clip, "strike", "recover", collider, blade)],
            Cues = [Cue("swing", clip, "strike", "swing")],
            Next = next,
            Recovery = recovery,
        };
        return
        [
            Swing("attack", HumanoidClips.SideSlash, "follow-up", HumanoidClips.SheatheFromForehand),
            Swing("follow-up", HumanoidClips.BackhandSlash, "forehand", HumanoidClips.SheatheFromBackhand),
            Swing("forehand", HumanoidClips.ForehandSlash, "follow-up", HumanoidClips.SheatheFromForehand),
        ];
    }

    /// <summary>Pose-rotating thigh and shin capsules that complement <see cref="PersonBody"/>'s torso, head, and feet hurt shapes.</summary>
    private static ImmutableArray<CharacterCollider> PersonLegHurt(float legs = 1f, float width = 1f)
    {
        var thigh = Capsule2.Create(Vector2f.Zero, new(0f, 0.3986f * legs), 0.11f * width);
        var shin = Capsule2.Create(Vector2f.Zero, new(0f, 0.3946f * legs), 0.095f * width);
        return
        [
            CharacterCollider.OnMount("left-thigh", Layers.HurtRole, thigh, PersonSkeleton.LeftThighArt),
            CharacterCollider.OnMount("right-thigh", Layers.HurtRole, thigh, PersonSkeleton.RightThighArt),
            CharacterCollider.OnMount("left-shin", Layers.HurtRole, shin, PersonSkeleton.LeftShinArt),
            CharacterCollider.OnMount("right-shin", Layers.HurtRole, shin, PersonSkeleton.RightShinArt),
        ];
    }

    /// <summary>A hit that is open between two of its clip's markers.</summary>
    private static HitWindow Hit(string group, SkeletonClip2D clip, string from, string to, string collider, Strike strike) =>
        new(group, clip.Marker(from)!.Value, clip.Marker(to)!.Value, collider, strike);

    /// <summary>Something that happens at one of its clip's markers.</summary>
    private static ActionCue Cue(string name, SkeletonClip2D clip, string marker, string? sound = null) => new(name, clip.Marker(marker)!.Value, sound);
}
