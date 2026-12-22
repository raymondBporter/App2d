using App2d.Core.Tiles;
using App2d.WorldGeneration;
using Microsoft.Data.Sqlite;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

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
    private bool failsToOpen;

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
        // A kept world may have the same name, so it says which folder this is.
        Assert.Equal($"World 5 was made before. It is as you left it in {made}.", tools.Message);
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
    public void ThereIsAWayBackToTheWorldThatTheGameOpens()
    {
        OpenSmallWorld();
        tools.KeepWorld();
        Finish();
        var kept = Path.Combine(levels, "world-7");
        Assert.False(tools.CanGoBack);
        tools.BackToYourWorld();
        Assert.Null(tools.Busy);

        // The older copy has the same seed.
        OpenSmallWorld();
        Assert.Equal(folder, level!.Root);
        Assert.True(tools.CanGoBack);
        tools.BackToYourWorld();
        Assert.Equal("Opening your world", tools.Busy);
        Finish();
        Assert.Equal((Path.Combine(kept, "world.json"), null), (opened, stoodAt));
        Assert.Equal((false, "This is world-7, the world that the game opens."), (tools.IsProblem, tools.Message));
        Assert.False(tools.CanGoBack);
    }

    /// <summary>The game opens world-1, and there is no such folder.</summary>
    [Fact]
    public void AWayBackThatFailsDoesNotSayThatTheWorldIsOpen()
    {
        OpenSmallWorld();
        var before = level;
        tools.BackToYourWorld();
        Finish();
        Assert.True(tools.IsProblem);
        Assert.StartsWith("Could not find a part of the path ", tools.Message, StringComparison.Ordinal);
        Assert.Contains(Path.Combine(levels, "world-1", "world.json"), tools.Message, StringComparison.Ordinal);
        Assert.Same(before, level);
    }

    /// <summary>Which world the game opens is asked before the old one goes, and before the new one is loaded, which would end the game here.</summary>
    [Fact]
    public void ALockedNameOfTheOpenedWorldIsShownAndTheWorldStays()
    {
        OpenSmallWorld();
        var before = level;
        Directory.CreateDirectory(Path.Combine(worlds, "world-8"));
        File.WriteAllText(Path.Combine(worlds, "world-8", "world.json"), "{");
        var name = Path.Combine(levels, "open-world.json");
        using (new FileStream(name, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            tools.NextSeed();
            Finish();
            Assert.True(tools.IsProblem);
            Assert.StartsWith("World 8 was made before. ", tools.Message, StringComparison.Ordinal);
            Assert.Contains(name, tools.Message, StringComparison.Ordinal);
            Assert.Same(before, level);

            // The same world made anew is as much or as little the opened one as it was.
            tools.RerollEnemies(0);
            Finish();
        }

        Assert.Equal((false, "Zone 1 has new enemies."), (tools.IsProblem, tools.Message));
        Assert.NotSame(before, level);
        Assert.True(tools.CanKeep);
    }

    [Fact]
    public void ACopyThatCannotBeNamedSaysWhereItIs()
    {
        OpenSmallWorld();
        opened = null;
        // It can be read, but not replaced.
        using (new FileStream(Path.Combine(levels, "open-world.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            tools.KeepWorld();
            Finish();
        }

        var copy = Path.Combine(levels, "world-7");
        Assert.True(tools.IsProblem);
        Assert.StartsWith($"The world was copied to {copy}, but the game does not open it yet. ", tools.Message, StringComparison.Ordinal);
        Assert.Equal(Bytes(folder), Bytes(copy));
        Assert.Equal("world-1", LevelFiles.OpenedWorld(levels));
        Assert.Null(opened);
    }

    [Fact]
    public void WhatWasDoneIsStillSaidWhenTheWorldDoesNotOpen()
    {
        OpenSmallWorld();
        var before = level;
        File.Delete(Path.Combine(folder, "world.json"));
        opened = null;
        tools.KeepWorld();
        Finish();
        Assert.True(tools.IsProblem);
        Assert.StartsWith("Kept as world-7. The game opens it from now on. ", tools.Message, StringComparison.Ordinal);
        Assert.Contains(Path.Combine(levels, "world-7", "world.json"), tools.Message, StringComparison.Ordinal);
        Assert.Same(before, level);
    }

    /// <summary>The old world is gone by then, so there is nothing to go back to.</summary>
    [Fact]
    public void AnErrorAfterTheOldWorldIsGoneEndsTheGame()
    {
        OpenSmallWorld();
        failsToOpen = true;
        tools.SeedText = "7";
        tools.NewWorld();
        Assert.Throws<IOException>(Finish);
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
        Assert.Contains(WorldPicture.LostFloor.ToArgb(), tools.Look()!.Pixels);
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
        Assert.EndsWith(" Zone 1 has new enemies, the others do not.", tools.Message, StringComparison.Ordinal);
        Assert.Equal((Path.Combine(folder, "world.json"), player), (opened, stoodAt));
        Assert.NotEqual(plan.Zones[0].EnemySeed, level.Plan!.Zones[0].EnemySeed);
        Assert.Equal(plan.Zones[1], level.Plan.Zones[1]);
    }

    /// <summary>Here the zone that fails has new enemies too, because the picture is written after the map.</summary>
    [Fact]
    public void AFileErrorWhileAllEnemiesAreReplacedSaysWhichZonesHaveNewOnes()
    {
        OpenSmallWorld();
        var before = EnemiesByZone();
        using (new FileStream(Path.Combine(folder, "picture.png"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            tools.RerollAllEnemies();
            Finish();
        }

        Assert.True(tools.IsProblem);
        Assert.EndsWith(" Zone 1 has new enemies, the others do not.", tools.Message, StringComparison.Ordinal);
        var after = EnemiesByZone();
        Assert.NotEqual(before[0], after[0]);
        Assert.Equal(before[1], after[1]);
        Assert.Equal(Path.Combine(folder, "world.json"), opened);

        Vector2f[][] EnemiesByZone() => [.. level!.Plan!.Zones.Select(zone => level.PositionThings
            .Where(thing => ThingTypes.Require(thing.TypeKey).Enemy is not null && thing.X >= zone.Left * Tile && thing.X < (zone.Left + zone.Width) * Tile)
            .Select(thing => new Vector2f(thing.X, thing.Y)).ToArray())];
    }

    [Theory]
    [InlineData("picture.png", "level.before-reroll.db")]
    [InlineData("level.before-reroll.db", "level.next.before-reroll.db")]
    public void AFileErrorAfterTheZoneWasSavedSaysWhereTheOldOneIs(string locked, string old)
    {
        OpenSmallWorld();
        Paint(folder, (10, Sky, Rock));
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
        Assert.EndsWith($" Zone 1 was replaced all the same. The old one is in {old} until the next reroll of ground that you changed by hand.", tools.Message, StringComparison.Ordinal);
        Assert.Equal(before, MapOf(old));
        Assert.Equal((Path.Combine(folder, "world.json"), player), (opened, stoodAt));
        Assert.False(level!.Maps[0].TileMap.IsSolid(20, Sky));

        // Nobody has to start the game again before the next one. It loses nothing that was made by hand, so the old zone stays.
        tools.RerollGround(0);
        Finish();
        Assert.Equal((false, "Zone 1 is new."), (tools.IsProblem, tools.Message));
        Assert.Equal(before, MapOf("level.before-reroll.db"));
        Assert.False(File.Exists(Path.Combine(folder, "level.next.before-reroll.db")));
    }

    /// <summary>There is a copy, but of another reroll. The one that was made now left none.</summary>
    [Fact]
    public void AFileErrorAfterAZoneThatNobodyChangedWasSavedNamesNoCopy()
    {
        OpenSmallWorld();
        Paint(folder, (20, Sky, Rock));
        tools.RerollGround(0);
        Finish();
        Assert.True(File.Exists(Path.Combine(folder, "level.before-reroll.db")));

        using (new FileStream(Path.Combine(folder, "picture.png"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            tools.RerollGround(1);
            Finish();
        }

        Assert.True(tools.IsProblem);
        Assert.EndsWith(" Zone 2 was replaced all the same.", tools.Message, StringComparison.Ordinal);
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
    public void AMapThatCannotBeWrittenIsShownAndTheWorldStays()
    {
        OpenSmallWorld();
        var before = Bytes(folder);
        var map = Path.Combine(folder, "level.db");
        opened = null;
        File.SetAttributes(map, FileAttributes.ReadOnly);
        tools.RerollGround(1);
        Finish();
        File.SetAttributes(map, FileAttributes.Normal);

        Assert.True(tools.IsProblem);
        Assert.Contains("readonly", tools.Message, StringComparison.Ordinal);
        Assert.Equal(before, Bytes(folder));
        Assert.Null(opened);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(6, true)]
    [InlineData(8, true)]
    [InlineData(10, true)]
    [InlineData(13, true)]
    [InlineData(14, true)]
    [InlineData(1, false)]
    [InlineData(11, false)]
    [InlineData(19, false)]
    [InlineData(26, false)]
    public void OnlyTroubleWithTheFileOfADatabaseIsShown(int code, bool isShown) => Assert.Equal(isShown, WorldTools.IsShown(new SqliteException("", code)));

    [Theory]
    [InlineData(new[] { 5 }, "You changed zone 6 by hand.")]
    [InlineData(new[] { 2, 5 }, "You changed zones 3 and 6 by hand.")]
    [InlineData(new[] { 2, 5, 8 }, "You changed zones 3, 6 and 9 by hand.")]
    public void TheQuestionBeforeAllEnemiesNamesTheZones(int[] zones, string expected) =>
        Assert.Equal(expected + " Enemies you placed stay. Ones you deleted may come back nearby.", WorldTab.AskAboutAllEnemies(zones));

    [Fact]
    public void ATabWhoseMapCannotBeReadShowsWhyAndTriesAgain()
    {
        OpenSmallWorld();
        var message = tools.Message;
        LevelDatabase.ReleaseFile(Path.Combine(folder, "level.db"));
        using (new FileStream(Path.Combine(folder, "level.db"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Null(tools.Look());
            Assert.Null(tools.Look());
            Assert.True(tools.IsProblem);
            // What the last work said is not lost, and the error is there once.
            Assert.Matches($"^{Regex.Escape(message)} SQLite Error 14: [^:]+$", tools.Message);
        }

        Assert.NotNull(tools.Look());
        Assert.Equal((false, message), (tools.IsProblem, tools.Message));
    }

    /// <summary>The game stands still while the tab looks, so it does not wait the half minute that the work beside the game may.</summary>
    [Theory]
    [InlineData("BEGIN EXCLUSIVE;")]
    // With a change that is not finished there is a second file beside the map, and the game looks at that first.
    [InlineData("BEGIN EXCLUSIVE; UPDATE meta SET value = value;")]
    public void ATabWhoseMapIsLockedSaysSoSoon(string byAnotherProgram)
    {
        OpenSmallWorld();
        var message = tools.Message;
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder, "level.db"), Pooling = false }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = byAnotherProgram;
            command.ExecuteNonQuery();

            var watch = Stopwatch.StartNew();
            Assert.Null(tools.Look());
            Assert.InRange(watch.Elapsed.TotalSeconds, 0, 4);
            Assert.Equal((true, $"{message} SQLite Error 5: 'database is locked'."), (tools.IsProblem, tools.Message));
        }

        Assert.NotNull(tools.Look());
        Assert.Equal((false, message), (tools.IsProblem, tools.Message));
    }

    [Theory]
    [InlineData("world.json", typeof(JsonException))]
    [InlineData("level.db", typeof(SqliteException))]
    public void BadDataStillEndsTheGame(string file, Type error)
    {
        OpenSmallWorld();
        LevelDatabase.ReleaseFile(Path.Combine(folder, "level.db"));
        File.WriteAllText(Path.Combine(folder, file), "{" + new string(' ', 5000));
        tools.RerollGround(1);
        Assert.Throws(error, Finish);
    }

    private void Open(LevelData next, bool isOpenedWorld, Vector2f? standAt)
    {
        (opened, stoodAt) = (Path.Combine(next.Root, "world.json"), standAt);
        if (failsToOpen)
        {
            throw new IOException("The old world is gone.");
        }

        level?.Dispose();
        level = next;
        tools.Show(level, isOpenedWorld, () => player);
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
