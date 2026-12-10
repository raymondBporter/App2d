using App2d.Core.Assets;
using App2d.Core.Geometry.Primitives;
using App2d.Core.IO;
using App2d.Core.Json;
using App2d.Core.Objects;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Simulation.Level;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App2d.Levels;

/// <summary>A map's durable identity and independently editable database.</summary>
public sealed class MapData
{
    /// <summary>Where a player arrives in this map: its spawn thing, or standing on the ground near its left edge.</summary>
    public Vector2f Arrival(float playerHeight, float groundProbe)
    {
        var spawn = PositionThings.FirstOrDefault(t => t.Enabled && t.TypeKey == "player-spawn");
        if (spawn is not null)
        {
            return new(spawn.X, spawn.Y);
        }

        var x = Math.Min(4, TileMap.Width - 1);
        return TileMap.Origin + new Vector2f((x + .5f) * TileMap.TileSize, TileGroundHeights2D.AtColumn(TileMap, x) * TileMap.TileSize + playerHeight / 2 + groundProbe);
    }

    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ZoneId { get; init; }
    public required string DatabasePath { get; init; }
    public required int Identity { get; init; }
    public required EditableTileMap2D TileMap { get; init; }
    public required IReadOnlyList<PlacedThing> PositionThings { get; init; }
    /// <summary>The map's object things as placements, ids already world-wide.</summary>
    public required IReadOnlyList<ObjectPlacement2D> Objects { get; set; }

    // Stable across manifest reordering; namespace zero preserves existing save-point IDs.
    public long WorldThingId(long localId)
    {
        Ensure.Positive(localId);
        Ensure.LessThanOrEqual(localId, uint.MaxValue);

        return ((long)Identity << 32) | localId;
    }
}

/// <summary>How a level introduces itself and is framed. All of it is optional in <c>world.json</c>.</summary>
public sealed record LevelInfo
{
    public string Name { get; init; } = "Untitled level";
    /// <summary>What the player reads before starting.</summary>
    public string Briefing { get; init; } = "";
    /// <summary>What the player reads on reaching the goal.</summary>
    public string Cleared { get; init; } = "";
    public float Zoom { get; init; } = 1.35f;
    /// <summary>The scenery behind the level: "day" or "dusk".</summary>
    public string Backdrop { get; init; } = "day";
    /// <summary>What the player is told to do while the goal's guardian lives.</summary>
    public string GuardianObjective { get; init; } = "";
    /// <summary>The tip shown when the player is close to the guardian.</summary>
    public string GuardianHint { get; init; } = "";
}

public sealed class LevelData(IReadOnlyList<MapData> maps, ImmutableArray<Zone> zones) : IDisposable
{
    public IReadOnlyList<MapData> Maps { get; } = maps;

    public ImmutableArray<Zone> Zones { get; } = zones;

    public LevelInfo Info { get; init; } = new();
    public ImmutableArray<long> GoalGuardianThingIds { get; init; } = [];
    /// <summary>The folder holding <c>world.json</c>; object asset paths resolve under it.</summary>
    public required string Root { get; init; }
    /// <summary>Every map's object things as placements, in map order.</summary>
    public IReadOnlyList<ObjectPlacement2D> Objects => [.. Maps.SelectMany(m => m.Objects)];

    public ImmutableArray<GiantTree> GiantTrees => LoadGiantTrees();

    public ImmutableArray<GiantTree> LoadGiantTrees() =>
    [
        .. Maps
        .Where(m => Path.GetFileName(m.DatabasePath) == "level.db")
        .SelectMany(m => GiantTreeFile.Load(Path.Combine(Path.GetDirectoryName(m.DatabasePath)!, "giant-trees.json"), m.TileMap))
    ];

    public WorldTileMap2D TileMap { get; } = new WorldTileMap2D(maps.Select(m => m.TileMap));
    public IReadOnlyList<PlacedThing> PositionThings => [.. Maps.SelectMany(m => m.PositionThings.Select(t => t with { ThingId = m.WorldThingId(t.ThingId) }))];
    public void Dispose() => TileMap.Dispose();
}

/// <summary>World manifest: zones own map files; each database stores world-space tile and thing positions.</summary>
public static class WorldFile
{

