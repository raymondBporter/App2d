using System.Collections.Immutable;

namespace App2d.WorldGeneration;

/// <summary>Which zones an enemy is met in: the first zones have only easy ones, and hard ones come last.</summary>
internal enum Difficulty { Easy, Medium, Hard }

/// <summary>A kind of place, and how often a zone uses it compared with its other places.</summary>
internal readonly record struct PlaceChoice(string Place, int Weight);

/// <summary>An enemy of the <see cref="Roster"/>, by its key.</summary>
internal readonly record struct EnemyChoice(string Enemy, Difficulty Difficulty, bool Graveyard = false);

/// <summary>The tilesets of a zone's floors, walls and back walls, as indices into <see cref="Recipes.Tilesets"/>.</summary>
internal readonly record struct ZoneTiles(byte Ground, byte Wall, byte Back);

/// <summary>
/// A kind of zone. A recipe without a theme takes a neighbour's, so it has tiles for every theme. Roughness is from 0 for level
/// ground to 1.
/// </summary>
internal sealed record ZoneRecipe(string Id, ImmutableArray<string> Names, string? Theme, ImmutableDictionary<string, ZoneTiles> Tiles, float Roughness, ImmutableArray<PlaceChoice> Places, ImmutableArray<EnemyChoice> Enemies);

/// <summary>Every kind of zone a world is made of. A new one is one more entry in <see cref="All"/>.</summary>
internal static class Recipes
{
    private const string Prehistoric = "prehistoric";
    private const string Medieval = "medieval";
    private const string Wasteland = "wasteland";

    public static ImmutableArray<string> Tilesets { get; } =
    [
        "ink-prehistoric-ground", "ink-prehistoric-wall",
        "ink-medieval-ground", "ink-medieval-wall",
        "ink-wasteland-ground", "ink-wasteland-wall",
    ];

