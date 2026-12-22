using App2d.Core.IO;
using App2d.Core.Json;
using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.Levels;
using App2d.Simulation.Player;
using App2d.WorldGeneration.Places;
using System.Text.Json;

namespace App2d.WorldGeneration;

/// <summary>
/// Makes one zone of a saved world again and leaves the rest of the world as it is, with every change by hand. The zone is
/// made before a file is touched, so when it cannot be made, nothing has changed. The files are written one after the other,
/// the map first. If the game stops in between, the world still loads, but <c>world.json</c> or the picture tells of the old zone.
/// </summary>
internal static class ZoneReroll
{
    /// <summary>The map before the last reroll of ground, and its copy while a reroll is being saved.</summary>
    private const string BackupFile = "level.before-reroll.db", CopyFile = "level.next.before-reroll.db";
    private const string ManifestFile = "world.json";

    /// <summary>New ground, and with it everything that stands on it. What was changed by hand in the zone is lost, so the map as it was before stays beside the new one.</summary>
    public static WorldPlan Ground(string folder, WorldPlan plan, int zone, Traversal traversal)
    {
        using var database = OpenMap(folder, plan);
        var old = plan.Zones[Ensure.Index(zone, plan.Zones.Length)];
        var rerolled = plan with { Zones = plan.Zones.SetItem(zone, old with { GroundSeed = Next(old.GroundSeed), EnemySeed = Next(old.EnemySeed) }) };
        var built = ZoneBuilder.Build(rerolled, zone, traversal);
        var things = ZonePopulation.Create(rerolled, built);
        var map = database.Load();
        Ensure.ThrowIfNot(map.TilesetIds.SequenceEqual(Recipes.Tilesets), $"The map in '{folder}' has other tilesets than the generator.", nameof(folder));
        WorldGenerator.Copy(built, map);
        Save(folder, rerolled, database, map, () => database.ReplaceZone(zone, map, WithOneStart(things, built, database, traversal), Path.Combine(folder, CopyFile), Path.Combine(folder, BackupFile)));
        return rerolled;
    }

    /// <summary>New enemies on the floors as they are now, for those that the generator placed and nobody has touched. Nothing by hand is lost, so there is no copy.</summary>
    public static WorldPlan Enemies(string folder, WorldPlan plan, int zone, Traversal traversal)
    {
        using var database = OpenMap(folder, plan);
        var old = plan.Zones[Ensure.Index(zone, plan.Zones.Length)];
        var rerolled = plan with { Zones = plan.Zones.SetItem(zone, old with { EnemySeed = Next(old.EnemySeed) }) };
        var (map, things) = (database.Load(), database.LoadPositionThings());
        var check = new ReachCheck(traversal, ReachGrid.From(map, ThingTypes.ToGiantTrees(things), old.Left, old.Width));
        // A save point keeps enemies away across a border too.
        var keep = things.Where(thing => thing.TypeKey == ThingTypes.SavePoint.TypeKey)
            .Concat(database.LoadThingsOf(zone).Where(thing => IsEnemy(thing) && !thing.Generated))
            .Select(thing => new GeneratedThing(thing.TypeKey, new(thing.X, thing.Y), thing.Asset));
        var enemies = ZonePopulation.Enemies(rerolled.Zones[zone], check, ReachFromGates(plan, zone, check), [.. keep]);
        Save(folder, rerolled, database, map, () => database.ReplaceThings(zone, thing => IsEnemy(thing) && thing.Generated, enemies));
        return rerolled;
    }

    private static ulong Next(ulong seed) => WorldSeeds.Derive(seed, "reroll");

    private static bool IsEnemy(PlacedThing thing) => ThingTypes.Require(thing.TypeKey).Enemy is not null;