    public static LevelData Load(string path)
    {
        try
        {
            var text = File.ReadAllText(path);
            var file = JsonSerializer.Deserialize<WorldDocument>(text, JsonProfiles.World)
                ?? throw new InvalidDataException("World document is null.");
            if (file.Version != 1 || file.Zones is null || file.Zones.Count == 0)
            {
                throw new InvalidDataException("Expected world version 1 and at least one zone.");
            }

            var root = Path.GetDirectoryName(Path.GetFullPath(path))!;
            var zoneIds = new HashSet<string>(StringComparer.Ordinal);
            var mapIds = new HashSet<string>(StringComparer.Ordinal);
            var identities = new HashSet<int>();
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var maps = new List<MapData>();
            var zones = ImmutableArray.CreateBuilder<Zone>();
            foreach (var zone in file.Zones)
            {
                if (zone is null || string.IsNullOrWhiteSpace(zone.Id) || string.IsNullOrWhiteSpace(zone.Name) ||
                    !zoneIds.Add(zone.Id) || zone.Maps is null || zone.Maps.Count == 0)
                {
                    throw new InvalidDataException("Zones need unique IDs, names, and at least one map.");
                }

                var min = new Vector2f(float.PositiveInfinity);
                var max = new Vector2f(float.NegativeInfinity);
                foreach (var map in zone.Maps)
                {
                    if (map is null || string.IsNullOrWhiteSpace(map.Id) || string.IsNullOrWhiteSpace(map.Name) ||
                        string.IsNullOrWhiteSpace(map.File) || !mapIds.Add(map.Id) || map.Identity < 0 || !identities.Add(map.Identity))
                    {
                        throw new InvalidDataException("Maps need unique IDs, nonnegative identities, names and file paths.");
                    }

                    var databasePath = Path.GetFullPath(Path.Combine(root, map.File));
                    if (Path.IsPathRooted(map.File) || !databasePath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                        !paths.Add(databasePath))
                    {
                        throw new InvalidDataException("Map files must be unique relative paths within the world directory.");
                    }

                    var loaded = LoadMap(databasePath, map.Id, map.Name, zone.Id, map.Identity, root);
                    maps.Add(loaded);
                    min = Vector2f.Min(min, loaded.TileMap.WorldBounds.Min);
                    max = Vector2f.Max(max, loaded.TileMap.WorldBounds.Max);
                }
                zones.Add(new(zone.Id, zone.Name, Rect2f.Create(min, max), zone.Priority));
            }
            if (file.StartMapId is not null)
            {
                var index = maps.FindIndex(m => m.Id == file.StartMapId);
                Ensure.NonNegative(index);

                var start = maps[index];
                maps.RemoveAt(index);
                maps.Insert(0, start);
            }
            var guardians = ImmutableArray.CreateBuilder<long>();
            if (file.GoalGuardian is { } guardian)
            {
                var map = maps.Find(m => m.Id == guardian.MapId);
                // Version-one manifests may specify a single thingId.
                IReadOnlyList<long> ids = guardian.ThingIds ?? (guardian.ThingId is { } id ? [id] : []);
                if (map is null || ids.Count == 0 || ids.Distinct().Count() != ids.Count)
                    throw new InvalidDataException("Goal guardians need a map and unique placement IDs.");
                foreach (var thingId in ids)
                {
                    if (!map.PositionThings.Any(thing => thing.ThingId == thingId && thing.Enabled))
                        throw new InvalidDataException($"Goal guardian {thingId} in map '{guardian.MapId}' must be an enabled placement.");
                    guardians.Add(map.WorldThingId(thingId));
                }
            }

            // Named regions drawn over the maps, for music and objectives, live beside the manifest.
            var mapZones = zones.ToImmutable();
            var regions = ZonesFile.Load(Path.Combine(root, "zones.json")).Where(region => !zoneIds.Contains(region.Id));
            return new(maps.AsReadOnly(), [.. mapZones, .. regions])
            {
                Root = root,
                GoalGuardianThingIds = guardians.ToImmutable(),
                Info = new()
                {
                    Name = file.Name ?? Path.GetFileName(root),
                    Briefing = file.Briefing ?? "",
                    Cleared = file.Cleared ?? "",
                    Zoom = file.Zoom ?? new LevelInfo().Zoom,
                    Backdrop = file.Backdrop ?? new LevelInfo().Backdrop,
                    GuardianObjective = file.GoalGuardian?.Objective ?? "",
                    GuardianHint = file.GoalGuardian?.Hint ?? "",
                },
            };
        }
        catch (Exception e) when (e is JsonException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException($"Invalid world '{path}': {e.Message}", e);
        }
    }