    public static ImmutableArray<ZoneRecipe> All { get; } =
    [
        new("giant-forest", ["Fernwood", "The Old Growth", "Amber Hollows", "Mossback Woods", "The Deep Green", "Thornroot"],
            Prehistoric, TilesFor(Prehistoric), 0.5f,
            [
                new("terraces", 3), new("rock-arch", 2), new("spike-pit", 2), new("cave-mouth", 2), new("burrow", 3),
                new("tunnel", 2), new("cavern", 1), new("shaft", 1), new("deep-loop", 2),
                new("giant-tree", 7), new("mountain", 1), new("castle-tower", 1),
            ],
            [
                Easy("spear-guard"), Easy("club-caveman"), Easy("rock-thrower"), Easy("cinder-gunner"), Easy("dire-wolf"), Easy("giant-toad"),
                Easy("giant-rat"), Medium("giant-snake"), Medium("giant-spider"), Medium("alligator"), Medium("lizardman"), Medium("bear"), Medium("bull"), Medium("shield-defender"), Medium("hawk"),
                Hard("maul-brute"), Hard("minotaur-club"), Hard("jotun"), Hard("ogre"), Hard("troll"),
            ]),
        new("mountain-range", ["The Teeth", "Greyspine", "Windcut Ridge", "The High Stair", "Ravenpeaks", "Broken Crown"],
            null, TilesFor(Prehistoric, Medieval, Wasteland), 0.9f,
            [
                new("terraces", 4), new("rock-arch", 3), new("spike-pit", 1), new("cave-mouth", 2), new("tunnel", 3),
                new("cavern", 2), new("shaft", 2), new("deep-loop", 2),
                new("mountain", 7), new("castle-tower", 1), new("giant-tree", 1),
            ],
            [
                Easy("cinder-gunner"), Easy("rock-thrower"), Easy("club-caveman"), Easy("spear-guard"), Easy("wolf"), Easy("giant-toad"),
                Easy("giant-rat"), Medium("giant-snake"), Medium("lizardman"), Medium("bear"), Medium("hawk"), Medium("winged-thrower"), Medium("minotaur-spear"),
                Hard("maul-brute"), Hard("winged-centaur"), Hard("centaur-spear"), Hard("drake"), Hard("fire-dragon"), Hard("ice-dragon"),
                Hard("jotun"), Hard("ogre"), Hard("ice-ogre"), Hard("troll"), Hard("ice-troll"),
            ]),
        new("old-kingdom", ["King's Road", "Harrowgate", "The Fallen March", "Stonewatch", "Queensfield", "The Long Wall"],
            Medieval, TilesFor(Medieval), 0.3f,
            [
                new("terraces", 2), new("rock-arch", 1), new("spike-pit", 2), new("small-ruin", 4), new("cave-mouth", 1),
                new("tunnel", 2), new("cavern", 1), new("shaft", 2), new("deep-loop", 2),
                new("castle-tower", 7), new("giant-tree", 1), new("mountain", 1),
            ],
            [
                Easy("spear-guard"), Easy("cinder-gunner"), Easy("rock-thrower"), Easy("club-caveman"),
                Medium("bull"), Medium("swordsman"), Medium("shield-defender"), Medium("centaur-archer"),
                Medium("orc"), Hard("orc-knight"), Hard("orc-magi"),
                Hard("centaur"), Hard("winged-centaur"), Hard("centaur-axe"),
                new("skeleton", Difficulty.Easy, Graveyard: true),
                new("zombie", Difficulty.Easy, Graveyard: true),
                new("diseased-corpse", Difficulty.Medium, Graveyard: true),
                new("mutant", Difficulty.Medium, Graveyard: true),
                new("skeleton-knight", Difficulty.Medium, Graveyard: true),
                new("skeleton-archer", Difficulty.Medium, Graveyard: true),
                new("skeleton-mage", Difficulty.Hard, Graveyard: true),
                new("skeleton-magi", Difficulty.Hard, Graveyard: true),
                new("lich", Difficulty.Hard, Graveyard: true),
                new("ghost", Difficulty.Hard, Graveyard: true),
            ]),
        new("ruined-city", ["Rustfall", "The Sunken Quarter", "Ashmarket", "Glasswaste", "Ironside", "The Last Exchange"],
            Wasteland, TilesFor(Wasteland), 0.6f,
            [
                new("terraces", 2), new("spike-pit", 3), new("small-ruin", 3), new("cave-mouth", 1), new("tunnel", 3),
                new("cavern", 1), new("shaft", 3), new("burrow", 1), new("deep-loop", 2),
                new("ruined-building", 7), new("castle-tower", 1), new("mountain", 1),
            ],
            [
                Easy("club-caveman"), Easy("rock-thrower"), Easy("cinder-gunner"), Easy("spear-guard"),
                Medium("winged-thrower"), Medium("minotaur-sword"), Medium("minotaur-axe"), Medium("centaur-javelin"),
                Hard("centaur-sword"), Hard("centaur-falchion"), Hard("centaur-hammer"), Hard("drake"), Hard("fire-dragon"), Hard("bone-dragon"), Hard("demon"),
            ]),
    ];

    public static ZoneRecipe Require(string id) =>
        All.SingleOrDefault(recipe => string.Equals(recipe.Id, id, StringComparison.Ordinal)) ??
        throw new InvalidOperationException($"Zone recipe '{id}' does not exist.");

    private static ImmutableDictionary<string, ZoneTiles> TilesFor(params string[] themes) => themes.ToImmutableDictionary(theme => theme, Of, StringComparer.Ordinal);

    private static ZoneTiles Of(string theme)
    {
        var ground = Tileset($"ink-{theme}-ground");
        var wall = Tileset($"ink-{theme}-wall");
        return new(ground, wall, wall);
    }

    private static byte Tileset(string name) => (byte)Tilesets.IndexOf(name);

    private static EnemyChoice Easy(string enemy) => new(enemy, Difficulty.Easy);

    private static EnemyChoice Medium(string enemy) => new(enemy, Difficulty.Medium);

    private static EnemyChoice Hard(string enemy) => new(enemy, Difficulty.Hard);
}
