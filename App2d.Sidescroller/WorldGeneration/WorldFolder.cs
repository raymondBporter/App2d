using App2d.Core.Geometry.Primitives;
using App2d.Core.IO;
using App2d.Core.Json;
using App2d.Core.Validation;
using App2d.Levels;
using App2d.Simulation.Level;
using System.Collections.Immutable;
using System.Security;
using System.Text.Json;

namespace App2d.WorldGeneration;

/// <summary>Writes a generated world as an ordinary world folder: <c>world.json</c>, <c>zones.json</c>, one map database and a picture.</summary>
public static class WorldFolder
{
    public const string ManifestFile = "world.json";
    public const string MapFile = "level.db";
    public const string PictureFile = "picture.png";

    public static void GenerateOverworld(string folder, ulong seed, string layout) =>
        Write(folder, WorldGenerator.Create(Overworld.Plan(seed, layout), LevelFiles.HeroTraversal()));

    internal const string ClimbAndDashHint = "{Up} climb  /  {Dash} dash";
    internal const string GamepadClimbAndDashHint = "Left stick up to climb  /  {Dash} dash";

    /// <summary>The keys that the first zones tell the player about, because nothing else in the world does.</summary>
    private static readonly ImmutableArray<(string Hint, string GamepadHint)> KeyHints =
    [
        ("{Jump} jump  /  {LeftWeapon} left hand  /  {RightWeapon} right hand", ""),
        (ClimbAndDashHint, GamepadClimbAndDashHint),
    ];

    internal static void Write(string folder, GeneratedWorld world)
    {
        Ensure.NotNull(world);
        Write(folder, partial =>
        {
            var things = WriteMap(Path.Combine(partial, MapFile), world);
            WriteManifest(partial, world.Plan);
            WorldPicture.Save(Path.Combine(partial, PictureFile), world.Map, things, []);
        });
    }

    /// <summary>The folder appears complete or not at all: it is filled under another name, and renamed as the last act.</summary>
    public static void Write(string folder, Action<string> fill)
    {
        Ensure.NotNullOrWhiteSpace(folder);
        Ensure.NotNull(fill);
        folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        Ensure.ThrowIf(Path.Exists(folder), $"'{folder}' exists already, and a world is never written over.", nameof(folder));
        var partial = folder + ".partial";
        // One that is there already was left by a run that was stopped or could not clean up.
        Discard(partial);
        try
        {
            Directory.CreateDirectory(partial);
            fill(partial);
            LevelDatabase.ReleaseFile(Path.Combine(partial, MapFile));
            Directory.Move(partial, folder);
        }
        catch
        {
            // Cleanup must not hide why the write failed. What stays behind goes when the folder is written again.
            try
            {
                Discard(partial);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException) { }

            throw;
        }
    }

    /// <summary>Writes what follows from the plan alone: <c>world.json</c> and <c>zones.json</c>.</summary>
    public static void WriteManifest(string folder, WorldPlan plan)
    {
        Ensure.NotNull(plan);
        var name = $"World {plan.Seed}";
        var document = new WorldFile.WorldDocument(1, [new("world", name, -1, [new("world", name, 0, MapFile)])])
        {
            Name = name,
            Briefing = plan.Zones[0].Plateau is null ? "Caves below, and mountains, treetops and towers above."
                : $"From {plan.Zones[0].Name} to {plan.Zones[^1].Name}. Look for paths above and below the road.",
            Generator = plan,
        };
        AtomicFile.WriteAllText(Path.Combine(folder, ManifestFile), JsonSerializer.Serialize(document, JsonProfiles.World));
        ZonesFile.Save(Path.Combine(folder, "zones.json"), plan.Zones.Select(ZoneOf));
    }

    public static WorldFile.WorldDocument ReadManifest(string folder) =>
        Ensure.RequireNotNull(JsonSerializer.Deserialize<WorldFile.WorldDocument>(File.ReadAllText(Path.Combine(folder, ManifestFile)), JsonProfiles.World));

    private static Zone ZoneOf(ZonePlan zone)
    {
        var (hint, gamepadHint) = zone.Index < KeyHints.Length ? KeyHints[zone.Index] : ("", "");
        var bounds = Rect2f.Create(new(zone.Left * WorldPlan.TileSize, 0f), new((zone.Left + zone.Width) * WorldPlan.TileSize, WorldPlan.Height * WorldPlan.TileSize));
        return new($"zone-{zone.Index + 1}", zone.Name, bounds) { Theme = zone.Theme, Hint = hint, GamepadHint = gamepadHint };
    }

    private static ImmutableArray<PlacedThing> WriteMap(string path, GeneratedWorld world)
    {
        using var database = LevelDatabase.Open(path);
        database.Save(world.Map, world.Plan.Seed);
        database.WriteGeneratedZones([.. world.Plan.Zones.Select(zone => new GeneratedZone(zone.Index, zone.Left, zone.Left + zone.Width - 1, false))]);
        return database.CreateGeneratedThings(world.Things.SelectMany(zone => zone));
    }

    private static void Discard(string partial)
    {
        if (Directory.Exists(partial))
        {
            LevelDatabase.ReleaseFile(Path.Combine(partial, MapFile));
            Directory.Delete(partial, recursive: true);
        }
    }
}
