using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Json;
using App2d.Core.Tiles;
using App2d.Simulation.Enemies;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;
using System.Drawing;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>A generated world as a folder on disk: what is in it, and how it plays once it is loaded again.</summary>
public sealed class WorldFolderTests : IDisposable
{
    private const ulong Seed = 1;
    private const float Tile = WorldPlan.TileSize;

    private static readonly Traversal Hero = LevelFiles.HeroTraversal();
    /// <summary>Two zones with a lift, trees and save points in caves and up high.</summary>
    private static readonly Lazy<GeneratedWorld> Small = new(() => WorldGenerator.Create(Seed, Hero, zoneCount: 2));
    private static readonly IEqualityComparer<WorldPlan?> PlanComparer = EqualityComparer<WorldPlan?>.Create((a, b) =>
        a is not null && b is not null && a.Seed == b.Seed && a.Zones.SequenceEqual(b.Zones) && a.Gates.SequenceEqual(b.Gates));

    private readonly string _parent = Directory.CreateTempSubdirectory("app2d-generated-").FullName;

    private string Folder => Path.Combine(_parent, "world");

    [Fact]
    public void AWrittenWorldLoadsAndPlaysThreeHundredTicks()
    {
        using var level = WriteAndLoad(Small.Value);
        Assert.Equal(Small.Value.Things.Sum(zone => zone.Length), level.PositionThings.Count);
        Assert.Equal(Small.Value.Zones.Sum(zone => zone.Lifts.Length), level.Objects.Count);
        Assert.Equal(Small.Value.Zones.SelectMany(zone => zone.Trees).Select(root => ZoneBuilder.TreeAt(root).Root), level.GiantTrees.Select(tree => tree.Root));
        Assert.True(File.Exists(Path.Combine(Folder, WorldFolder.PictureFile)));

        using var world = new World(LevelFiles.CreateSetup(level, null));
        var start = world.Player.Position;
        for (var tick = 0; tick < 10; tick++)
        {
            world.Step(default);
        }

        Assert.True(world.Player.IsGrounded);
        Assert.InRange((world.Player.Position - start).Length(), 0f, Hero.GroundProbeDistance + 0.5f);
        for (var tick = 10; tick < 300; tick++)
        {
            world.Step(default(PlayerCommand) with { MoveX = 1f, JumpHeld = tick % 60 < 20 });
        }

        Assert.True(world.Player.Health.IsAlive);
        Assert.True(world.Player.Position.X - start.X > 30 * Tile, $"The player only came to {world.Player.Position}.");
        Assert.True(world.Player.Position.Y > level.TileMap.WorldBounds.Min.Y);
    }