    /// <summary>
    /// Opens the map if the plan is the one of its world. With other zones, one would be drawn over parts of its neighbours. With
    /// seeds from before a reroll, those would be saved again, and nobody could tell any more what made the zone that is there.
    /// </summary>
    private static LevelDatabase OpenMap(string folder, WorldPlan plan)
    {
        Ensure.NotNull(plan);
        var path = Path.Combine(folder, WorldFolder.MapFile);
        using (var saved = LevelDatabase.OpenRead(path))
        {
            Ensure.ThrowIfNot(saved.LoadGeneratedZones().Select(zone => (zone.FirstColumn, zone.LastColumn)).SequenceEqual(plan.Zones.Select(zone => (zone.Left, zone.Left + zone.Width - 1))),
                $"The plan has other zones than the map in '{folder}'.", nameof(plan));
        }

        Ensure.ThrowIfNot(ReadManifest(folder).Generator is { } current && current.Zones.SequenceEqual(plan.Zones), $"The plan is not the one that world.json in '{folder}' has now.", nameof(plan));
        return LevelDatabase.Open(path);
    }

    private static WorldFile.WorldDocument ReadManifest(string folder) =>
        Ensure.RequireNotNull(JsonSerializer.Deserialize<WorldFile.WorldDocument>(File.ReadAllText(Path.Combine(folder, ManifestFile)), JsonProfiles.World));

    private static void Save(string folder, WorldPlan plan, LevelDatabase database, EditableTileMap2D map, Action replace)
    {
        // Only the plan in it changes: the name and the briefing may have been written by hand, perhaps just now. A file that cannot be read stops the reroll here, before anything is written.
        var document = ReadManifest(folder);
        replace();
        AtomicFile.WriteAllText(Path.Combine(folder, ManifestFile), JsonSerializer.Serialize(document with { Generator = plan }, JsonProfiles.World));
        WorldPicture.Save(Path.Combine(folder, WorldFolder.PictureFile), map, database.LoadPositionThings(), []);
    }

    /// <summary>
    /// A world has one start, wherever the user has put it. When that is in another zone, the first zone gets none. When it is
    /// in this zone, where the generator puts none, it moves to the nearest floor.
    /// </summary>
    private static IEnumerable<GeneratedThing> WithOneStart(IReadOnlyList<GeneratedThing> things, BuiltZone zone, LevelDatabase database, Traversal traversal)
    {
        var key = ThingTypes.PlayerSpawn.TypeKey;
        if (database.LoadPositionThings().FirstOrDefault(thing => thing.Enabled && thing.TypeKey == key) is not { } start)
        {
            return things;
        }

        if (database.LoadThingsOf(zone.Plan.Index).All(thing => thing.ThingId != start.ThingId))
        {
            return things.Where(thing => thing.TypeKey != key);
        }

        if (things.Any(thing => thing.TypeKey == key))
        {
            return things;
        }

        var floors = from x in Enumerable.Range(zone.Plan.Left, zone.Plan.Width)
                     from y in Enumerable.Range(0, WorldPlan.Height)
                     where zone.Check.CanStand(x, y) && zone.Reach.IsReached(x, y)
                     select StandingPlace.On(new(x, y), traversal);
        return things.Append(new(key, floors.MinBy(floor => (floor - new Vector2f(start.X, start.Y)).Length())));
    }

    /// <summary>The floors that the player reaches from the end of the zone that leads to more of them. By hand, the ground at a gate may have been moved, or the way behind it closed.</summary>
    private static ReachResult ReachFromGates(WorldPlan plan, int zone, ReachCheck check)
    {
        var (left, right) = (check.Grid.Left, check.Grid.Left + check.Grid.Width - 1);
        var gates = new[]
        {
            new Vector2i(zone == 0 ? left + ZoneLayout.EndWall : left, plan.Gates[zone].Ground),
            new Vector2i(zone == plan.Zones.Length - 1 ? right - ZoneLayout.EndWall : right, plan.Gates[zone + 1].Ground),
        };
        var starts = gates.SelectMany(gate => Enumerable.Range(0, WorldPlan.Height).Where(y => check.CanStand(gate.X, y)).OrderBy(y => Math.Abs(y - gate.Y)).Take(1).Select(y => new Vector2i(gate.X, y)));
        return starts.Select(check.From).MaxBy(CountFloors)
            ?? throw new WorldGenerationException(plan.Seed, zone, gates[0], "Nobody can stand at either end of the zone, so no enemy can be reached there.");

        int CountFloors(ReachResult reach) => Enumerable.Range(left, right - left + 1).Sum(x => Enumerable.Range(0, WorldPlan.Height).Count(y => check.CanStand(x, y) && reach.IsReached(x, y)));
    }
}
