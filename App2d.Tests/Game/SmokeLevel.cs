using App2d.Core.Json;
using App2d.Core.Tiles;
using System.Text.Json;

namespace App2d.Tests.Game;

/// <summary>A small level on disk, for tests that play the real game: flat ground with a ladder, a horse, a save point, a lift and four enemies.</summary>
internal static class SmokeLevel
{
    private const float Tile = 32f;
    private const int GroundRows = 12;

    /// <summary>Writes the level into a new folder and returns the path of its <c>world.json</c>.</summary>
    public static string Write(string folder)
    {
        Directory.CreateDirectory(folder);
        var map = new EditableTileMap2D(200, 48, Tile, 32, new(0f, -GroundRows * Tile), ["ink-prehistoric-ground", "ink-prehistoric-wall"]);
        map.Fill((x, y) => y < GroundRows ? TileKind2D.Solid : TileKind2D.Empty);
        for (var y = GroundRows; y < GroundRows + 6; y++)
        {
            map.SetTile(4, y, new(TileKind2D.Ladder, 1));
        }

        for (var x = 1; x <= 3; x++)
        {
            map.SetTile(x, GroundRows + 5, new(TileKind2D.OneWay, 1));
        }

        File.Copy(TestAssetPath.Lift, Path.Combine(folder, "lift.json"), overwrite: true);
        using (var database = LevelDatabase.Open(Path.Combine(folder, "level.db")))
        {
            database.Save(map, sourceSeed: 0);
            // The ground is at height 0, and nothing falls far.
            Place("player-spawn", 208f, 34f);
            Place("horse", 300f, 70f);
            Place("save-point", 368f, 34f);
            Place("rabble-07", 600f, 40f);
            Place("rabble-01", 752f, 48f);
            Place("spear-guard", 1140f, 40f);
            Place("centaur", 1215f, 48f);
            // High over the trailhead, out of the way: it is here to be drawn.
            var lift = database.CreateThingDefinition(LevelDatabase.ObjectTypeKey, "Lift", "lift.json");
            database.CreatePositionThing(new(lift.DefinitionId, null, true, 200f, 420f));

            void Place(string typeKey, float x, float y) => database.CreatePositionThing(new(database.CreateThingDefinition(typeKey, typeKey).DefinitionId, null, true, x, y));
        }

        var path = Path.Combine(folder, "world.json");
        var document = new WorldFile.WorldDocument(1, [new("smoke", "Smoke level", 0, [new("smoke", "Smoke level", 0, "level.db")])]) { Name = "Smoke level", Briefing = "Run to the right.", Zoom = 1.7f, Backdrop = "dusk" };
        File.WriteAllText(path, JsonSerializer.Serialize(document, JsonProfiles.World));
        return path;
    }

    /// <summary>Writes the level into a new folder of levels, as the world that the game opens, and returns its name.</summary>
    public static string WriteOpened(string levelsFolder)
    {
        const string Name = "smoke";
        Write(Path.Combine(levelsFolder, Name));
        LevelFiles.SetOpenedWorld(Name, levelsFolder);
        return Name;
    }

    /// <summary>
    /// Deletes a test's folder with the levels in it. SQLite holds on to their files until it is told to let go: of these files and
    /// not of all, or a test that runs at the same time loses a connection it has just opened.
    /// </summary>
    public static void Delete(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(folder, "*.db", SearchOption.AllDirectories))
        {
            LevelDatabase.ReleaseFile(file);
        }

        Directory.Delete(folder, recursive: true);
    }
}
