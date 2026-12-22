using App2d.Core.Tiles;
using App2d.WorldGeneration;
using System.Text.Json;

namespace App2d.Tests.Game.Editor;

/// <summary>A world of two zones on disk, made once. Every test changes a copy of its own.</summary>
public sealed class SmallWorld : IDisposable
{
    public const ulong Seed = 7;

    public string Folder { get; } = Path.Combine(Directory.CreateTempSubdirectory("app2d-small-world-").FullName, "world");

    public SmallWorld() => WorldFolder.Write(Folder, WorldGenerator.Create(Seed, LevelFiles.HeroTraversal(), zoneCount: 2));

    public void CopyTo(string folder)
    {
        Directory.CreateDirectory(folder);
        foreach (var file in Directory.GetFiles(Folder))
        {
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        }
    }

    public void Dispose() => SmokeLevel.Delete(Path.GetDirectoryName(Folder)!);
}

/// <summary>What the World tab does, without the tab. A test opens what it is told to open, as the game does.</summary>
public sealed class WorldToolsTests : IClassFixture<SmallWorld>, IDisposable
{
    private const float Tile = WorldPlan.TileSize;
    /// <summary>High in the open sky.</summary>
    private const int Sky = 280;
    private static readonly TileCell2D Rock = new(TileKind2D.Solid, 1);

    private readonly string parent = Directory.CreateTempSubdirectory("app2d-world-tools-").FullName;
    private readonly string worlds, levels, folder;
    private readonly WorldTools tools;
    private Vector2f player = new(300f * Tile, 140f * Tile);
    private LevelData? level;
    private string? opened;
    private Vector2f? stoodAt;

    public WorldToolsTests(SmallWorld world)
    {
        (worlds, levels) = (Path.Combine(parent, "worlds"), Path.Combine(parent, "levels"));
        folder = Path.Combine(worlds, "world-7");
        world.CopyTo(folder);
        Directory.CreateDirectory(levels);
        LevelFiles.SetOpenedWorld("world-1", levels);
        tools = new(worlds, levels, LevelFiles.HeroTraversal(), Open) { ZoneCount = 2 };
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("99999999999999999999")]
    public void JunkIsNotASeed(string text)
    {
        tools.SeedText = text;
        Assert.False(tools.HasSeed);
        tools.NewWorld();
        tools.NextSeed();
        Assert.Null(tools.Busy);
        Assert.Equal(text, tools.SeedText);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("18446744073709551615")]
    public void EveryWholeNumberThatFitsIsASeed(string text)
    {
        tools.SeedText = text;
        Assert.True(tools.HasSeed);
    }

    [Fact]
    public void ANewWorldIsMadeOnceAndOpenedAfterThat()
    {
        tools.SeedText = "5";
        tools.NewWorld();
        Assert.Equal("Making world 5", tools.Busy);
        // The buttons are off, and whoever asks all the same is not heard.
        tools.NextSeed();
        Assert.Equal("5", tools.SeedText);
        Finish();

        var made = Path.Combine(worlds, "world-5");
        Assert.Equal((Path.Combine(made, "world.json"), null), (opened, stoodAt));
        Assert.Equal(5UL, level!.Plan!.Seed);
        Assert.False(tools.IsProblem);
        Paint(made, (20, Sky, Rock));
        var before = Bytes(made);

        opened = null;
        tools.NewWorld();
        Finish();
        Assert.Equal(before, Bytes(made));
        Assert.Equal(Path.Combine(made, "world.json"), opened);
        Assert.True(level.Maps[0].TileMap.IsSolid(20, Sky));
    }

    [Fact]
    public void NextSeedAddsOne()
    {
        OpenSmallWorld();
        Assert.Equal("7", tools.SeedText);
        tools.NextSeed();
        Finish();
        Assert.Equal("8", tools.SeedText);
        Assert.True(Directory.Exists(Path.Combine(worlds, "world-8")));
        Assert.Equal(Path.Combine(worlds, "world-8", "world.json"), opened);
    }

    [Fact]
    public void KeepingCopiesTheWorldAndMakesItTheOpenedOne()
    {
        OpenSmallWorld();
        Paint(folder, (20, Sky, Rock));
        // Something of the user's own, and the map from before a reroll, which belongs to the copy that is left behind.
        Directory.CreateDirectory(Path.Combine(folder, "objects"));
        File.WriteAllText(Path.Combine(folder, "objects", "mine.json"), "{}");
        File.WriteAllText(Path.Combine(folder, "level.before-reroll.db"), "old");
        var before = Bytes(folder);
        Assert.True(tools.CanKeep);

        // The editor has the map open meanwhile.
        using (LevelDatabase.Open(Path.Combine(folder, "level.db")))
        {
            tools.KeepWorld();
            Finish();
        }

        var kept = Path.Combine(levels, "world-7");
        Assert.Equal(before, Bytes(folder));
        before.Remove("level.before-reroll.db");
        Assert.Equal(before, Bytes(kept));
        Assert.Equal("world-7", LevelFiles.OpenedWorld(levels));
        Assert.Equal((Path.Combine(kept, "world.json"), player), (opened, stoodAt));
        // From now on the kept one is changed, and keeping it once more would only repeat it.
        Assert.False(tools.CanKeep);
        tools.KeepWorld();
        Assert.Null(tools.Busy);
    }

