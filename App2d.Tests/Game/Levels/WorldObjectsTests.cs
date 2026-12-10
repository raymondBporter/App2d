using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace App2d.Tests.Game.Levels;

public sealed class WorldObjectsTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "app2d-world-objects-" + Guid.NewGuid().ToString("N"));
    private readonly WorldFile.WorldDocument _document;

    public WorldObjectsTests()
    {
        Directory.CreateDirectory(_root);
        using (var database = LevelDatabase.Open(Path.Combine(_root, "map.db")))
            database.Save(new EditableTileMap2D(32, 32, 32, 32, Vector2f.Zero, ["dark-cave"]), 0);
        ObjectAsset2D.Load(Path.Combine(TestAssetPath.StaticRoot, "levels", "cavern", "objects", "lift.json"))
            .Save(Path.Combine(_root, "lift.json"));
        _document = new(1, [new("test", "Test", 0, [new("test", "Test", 0, "map.db")])]);
    }

    [Fact]
    public void MapDatabaseObjectDefinitionsBecomePlacementsWithWorldThingIds()
    {
        using (var database = LevelDatabase.Open(Path.Combine(_root, "map.db")))
        {
            var definition = database.CreateThingDefinition(LevelDatabase.ObjectTypeKey, "Lift", "lift.json");
            database.CreatePositionThing(new(definition.DefinitionId, "first", true, 200f, 300f));
            database.CreatePositionThing(new(definition.DefinitionId, "second", true, 500f, 600f));
        }
        using var world = Load(_document);
        Assert.Equal(2, world.Objects.Count);
        Assert.Same(world.Objects[0].Asset, world.Objects[1].Asset);
        Assert.Equal(world.Maps[0].WorldThingId(1).ToString(), world.Objects[0].Id);
        Assert.Equal(new Vector2f(500f, 600f), world.Objects[1].Position);
        Assert.Equal(_root, world.Root);
    }

    [Fact]
    public void DatabaseRotationOrientsTheObjectItsPathAndItsBlockingFace()
    {
        var asset = ObjectAsset2D.Load(Path.Combine(_root, "lift.json"));
        var decoration = asset with { Id = "decoration", Physics = null, Surface = null };
        decoration.Save(Path.Combine(_root, "decoration.json"));
        const float rotation = MathF.PI / 2f;
        var origin = new Vector2f(500f, 500f);
        using (var database = LevelDatabase.Open(Path.Combine(_root, "map.db")))
        {
            var liftType = database.CreateThingDefinition(LevelDatabase.ObjectTypeKey, "Lift", "lift.json");
            var artType = database.CreateThingDefinition(LevelDatabase.ObjectTypeKey, "Decoration", "decoration.json");
            database.CreatePositionThing(new(liftType.DefinitionId, null, true, origin.X, origin.Y, rotation));
            database.CreatePositionThing(new(artType.DefinitionId, null, true, origin.X, origin.Y, rotation));
        }

        using var level = Load(_document);
        using var world = new World(LevelFiles.CreateSetup(level, null));
        var lift = world.Level.Objects[0];
        var art = world.Level.Objects[1];
        var body = Assert.IsType<RigidBody2D>(lift.Body);
        Assert.Equal(rotation, lift.Rotation, 5);
        Assert.Equal(rotation, art.Rotation);
        Assert.Null(art.Body);
        Assert.Equal(asset.Bounds().Width, body.WorldBounds.Height, 3);
        Assert.Equal(asset.Bounds().Height, body.WorldBounds.Width, 3);
        var surface = PlatformRules.Attach(world.Physics).Surface(body);
        Assert.InRange(Vector2f.Distance(-Vector2f.UnitX, surface.OneWaySurfaceNormal!.Value), 0f, .00001f);

        var local = asset.Motion!.CreateMotion();
        const float seconds = .75f;
        var expected = origin + local.Position(seconds).PerpCcw;
        world.Level.UpdateWorldMotion(seconds);
        world.Physics.Step(seconds);
        Assert.InRange(Vector2f.Distance(expected, lift.Position), 0f, .005f);
        Assert.InRange(Vector2f.Distance(expected, art.Position), 0f, .0001f);

        body.Rotation = 0f;
        Assert.Equal(Vector2f.UnitY, surface.OneWaySurfaceNormal);
    }

    [Fact]
    public void ManifestObjectPlacementsAreRejectedAsUnknownMembers()
    {
        var document = JsonNode.Parse(JsonSerializer.Serialize(_document, GeometryJson2D.JsonOptions))!;
        document["objects"] = new JsonArray();
        var path = Path.Combine(_root, "world.json");
        File.WriteAllText(path, document.ToJsonString());
        Assert.Contains("objects", Assert.Throws<InvalidDataException>(() => WorldFile.Load(path)).Message);
    }

    [Fact]
    public void DisabledObjectThingsAreNotPlaced()
    {
        using (var database = LevelDatabase.Open(Path.Combine(_root, "map.db")))
        {
            var definition = database.CreateThingDefinition(LevelDatabase.ObjectTypeKey, "Lift", "lift.json");
            database.CreatePositionThing(new(definition.DefinitionId, "running", true, 200f, 300f));
            database.CreatePositionThing(new(definition.DefinitionId, "parked", false, 500f, 600f));
        }
        using var world = Load(_document);
        Assert.Equal(2, world.PositionThings.Count);
        Assert.Equal(new Vector2f(200f, 300f), Assert.Single(world.Objects).Position);
    }

    [Fact]
    public void ObjectDefinitionWithAnInvalidAssetNamesTheDefinitionAndMap()
    {
        File.WriteAllText(Path.Combine(_root, "invalid.json"), "{ \"format\": \"app2d-object\", \"id\": \"invalid\" }");
        using (var database = LevelDatabase.Open(Path.Combine(_root, "map.db")))
        {
            var definition = database.CreateThingDefinition(LevelDatabase.ObjectTypeKey, "Ghost", "invalid.json");
            database.CreatePositionThing(new(definition.DefinitionId, null, true, 0f, 0f));
        }
        var error = Assert.Throws<InvalidDataException>(() => WorldFile.LoadMap(Path.Combine(_root, "map.db"), "test", "Test", "zone", 0, worldRoot: _root));
        Assert.Contains("'Ghost'", error.Message);
        Assert.Contains("map 'test'", error.Message);
        Assert.Contains("invalid.json", error.Message);
    }

    [Fact]
    public void ObjectDefinitionWithMissingOrEscapingAssetFailsToLoad()
    {
        var assets = new[] { "missing.json", "../lift.json" };
        for (var i = 0; i < assets.Length; i++)
        {
            var path = Path.Combine(_root, $"bad-{i}.db");
            using (var database = LevelDatabase.Open(path))
            {
                database.Save(new EditableTileMap2D(32, 32, 32, 32, Vector2f.Zero, ["dark-cave"]), 0);
                var definition = database.CreateThingDefinition(LevelDatabase.ObjectTypeKey, "Bad", assets[i]);
                database.CreatePositionThing(new(definition.DefinitionId, null, true, 0f, 0f));
            }
            var error = Assert.Throws<InvalidDataException>(() => WorldFile.LoadMap(path, "bad", "Bad", "test", 7, worldRoot: _root));
            Assert.Contains(assets[i], error.Message);
        }
    }

    private LevelData Load(WorldFile.WorldDocument document)
    {
        var path = Path.Combine(_root, "world.json");
        File.WriteAllText(path, JsonSerializer.Serialize(document, GeometryJson2D.JsonOptions));
        return WorldFile.Load(path);
    }

    public void Dispose()
    {
        // The directory is created by this fixture; close its SQLite pools before removing it.
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var mode in new[] { Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWriteCreate })
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(_root, "map.db"),
                Mode = mode
            }.ToString());
            Microsoft.Data.Sqlite.SqliteConnection.ClearPool(connection);
        }
        Directory.Delete(_root, true);
    }
}
