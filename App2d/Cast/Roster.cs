using App2d.Core.Animation;
using App2d.Simulation.Player;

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
        (SpearGuardKey, CreateSpearGuard),
        (StalkerPestKey, _ => CreateStalkerPest()),
        (CinderArcherKey, CreateCinderArcher),
        (MaulBruteKey, CreateMaulBrute),
        (ClubCavemanKey, CreateClubCaveman),
        (RockThrowerKey, CreateRockThrower),
        (BabyTriceratopsKey, _ => CreateBabyTriceratops()),
        (ShieldDefenderKey, CreateShieldDefender),
        (FlyingPterosaurKey, _ => CreateFlyingPterosaur()),
        (CentaurKey, resources => CreateCentaur(resources, WeaponId.Spear)),
        (CentaurArcherKey, resources => CreateCentaur(resources, WeaponId.Bow)),
    ];

    private static readonly Lazy<EnemyType[]> AllEnemies = new(() => [.. EnemyDefinitions.Select(definition => ResolveEnemy(definition.Key))]);

    internal static void RegisterCharacters(GameResources resources)
    {
        resources.Register(HeroKey, () => CreateHero(resources), source: "Roster.Hero.cs");
        foreach (var (key, create) in EnemyDefinitions)
        {
            resources.Register(key, () => create(resources), source: nameof(Roster));
        }
    }

    /// <summary>Every kind of enemy.</summary>
    public static IReadOnlyList<EnemyType> Enemies => AllEnemies.Value;

    /// <summary>The kind of enemy a level calls by this key, or null when there is none.</summary>
    public static EnemyType? Enemy(string key)
    {
        foreach (var definition in EnemyDefinitions)
        {
            if (definition.Key == key) return ResolveEnemy(key);
        }
        return null;
    }

    private static EnemyType ResolveEnemy(string key) => GameResources.Shared.Get<EnemyType>(key);

    /// <summary>A hit that is open between two of its clip's markers.</summary>
    private static HitWindow Hit(string group, SkeletonClip2D clip, string from, string to, int collider, Strike strike) =>
        new(group, clip.Marker(from)!.Value, clip.Marker(to)!.Value, collider, strike);

    /// <summary>Something that happens at one of its clip's markers.</summary>
    private static ActionCue Cue(string name, SkeletonClip2D clip, string marker, string? sound = null) => new(name, clip.Marker(marker)!.Value, sound);
}
