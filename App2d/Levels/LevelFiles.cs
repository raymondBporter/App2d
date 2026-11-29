using App2d.Core.Assets;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Json;
using System.Text.Json;

namespace App2d.Levels;

/// <summary>
/// Where the game's levels are and how one becomes a world. A level is a folder under the levels folder holding a
/// <c>world.json</c>, its map databases and its objects. <c>campaign.json</c> lists the levels played in order.
/// </summary>
internal static class LevelFiles
{
    public static string Root => AssetPaths.Current.Levels;

    /// <summary>The campaign's levels in the order they are played.</summary>
    public static string[] Campaign()
    {
        var file = JsonSerializer.Deserialize<CampaignFile>(File.ReadAllText(Path.Combine(Root, "campaign.json")), JsonProfiles.StrictCamelCase);
        return file is { Levels.Length: > 0 } ? file.Levels : throw new InvalidDataException("campaign.json must list at least one level.");
    }

    /// <summary>Loads a level by its folder name, or from the path of a <c>world.json</c> anywhere.</summary>
    public static WorldAsset2D Load(string level) => WorldFile2D.Load(level.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? Path.GetFullPath(level) : Path.Combine(Root, level, "world.json"));

    /// <summary>Everything a world needs to play a level: the level's content, and the player's size and abilities from the hero.</summary>
    public static WorldSetup CreateSetup(WorldAsset2D level, SavedProgress? progress)
    {
        var movement = ShapeBounds2D.Calculate(GameCharacters.Hero.Movement);
        var height = MathF.Round(GameWorldUnits2D.AuthoredToWorld(movement.Height) / 4f) * 4f;
        var traversal = TraversalMetrics2D.FromGeometry(new(128), .9f, new(GameWorldUnits2D.AuthoredToWorld(movement.Width), height), GameWorldUnits2D.AuthoredToWorld(movement.Center.X));
        var things = level.PositionThings.Where(thing => ThingTypeRegistry2D.Require(thing.TypeKey).WorldKind is not null).Select(ThingTypeRegistry2D.ToRuntime).ToArray();
        return new(traversal, level.TileMap, things)
        {
            PlayerMaximumHealth = GameCharacters.HeroHealth,
            Spells = JsonSerializer.Deserialize<SpellTuning2D>(File.ReadAllText(Path.Combine(AssetPaths.Current.Runtime, "gameplay", "player-spells.json")), JsonProfiles.CaseInsensitive)
                ?? throw new InvalidDataException("Player spell tuning is missing."),
            Objects = level.Objects,
            Zones = level.Zones,
            GiantTrees = level.GiantTrees,
            SavedProgress = progress,
            GoalGuardianThingId = level.GoalGuardianThingId,
        };
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "Instantiated by System.Text.Json.")]
    private sealed record CampaignFile(string[] Levels);
}