    /// <summary><paramref name="worldRoot"/> is where object asset paths resolve; the map's own directory when it has no world file.</summary>
    public static MapData LoadMap(string path, string id, string name, string zoneId, int identity, string? worldRoot = null)
    {
        var root = worldRoot ?? Path.GetDirectoryName(Path.GetFullPath(path))!;
        using var database = LevelDatabase.OpenRead(path);
        var result = new MapData
        {
            Id = id,
            Name = name,
            ZoneId = zoneId,
            Identity = identity,
            DatabasePath = path,
            TileMap = database.Load(),
            PositionThings = database.LoadPositionThings(),
            Objects = []
        };
        foreach (var thing in result.PositionThings)
        {
            _ = result.WorldThingId(thing.ThingId);
        }

        result.Objects = LoadMapObjects(root, result);
        return result;
    }

    private static System.Collections.ObjectModel.ReadOnlyCollection<ObjectPlacement2D> LoadMapObjects(string root, MapData map)
    {
        var result = new List<ObjectPlacement2D>();
        var assets = new Dictionary<string, ObjectAsset2D>(StringComparer.OrdinalIgnoreCase);
        foreach (var thing in map.PositionThings)
        {
            // A disabled thing stays an editor row but places nothing.
            if (!thing.Enabled || !string.Equals(thing.TypeKey, LevelDatabase.ObjectTypeKey, StringComparison.Ordinal)) continue;
            ObjectAsset2D? asset;
            try
            {
                var assetPath = ResolveObjectAssetPath(root, thing.Asset ?? "");
                if (!assets.TryGetValue(assetPath, out asset)) assets.Add(assetPath, asset = GameResources.Shared.Resolve(ObjectAsset2D.Load(assetPath)));
            }
            catch (Exception e) when (e is ArgumentException or IOException or InvalidDataException or UnauthorizedAccessException or JsonException or KeyNotFoundException)
            {
                throw new InvalidDataException($"Object definition '{thing.DefinitionName}' in map '{map.Id}' names asset '{thing.Asset}', which cannot be loaded: {e.Message}", e);
            }
            result.Add(ThingTypes.ToPlacement(thing, asset, map.WorldThingId(thing.ThingId)));
        }
        return result.AsReadOnly();
    }

    /// <summary>Object files are beside their world; a name starting "parts/" is one of the objects shared by every level.</summary>
    internal static string ResolveObjectAssetPath(string worldRoot, string asset) => asset.StartsWith("parts/", StringComparison.Ordinal)
        ? FilePaths.ResolveUnderRoot(Path.Combine(AssetPaths.Current.Levels, "objects"), asset["parts/".Length..])
        : FilePaths.ResolveUnderRoot(worldRoot, asset);

    public sealed record WorldDocument(int Version, IReadOnlyList<ZoneDocument> Zones)
    {
        public string? Name { get; init; }
        public string? Briefing { get; init; }
        public string? Cleared { get; init; }
        public float? Zoom { get; init; }
        public string? Backdrop { get; init; }
        public string? StartMapId { get; init; }
        public GoalGuardianDocument? GoalGuardian { get; init; }
    }
    public sealed record GoalGuardianDocument(string MapId, long? ThingId = null)
    {
        public IReadOnlyList<long>? ThingIds { get; init; }
        public string? Objective { get; init; }
        public string? Hint { get; init; }
    }
    public sealed record ZoneDocument(string Id, string Name, int Priority, IReadOnlyList<MapDocument> Maps);

    public sealed record MapDocument(string Id, string Name, [property: JsonRequired] int Identity, string File);
}
