using App2d.Core.Assets;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.IO;
using App2d.Core.Json;
using App2d.Core.Validation;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using System.Text.Json;

namespace App2d.Levels;

/// <summary>
/// Where the game's levels are and how one becomes a world. A level is a folder under the levels folder holding a
/// <c>world.json</c>, its map databases and its objects. <c>open-world.json</c> names the one that the game opens.
/// </summary>
public static class LevelFiles
{
    private const string OpenWorldFileName = "open-world.json";

    public static string Root => AssetPaths.Current.Levels;

    /// <summary>Where new worlds are made. Git ignores the folder, and one that is kept is copied from there to the levels.</summary>
    public static string GeneratedWorlds => Path.GetFullPath(Path.Combine(Root, "..", "..", "..", "artifacts", "worlds"));

    /// <summary>The folder name of the world that the game opens.</summary>
    public static string OpenedWorld(string levelsFolder)
    {
        var file = JsonSerializer.Deserialize<OpenWorldFile>(File.ReadAllText(Path.Combine(levelsFolder, OpenWorldFileName)), JsonProfiles.StrictCamelCase);
        return string.IsNullOrWhiteSpace(file?.World) ? throw new InvalidDataException($"{OpenWorldFileName} must name a world.") : file.World;
    }

    /// <summary>Makes a folder of the levels the world that the game opens.</summary>
    public static void SetOpenedWorld(string name, string levelsFolder)
    {
        Ensure.NotNullOrWhiteSpace(name);
        AtomicFile.WriteAllText(Path.Combine(levelsFolder, OpenWorldFileName), JsonSerializer.Serialize(new OpenWorldFile(name), JsonProfiles.StrictCamelCase));
    }

    /// <summary>Whether a folder, wherever it is, is the one that the game opens.</summary>
    public static bool IsOpenedWorld(string folder, string levelsFolder) => string.Equals(folder, Path.Combine(levelsFolder, OpenedWorld(levelsFolder)), StringComparison.OrdinalIgnoreCase);

    /// <summary>Loads a level by its folder name, or from the path of a <c>world.json</c> anywhere.</summary>
    public static LevelData Load(string level) => Load(level, Root);

    public static LevelData Load(string level, string levelsFolder) => WorldFile.Load(level.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? Path.GetFullPath(level) : Path.Combine(levelsFolder, level, "world.json"));

    /// <summary>How the hero moves: the game's movement tuning with the size of the hero's body.</summary>
    public static Traversal HeroTraversal()
    {
        var movement = ShapeBounds2D.Calculate(Roster.Hero.Movement);
        var height = MathF.Round(WorldUnits.AuthoredToWorld(movement.Height) / 4f) * 4f;
        return GameResources.Shared.Get<Traversal>("player-tuning") with { PlayerColliderSize = new(WorldUnits.AuthoredToWorld(movement.Width), height), PlayerColliderCenterOffsetX = WorldUnits.AuthoredToWorld(movement.Center.X) };
    }

    /// <summary>Everything a world needs to play a level: the level's content, and the player's size and abilities from the hero.</summary>
    public static WorldSetup CreateSetup(LevelData level, SavedProgress? progress, bool ghostDeath = false)
    {
        var things = level.PositionThings.Where(thing => ThingTypes.Require(thing.TypeKey).WorldKind is not null).Select(ThingTypes.ToRuntime).ToArray();
        return new(HeroTraversal(), level.TileMap, things)
        {
            PlayerMaximumHealth = Roster.HeroHealth,
            Spells = GameResources.Shared.Get<SpellTuning>("player-spells"),
            Objects = level.Objects,
            GiantTrees = level.GiantTrees,
            SavedProgress = progress,
            GhostDeath = ghostDeath,
        };
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "Instantiated by System.Text.Json.")]
    private sealed record OpenWorldFile(string World);
}
