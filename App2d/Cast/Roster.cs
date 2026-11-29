using App2d.Core.Animation;
using App2d.Core.Characters.Skeletons;
using App2d.Core.Geometry.Shapes;

namespace App2d.Cast;

/// <summary>
/// The game's cast: the player and every kind of enemy. Each is a skeleton, what is drawn on it, the clips it plays, its
/// actions with their hits, and the shapes that follow it. Lengths are in the skeleton's units, about 1.8 for a standing
/// person. To add an enemy, write its <see cref="EnemyType"/> beside the others and list it in <see cref="Enemies"/>: levels
/// can then place it by its key and the level editor offers it.
/// </summary>
public static partial class Roster
{
    // The enemies are made by field initializers spread over this class's files; the list is filled here, after all of them.
    static Roster() => Enemies = [SpearGuard, StalkerPest, CinderGunner, MaulBrute, ClubCaveman, RockThrower, BabyTriceratops, ShieldDefender, FlyingPterosaur, Centaur];

    /// <summary>Every kind of enemy.</summary>
    public static IReadOnlyList<EnemyType> Enemies { get; }

    /// <summary>The kind of enemy a level calls by this key, or null when there is none.</summary>
    public static EnemyType? Enemy(string key) => Enemies.FirstOrDefault(type => type.Key == key);

    /// <summary>A hit that is open between two of its clip's markers.</summary>
    private static HitWindow Hit(string group, SkeletonClip2D clip, string from, string to, int collider, Strike strike) =>
        new(group, clip.Marker(from)!.Value, clip.Marker(to)!.Value, collider, strike);

    /// <summary>Something that happens at one of its clip's markers.</summary>
    private static ActionCue Cue(string name, SkeletonClip2D clip, string marker, string? sound = null) => new(name, clip.Marker(marker)!.Value, sound);

    private static Rectangle2D Box(float width, float height, Vector2f center = default) => Rectangle2D.Builder.FromSize(width, height, center);
}
