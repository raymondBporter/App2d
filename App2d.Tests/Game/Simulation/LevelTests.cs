using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Input;
using App2d.Core.Json;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Views.Hud;
using System.Text.Json;

namespace App2d.Tests.Game.Simulation;

/// <summary>Builds levels for tests: a map, a physics world of its own and a player-sized body to measure against.</summary>
internal static class TestLevels
{
    public static Traversal Body() => Traversal.ForBody(new(22, 56));

    public static EditableTileMap2D Map() => new(640, 96, 32, 32, new(-512f, -640f));

    public static Level Create(IChunkedTileMap2D map, IReadOnlyList<LevelThing>? things = null, IEnumerable<GiantTree>? giantTrees = null) => Create(map, out _, things, giantTrees);

    public static Level Create(IChunkedTileMap2D map, out PhysicsWorld2D physics, IReadOnlyList<LevelThing>? things = null, IEnumerable<GiantTree>? giantTrees = null)
    {
        physics = new PhysicsWorld2D(new CollisionSystem2D());
        return new Level(Body(), map, physics, new EntityIdAllocator2D(), things, giantTrees: giantTrees);
    }
}

[Collection("Graphics")]
public sealed class LevelTests
{
    [Fact]
    public void SpawnAndSavePointAreWhereTheyWerePlaced()
    {
        var spawn = new Vector2f(123f, -45f);
        var savePoint = new Vector2f(456f, 15f);
        using var level = TestLevels.Create(TestLevels.Map(),
        [
            new(1, ThingKind.PlayerSpawn, "Start", true, spawn),
            new(2, ThingKind.SavePoint, "Midway", true, savePoint)
        ]);

        Assert.Equal(spawn, level.SpawnPoint);
        Assert.Equal(savePoint, Assert.Single(level.SavePoints).Spec.Position);
        Assert.Equal(2, level.FindSavePoint(2)?.ThingId);
        Assert.Null(level.FindSavePoint(999));
    }

    [Fact]
    public void ALevelWithNothingPlacedStillStarts()
    {
        using var level = TestLevels.Create(TestLevels.Map());

        Assert.True(float.IsFinite(level.SpawnPoint.X));
        Assert.True(float.IsFinite(level.SpawnPoint.Y));
        Assert.Empty(level.SavePoints);
    }

    /// <summary>The world is open: walking to its far side ends nothing.</summary>
    [Fact]
    public void ALevelIsNeverFinished()
    {
        const int columns = 40, groundRows = 4;
        var folder = Path.Combine(Path.GetTempPath(), "app2d-level-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            var map = new EditableTileMap2D(columns, 16, 32f, 32);
            map.Fill((x, y) => y < groundRows ? TileKind2D.Solid : TileKind2D.Empty);
            using (var database = LevelDatabase.Open(Path.Combine(folder, "level.db")))
            {
                database.Save(map, sourceSeed: 0);
            }

            var path = Path.Combine(folder, "world.json");
            var document = new WorldFile.WorldDocument(1, [new("flat", "Flat", 0, [new("flat", "Flat", 0, "level.db")])]);
            File.WriteAllText(path, JsonSerializer.Serialize(document, JsonProfiles.World));
            using var game = new SideScrollerGame(new GameOptions { Level = path, SaveStore = new(Path.Combine(folder, "save.json")), Silent = true });
            var input = new InputState();
            var tick = 0L;

            void Step()
            {
                tick++;
                game.Update(new FrameTime(World.TickSeconds, tick * (double)World.TickSeconds, tick), input);
                input.EndFrame();
            }

            input.SetKey(Keys.Enter, true);
            Step();
            input.SetKey(Keys.Enter, false);
            input.SetKey(Keys.D, true);
            var nearTheEnd = map.WorldBounds.Max.X - 2f * map.TileSize;
            while (game.Session.World.Player.Position.X < nearTheEnd && tick < 600)
            {
                Step();
            }

            Assert.True(game.Session.World.Player.Position.X >= nearTheEnd, "The player should reach the right end.");
            Assert.Equal(LevelScreen.Playing, game.Screen);
        }
        finally
        {
            SmokeLevel.Delete(folder);
        }
    }

    [Fact]
    public void AMapWithAnotherTileSizeIsRefused()
    {
        var map = new EditableTileMap2D(64, 32, 16f, 32);
        Assert.ThrowsAny<ArgumentException>(() => TestLevels.Create(map));
    }
}