    [Fact]
    public void KeepingTheSameSeedTwiceAddsANumber()
    {
        OpenSmallWorld();
        tools.KeepWorld();
        Finish();
        var first = Bytes(Path.Combine(levels, "world-7"));
        OpenSmallWorld();
        Paint(folder, (20, Sky, Rock));
        tools.KeepWorld();
        Finish();
        Assert.True(Directory.Exists(Path.Combine(levels, "world-7-2")));
        Assert.Equal(first, Bytes(Path.Combine(levels, "world-7")));
        Assert.Equal("world-7-2", LevelFiles.OpenedWorld(levels));
    }

    [Fact]
    public void AGeneratorErrorIsShownAndTheWorldStays()
    {
        OpenSmallWorld();
        CloseTheSecondZone();
        var before = Bytes(folder);
        opened = null;

        tools.RerollEnemies(1);
        Finish();

        Assert.True(tools.IsProblem);
        // As the tab counts them, from 1.
        Assert.Contains("zone 2", tools.Message, StringComparison.Ordinal);
        Assert.Equal(before, Bytes(folder));
        Assert.Null(opened);
    }

    [Fact]
    public void CheckWorldReportsLostFloorsAndChangesNoTile()
    {
        OpenSmallWorld();
        tools.CheckWorld();
        Finish();
        Assert.Equal((false, "Every floor can be reached."), (tools.IsProblem, tools.Message));
        Assert.Empty(tools.LostFloors);

        // Two floors that nobody can jump to, and a ledge that is too short to count.
        Paint(folder, [.. new[] { (100, 6), (400, 8), (600, 4) }.SelectMany(floor => Enumerable.Range(floor.Item1, floor.Item2).Select(x => (x, Sky, Rock)))]);
        var before = Bytes(folder);
        var version = tools.PictureVersion;
        opened = null;
        tools.CheckWorld();
        Finish();

        Assert.Equal((true, "2 floors cannot be reached. They are red on the picture."), (tools.IsProblem, tools.Message));
        Assert.Equal([new(100, Sky + 1, 6), new(400, Sky + 1, 8)], tools.LostFloors.ToArray());
        Assert.NotEqual(version, tools.PictureVersion);
        Assert.Contains(WorldPicture.LostFloor.ToArgb(), tools.Look().Pixels);
        Assert.Equal(before, Bytes(folder));
        Assert.Null(opened);
    }

    [Fact]
    public void ARerollOpensTheWorldAgainWhereThePlayerStands()
    {
        OpenSmallWorld();
        var plan = level!.Plan!;
        Paint(folder, (plan.Zones[1].Left + 40, Sky, Rock));
        tools.Look();
        Assert.Equal((false, true), (tools.IsChangedByHand(0), tools.IsChangedByHand(1)));
        // The player walks on while the zone is made. A seed that is typed in meanwhile stays.
        player = new((plan.Zones[1].Left + 10) * Tile, 150f * Tile);
        Assert.Equal(1, tools.Zone);
        tools.SeedText = "12";

        tools.RerollGround(1);
        player += new Vector2f(3f * Tile, 0f);
        Finish();

        Assert.Equal((Path.Combine(folder, "world.json"), player), (opened, stoodAt));
        Assert.Equal((false, "12"), (tools.IsProblem, tools.SeedText));
        Assert.Equal(plan.Zones[0], level.Plan!.Zones[0]);
        Assert.NotEqual(plan.Zones[1].GroundSeed, level.Plan.Zones[1].GroundSeed);
        tools.Look();
        Assert.False(tools.IsChangedByHand(1));

        // Each of the next ones begins with the plan that the last one left behind.
        plan = level.Plan;
        tools.RerollEnemies(0);
        Finish();
        Assert.NotEqual(plan.Zones[0].EnemySeed, level.Plan.Zones[0].EnemySeed);
        plan = level.Plan;
        tools.RerollAllEnemies();
        Finish();
        Assert.All(plan.Zones.Zip(level.Plan.Zones), zones => Assert.Equal((zones.First.GroundSeed, true), (zones.Second.GroundSeed, zones.First.EnemySeed != zones.Second.EnemySeed)));
    }

    /// <summary>The first zone has new enemies when the second one fails, so the world on disk is not the one that is open any more.</summary>
    [Fact]
    public void WhenOnlySomeEnemiesCouldBeReplacedTheWorldIsOpenedAgain()
    {
        OpenSmallWorld();
        CloseTheSecondZone();
        var plan = level!.Plan!;
        opened = null;
        tools.RerollAllEnemies();
        Finish();
        Assert.True(tools.IsProblem);
        Assert.Contains("zone 2", tools.Message, StringComparison.Ordinal);
        Assert.Equal((Path.Combine(folder, "world.json"), player), (opened, stoodAt));
        Assert.NotEqual(plan.Zones[0].EnemySeed, level.Plan!.Zones[0].EnemySeed);
        Assert.Equal(plan.Zones[1], level.Plan.Zones[1]);
    }