    /// <summary>Tiles, things and plan are the same, and nothing in a file says when or where it was written.</summary>
    [Fact]
    public void TheSameSeedWritesTheSameFiles()
    {
        var again = Path.Combine(_parent, "again");
        WorldFolder.Write(Folder, Small.Value);
        WorldFolder.Write(again, WorldGenerator.Create(Seed, Hero, zoneCount: 2));
        var files = Directory.GetFiles(Folder).Select(Path.GetFileName).ToArray();
        Assert.Equal(["level.db", "picture.png", "world.json", "zones.json"], files.Order());
        Assert.All(files, file => Assert.True(File.ReadAllBytes(Path.Combine(Folder, file!)).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(again, file!))), $"{file} is not the same twice."));
    }

    [Fact]
    public void EveryThingAndZoneIsMarkedAsGeneratedAndNotYetChanged()
    {
        using var level = WriteAndLoad(Small.Value);
        Assert.All(level.PositionThings, thing => Assert.True(thing.Generated));
        using var database = LevelDatabase.OpenRead(level.Maps[0].DatabasePath);
        Assert.Equal(Small.Value.Plan.Zones.Select(zone => new GeneratedZone(zone.Index, zone.Left, zone.Left + zone.Width - 1, false)), database.LoadGeneratedZones());
    }

    [Fact]
    public void TheTilesAreThoseOfTheZones()
    {
        using var level = WriteAndLoad(Small.Value);
        var map = level.Maps[0].TileMap;
        Assert.Equal(Recipes.Tilesets, map.TilesetIds);
        var backWalls = 0;
        Assert.All(Small.Value.Zones, zone => Assert.All(GeneratedZones.Columns(zone), x =>
        {
            for (var y = 0; y < WorldPlan.Height; y++)
            {
                var tile = map.GetTile(x, y);
                Assert.True((zone.Canvas.Kind(x, y), zone.Canvas.Tileset(x, y)) == (tile.Kind, tile.TilesetIndex), $"Tile {x}, {y} is another than the one in its zone.");
                Assert.True(zone.Canvas.BackWall(x, y) == (tile.HasBackWall ? (byte)(tile.BackWall - 1) : null), $"Tile {x}, {y} has another back wall than in its zone.");
                backWalls += tile.HasBackWall ? 1 : 0;
            }
        }));
        Assert.True(backWalls > 1000, $"Only {backWalls} tiles have a back wall.");
    }

    [Fact]
    public void ThePlanComesBackFromWorldJson()
    {
        // The whole range of a seed must fit through a JSON number.
        var plan = WorldPlan.Create(ulong.MaxValue, zoneCount: 2);
        using var loaded = WriteAndLoad(Small.Value);
        Assert.Equal(Small.Value.Plan, loaded.Plan, PlanComparer);
        WorldFolder.WriteManifest(Folder, plan);
        using var again = WorldFile.Load(Path.Combine(Folder, "world.json"));
        Assert.Equal(plan, again.Plan, PlanComparer);
    }

    [Fact]
    public void APlanWithoutOneOfItsSeedsDoesNotLoad()
    {
        // A seed of 0 is as good as any other, so nobody would notice until a zone is made again.
        using var level = WriteAndLoad(Small.Value);
        Assert.Contains("'seed'", WhyNotLoaded(world => world["generator"]!.AsObject().Remove("seed")), StringComparison.Ordinal);
        Assert.Contains("'groundSeed'", WhyNotLoaded(world => world["generator"]!["zones"]![1]!.AsObject().Remove("groundSeed")), StringComparison.Ordinal);
        Assert.Contains("'enemySeed'", WhyNotLoaded(world => world["generator"]!["zones"]![1]!.AsObject().Remove("enemySeed")), StringComparison.Ordinal);
    }

    [Fact]
    public void ABadPlanSaysInWhichFileAndWhatIsWrong()
    {
        using var level = WriteAndLoad(Small.Value);
        Assert.Contains("Zone 1 has the recipe 'no-such-recipe'", WhyNotLoaded(world => world["generator"]!["zones"]![1]!["recipe"] = "no-such-recipe"), StringComparison.Ordinal);
        Assert.Contains("Zone 1 is null", WhyNotLoaded(world => world["generator"]!["zones"]![1] = null), StringComparison.Ordinal);
        Assert.Contains("Gate 2 is null", WhyNotLoaded(world => world["generator"]!["gates"]![2] = null), StringComparison.Ordinal);
    }

    [Fact]
    public void APlanForAnotherMapDoesNotLoad()
    {
        using var level = WriteAndLoad(Small.Value);
        var wider = JsonSerializer.SerializeToNode(WorldPlan.Create(Seed, zoneCount: 4), JsonProfiles.World);
        Assert.Contains("1600 x 300", WhyNotLoaded(world => world["generator"] = wider), StringComparison.Ordinal);

        // Another map beside the one that was planned.
        using (var second = LevelDatabase.Open(Path.Combine(Folder, "second.db")))
        {
            second.Save(new EditableTileMap2D(WorldPlan.ChunkSize, WorldPlan.ChunkSize, Tile, WorldPlan.ChunkSize, new(level.TileMap.WorldBounds.Max.X, 0f), Recipes.Tilesets), Seed);
        }

        Assert.Contains("800 x 300", WhyNotLoaded(world => world["zones"]![0]!["maps"]!.AsArray().Add(JsonSerializer.SerializeToNode(new WorldFile.MapDocument("second", "Second", 1, "second.db"), JsonProfiles.World))), StringComparison.Ordinal);
    }

    [Fact]
    public void ZonesHaveTheirNamesThemesAndPlacesAndTheFirstTwoTellTheKeys()
    {
        using var level = WriteAndLoad(Small.Value);
        Assert.Equal($"World {Seed}", level.Info.Name);
        Assert.NotEmpty(level.Info.Briefing);
        foreach (var zone in Small.Value.Plan.Zones)
        {
            var found = Zone.FindAt(level.Zones.AsSpan(), new((zone.Left + 0.5f) * Tile, WorldPlan.GroundBase * Tile))!;
            Assert.Equal((zone.Name, zone.Theme), (found.Name, found.Theme));
            Assert.Equal((zone.Left * Tile, (zone.Left + zone.Width) * Tile), (found.Bounds.Left, found.Bounds.Right));
            Assert.Contains(zone.Index == 0 ? "{Jump}" : "{Up}", found.Hint, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AFailedWriteLeavesNoFolder()
    {
        var world = Small.Value;
        var broken = world with { Things = world.Things.SetItem(1, world.Things[1].Add(new("no-such-thing", Vector2f.Zero))) };
        Assert.ThrowsAny<Exception>(() => WorldFolder.Write(Folder, broken));
        Assert.False(Directory.Exists(Folder));
        Assert.Empty(Directory.GetDirectories(_parent));
    }

    [Fact]
    public void AFailedCleanUpDoesNotHideWhyTheWriteFailed()
    {
        // Another program holds a file of the new folder, so that it cannot be deleted either.
        FileStream? held = null;
        try
        {
            var error = Assert.ThrowsAny<Exception>(() => WorldFolder.Write(Folder, partial =>
            {
                held = new(Path.Combine(partial, "held"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
                throw new InvalidOperationException("The real reason.");
            }));
            Assert.Equal("The real reason.", error.Message);
            Assert.True(Directory.Exists(Folder + ".partial"));
            Assert.False(Directory.Exists(Folder));
        }
        finally
        {
            held?.Dispose();
        }

        // What stayed behind does not stand in the way of the next one.
        WorldFolder.Write(Folder, Small.Value);
        Assert.Equal([Folder], Directory.GetDirectories(_parent));
    }

    [Fact]
    public void WritingOverAnExistingFolderThrowsAndChangesNothing()
    {
        Directory.CreateDirectory(Folder);
        var file = Path.Combine(Folder, "mine.txt");
        File.WriteAllText(file, "mine");
        Assert.ThrowsAny<Exception>(() => WorldFolder.Write(Folder, Small.Value));
        Assert.Equal([file], Directory.GetFileSystemEntries(Folder));
        Assert.Equal("mine", File.ReadAllText(file));
        Assert.Equal([Folder], Directory.GetDirectories(_parent));
    }

    [Fact]
    public void AWorldThatCannotBeMadeSaysWhy()
    {
        // The zones are made at the same time, and yet the reason comes out as it is. The reach check refuses this player at once.
        var error = Assert.Throws<ArgumentException>(() => WorldGenerator.Create(Seed, Hero with { PlayerColliderCenterOffsetX = 1f }, zoneCount: 2));
        Assert.Contains("a body that turns around its own middle", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void APictureSpotAndItsTileAgree()
    {
        Assert.Equal(new Vector2i(2400, 149), WorldPicture.TileAt(0.5f, 0.5f, 4800, 300));
        Assert.Equal(new Vector2i(0, 299), WorldPicture.TileAt(0f, 0f, 4800, 300));
        Assert.Equal(new Vector2i(4799, 0), WorldPicture.TileAt(1f, 1f, 4800, 300));
        foreach (var tile in new Vector2i[] { new(0, 299), new(1599, 0), new(1600, 150), new(4799, 0) })
        {
            var spot = WorldPicture.SpotOf(new(tile.X + 0.5f, tile.Y + 0.5f), 4800, 300);
            Assert.Equal(tile, WorldPicture.TileAt(spot.X, spot.Y, 4800, 300));
        }

        // Rock in every seventh tile, on a map whose width is not a multiple of the rows.
        var map = new EditableTileMap2D(100, 40, Tile, WorldPlan.ChunkSize);
        map.Fill((x, y) => (x + (3 * y)) % 7 == 0 ? TileKind2D.Solid : TileKind2D.Empty);
        var path = Path.Combine(_parent, "picture.png");
        WorldPicture.Save(path, map, [], []);
        using var picture = new Bitmap(path);
        Assert.Equal(WorldPicture.Rows * 40, picture.Height);
        var rock = picture.GetPixel(0, 39);
        for (var y = 0; y < picture.Height; y++)
        {
            for (var x = 0; x < picture.Width; x++)
            {
                var tile = WorldPicture.TileAt((x + 0.5f) / picture.Width, (y + 0.5f) / picture.Height, map.Width, map.Height);
                // The last row is two columns short.
                if (y / 40 * picture.Width + x < map.Width)
                {
                    Assert.Equal(map.IsSolid(tile.X, tile.Y), picture.GetPixel(x, y) == rock);
                }
            }
        }
    }

    [Fact]
    public void ThePictureShowsBackWallsAndTheSkyWhereThereIsNone()
    {
        // Ground with a hole in it whose left half has a back wall, and a roof high above.
        var map = new EditableTileMap2D(90, 40, Tile, WorldPlan.ChunkSize);
        map.Fill((x, y) => (y < 12 && !(x is >= 5 and <= 24 && y is >= 4 and <= 8)) || (y == 30 && x is >= 5 and <= 24) ? TileKind2D.Solid : TileKind2D.Empty);
        for (var x = 5; x <= 14; x++)
        {
            for (var y = 4; y <= 8; y++)
            {
                map.SetTile(x, y, new(TileKind2D.Empty, 0, 1));
            }
        }

        var path = Path.Combine(_parent, "picture.png");
        WorldPicture.Save(path, map, [], []);
        using var picture = new Bitmap(path);
        var (sky, cave) = (picture.GetPixel(2, 0), picture.GetPixel(10, 39 - 6));
        Assert.NotEqual(sky, cave);
        Assert.NotEqual(picture.GetPixel(2, 39 - 6), cave);
        Assert.Equal(sky, picture.GetPixel(20, 39 - 6));
        Assert.Equal(sky, picture.GetPixel(10, 39 - 20));
    }

    [Fact]
    public void ThePictureShowsLostFloorsInRed()
    {
        var map = new EditableTileMap2D(90, 40, Tile, WorldPlan.ChunkSize);
        map.Fill((_, y) => y < 10 ? TileKind2D.Solid : TileKind2D.Empty);
        var path = Path.Combine(_parent, "picture.png");
        WorldPicture.Save(path, map, [], [new(40, 10, 6)]);
        using var picture = new Bitmap(path);
        // Column 40 is the tenth of the second row.
        Assert.All(Enumerable.Range(10, 6), x => Assert.Equal(WorldPicture.LostFloor, picture.GetPixel(x, 40 + 39 - 10)));
        Assert.NotEqual(WorldPicture.LostFloor, picture.GetPixel(17, 40 + 39 - 10));
    }

    [Fact]
    public void EveryLiftCarriesThePlayerUpItsShaftAndBack()
    {
        using var level = WriteAndLoad(Small.Value);
        using var world = CreateWorldWithoutEnemies(level);
        Assert.NotEmpty(world.Level.Objects);
        Assert.All(world.Level.Objects, lift =>
        {
            var home = lift.Placement.Position;
            var floor = (int)MathF.Round((home.Y + 8f) / Tile);
            world.Player.Reset(new(home.X, (floor * Tile) + (Hero.PlayerColliderSize.Y / 2f) + Hero.GroundProbeDistance));
            var (lowest, highest) = (float.PositiveInfinity, float.NegativeInfinity);
            // Up and down once takes 6.4 seconds. It may be on its way already.
            for (var tick = 0; tick < 13 * 60; tick++)
            {
                world.Step(default);
                Assert.All(CellsIn(level.TileMap, lift.Body!.WorldBounds), cell =>
                    Assert.True(cell.Y < floor || level.TileMap.GetTileKind(cell.X, cell.Y) == TileKind2D.Empty, $"The lift at {home} touches the tile at {cell}."));
                (lowest, highest) = (MathF.Min(lowest, world.Player.Feet.Y), MathF.Max(highest, world.Player.Feet.Y));
            }

            Assert.InRange(highest, ((floor + PlaceSite.LiftTravel) * Tile) - 2f, ((floor + PlaceSite.LiftTravel) * Tile) + 4f);
            Assert.InRange(lowest, (floor * Tile) - 2f, (floor * Tile) + 4f);
            Assert.Equal(home.X, world.Player.Position.X, 1f);
        });
    }

    [Fact]
    public void APlayerWhoWalksPastASavePointSaves()
    {
        const int Steps = 5;
        using var level = WriteAndLoad(Small.Value);
        using var world = CreateWorldWithoutEnemies(level);
        Assert.NotEmpty(world.Level.SavePoints);
        Assert.All(world.Level.SavePoints, save =>
        {
            var (column, row) = ((int)MathF.Floor(save.BasePosition.X / Tile), (int)MathF.Round(save.BasePosition.Y / Tile));
            var check = Small.Value.Zones.Single(zone => column >= zone.Plan.Left && column < zone.Plan.Left + zone.Plan.Width).Check;
            int FloorTo(int side) => Enumerable.Range(1, Steps).TakeWhile(i => check.CanStand(column + (side * i), row)).Count();
            var side = FloorTo(-1) >= FloorTo(1) ? -1 : 1;
            world.Player.Reset(new((column + (side * FloorTo(side)) + 0.5f) * Tile, (row * Tile) + (Hero.PlayerColliderSize.Y / 2f) + Hero.GroundProbeDistance));
            for (var tick = 0; tick < 60; tick++)
            {
                world.Step(default(PlayerCommand) with { MoveX = -side });
            }

            Assert.Equal(save.Spec.ThingId, world.Respawn.CheckpointId);
        });
    }

    [Fact]
    public void EnemiesStartOnTheirFloorsAndStayInTheWorld()
    {
        using var level = WriteAndLoad(Small.Value);
        using var world = new World(LevelFiles.CreateSetup(level, null));
        var played = new HashSet<Enemy>();
        // The terrain is loaded five chunks wide and three high around a place.
        for (var chunkX = 2; chunkX < level.TileMap.ChunkColumns + 2; chunkX += 5)
        {
            for (var chunkY = 1; chunkY < level.TileMap.ChunkRows + 1; chunkY += 3)
            {
                var focus = new Vector2f(chunkX + 0.5f, chunkY + 0.5f) * (WorldPlan.ChunkSize * Tile);
                focus = new(MathF.Min(focus.X, level.TileMap.WorldBounds.Max.X - 1f), MathF.Min(focus.Y, level.TileMap.WorldBounds.Max.Y - 1f));
                world.Level.UpdateStreaming(focus);
                var enemies = world.Level.Enemies.All.Where(enemy => enemy.IsEnabled).ToArray();
                var starts = enemies.Select(enemy => enemy.Position).ToArray();
                Assert.All(enemies, enemy => AssertOutsideRock(level.TileMap, enemy));
                for (var tick = 0; tick < 20; tick++)
                {
                    world.Physics.Step(World.TickSeconds);
                }

                Assert.All(enemies.Zip(starts), item => Assert.True((item.First.Position - item.Second).Length() <= 2f, $"{item.First.Type.Key} started at {item.Second} and fell to {item.First.Position}."));
                for (var tick = 0; tick < 90; tick++)
                {
                    world.Level.Enemies.Update(World.TickSeconds, focus);
                    world.Physics.Step(World.TickSeconds);
                    world.Level.Enemies.SyncAfterPhysics();
                }

                Assert.All(enemies, enemy => AssertOutsideRock(level.TileMap, enemy));
                played.UnionWith(enemies);
            }
        }

        Assert.Equal(world.Level.Enemies.Count, played.Count);
    }

    /// <summary>
    /// Writes one world where the environment variable APP2D_WRITE_WORLD says, as "seed;folder". It is how a world is made
    /// without the game.
    /// </summary>
    [Fact]
    public void WritesTheWorldAskedFor()
    {
        if (Environment.GetEnvironmentVariable("APP2D_WRITE_WORLD")?.Split(';', 2) is not [var seed, var folder])
        {
            return;
        }

        var world = WorldGenerator.Create(ulong.Parse(seed, System.Globalization.CultureInfo.InvariantCulture), Hero);
        WorldRules.Check(world);
        WorldFolder.Write(folder, world);
    }

    public void Dispose()
    {
        foreach (var file in Directory.EnumerateFiles(_parent, "*.db", SearchOption.AllDirectories))
        {
            LevelDatabase.ReleaseFile(file);
        }

        Directory.Delete(_parent, recursive: true);
    }

    /// <summary>Loads a copy of the written <c>world.json</c> with something changed in it. The message has to name the file.</summary>
    private string WhyNotLoaded(Action<JsonNode> change)
    {
        var world = JsonNode.Parse(File.ReadAllText(Path.Combine(Folder, "world.json")))!;
        change(world);
        var path = Path.Combine(Folder, "changed.json");
        File.WriteAllText(path, world.ToJsonString());
        var error = Assert.Throws<InvalidDataException>(() => WorldFile.Load(path).Dispose());
        Assert.Contains(path, error.Message, StringComparison.Ordinal);
        return error.Message;
    }

    private LevelData WriteAndLoad(GeneratedWorld world)
    {
        WorldFolder.Write(Folder, world);
        return LevelFiles.Load(Path.Combine(Folder, "world.json"));
    }

    private static World CreateWorldWithoutEnemies(LevelData level)
    {
        var setup = LevelFiles.CreateSetup(level, null);
        return new(setup with { Things = [.. setup.Things.Where(thing => thing.Kind != ThingKind.Enemy)] });
    }

    /// <summary>A body goes through planks and branches from the side and from below, but never through rock.</summary>
    private static void AssertOutsideRock(WorldTileMap2D map, Enemy enemy)
    {
        Assert.DoesNotContain(CellsIn(map, enemy.Body.WorldBounds), cell => map.IsSolid(cell.X, cell.Y));
        Assert.True(enemy.Position.Y > 0f, $"{enemy.Type.Key} fell out of the world.");
    }

    /// <summary>The tiles that a body is in, and not those that it only leans on.</summary>
    private static IEnumerable<Vector2i> CellsIn(WorldTileMap2D map, Rect2f body)
    {
        var lean = new Vector2f(2f, 2f);
        foreach (var cell in map.GridGeometry.GetCellRange(Rect2f.Create(body.Min + lean, body.Max - lean), map.GridSize))
        {
            yield return new(cell.X, cell.Y);
        }
    }
}