    [Theory]
    [InlineData("picture.png", "level.before-reroll.db")]
    [InlineData("level.before-reroll.db", "level.next.before-reroll.db")]
    public void AFileErrorAfterTheZoneWasSavedSaysWhereTheOldOneIs(string locked, string old)
    {
        OpenSmallWorld();
        tools.RerollGround(0);
        Finish();
        Paint(folder, (20, Sky, Rock));
        var before = MapOf("level.db");
        opened = null;

        using (new FileStream(Path.Combine(folder, locked), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            tools.RerollGround(0);
            Finish();
        }

        Assert.True(tools.IsProblem);
        Assert.Contains("Zone 1 was replaced all the same.", tools.Message, StringComparison.Ordinal);
        Assert.Contains($"The old one is in {old} until the next ground reroll replaces that file.", tools.Message, StringComparison.Ordinal);
        Assert.Equal(before, MapOf(old));
        Assert.Equal((Path.Combine(folder, "world.json"), player), (opened, stoodAt));
        Assert.False(level!.Maps[0].TileMap.IsSolid(20, Sky));

        // Nobody has to start the game again before the next one.
        tools.RerollGround(0);
        Finish();
        Assert.Equal((false, "Zone 1 is new."), (tools.IsProblem, tools.Message));
    }

    [Fact]
    public void ALockedFileIsShownAndTheWorldStays()
    {
        OpenSmallWorld();
        var before = Bytes(folder);
        opened = null;
        using (new FileStream(Path.Combine(folder, "world.json"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            tools.RerollGround(1);
            Finish();
        }

        Assert.True(tools.IsProblem);
        Assert.Contains("world.json", tools.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("replaced", tools.Message, StringComparison.Ordinal);
        Assert.Equal(before, Bytes(folder));
        Assert.Null(opened);
    }

    [Fact]
    public void BadDataStillEndsTheGame()
    {
        OpenSmallWorld();
        File.WriteAllText(Path.Combine(folder, "world.json"), "{");
        tools.RerollGround(1);
        Assert.Throws<JsonException>(Finish);
    }

    private void Open(string path, Vector2f? standAt)
    {
        (opened, stoodAt) = (path, standAt);
        level?.Dispose();
        level = LevelFiles.Load(path);
        tools.Show(level, () => player);
    }

    private void OpenSmallWorld()
    {
        tools.SeedText = "7";
        tools.NewWorld();
        Assert.Equal("Opening world 7", tools.Busy);
        Finish();
    }

    private void Finish()
    {
        Assert.NotNull(tools.Busy);
        Assert.True(SpinWait.SpinUntil(() =>
        {
            tools.Update();
            return tools.Busy is null;
        }, TimeSpan.FromSeconds(60)));
    }

    /// <summary>Rock where the player would come into the second zone from either side.</summary>
    private void CloseTheSecondZone()
    {
        var zone = level!.Plan!.Zones[1];
        Paint(folder, [.. Enumerable.Range(0, WorldPlan.Height).SelectMany(y => new[] { (zone.Left, y, Rock), (zone.Left + zone.Width - 1 - ZoneLayout.EndWall, y, Rock) })]);
    }

    private static void Paint(string folder, params (int X, int Y, TileCell2D Tile)[] tiles)
    {
        using var database = LevelDatabase.Open(Path.Combine(folder, "level.db"));
        var map = database.Load();
        foreach (var (x, y, tile) in tiles)
        {
            map.SetTile(x, y, tile);
        }

        database.SaveChunks(map, [.. tiles.Select(tile => map.TileToChunk(tile.X, tile.Y)).Distinct()], byHand: true);
    }

    private TileCell2D[] MapOf(string file)
    {
        EditableTileMap2D map;
        using (var database = LevelDatabase.OpenRead(Path.Combine(folder, file)))
        {
            map = database.Load();
        }

        LevelDatabase.ReleaseFile(Path.Combine(folder, file));
        return [.. from x in Enumerable.Range(0, map.Width) from y in Enumerable.Range(0, map.Height) select map.GetTile(x, y)];
    }

    /// <summary>Every file of a folder and of the folders in it. SQLite holds on to its own until it is told to let go.</summary>
    private static Dictionary<string, string> Bytes(string folder) => Directory.GetFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(file => Path.GetRelativePath(folder, file), file =>
    {
        LevelDatabase.ReleaseFile(file);
        return Convert.ToHexString(File.ReadAllBytes(file));
    });

    public void Dispose()
    {
        tools.Dispose();
        level?.Dispose();
        SmokeLevel.Delete(parent);
    }
}
