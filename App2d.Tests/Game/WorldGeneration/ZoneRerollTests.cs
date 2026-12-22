using App2d.Core.Tiles;
using App2d.Simulation.Player;
using App2d.WorldGeneration;
using App2d.WorldGeneration.Places;
using Microsoft.Data.Sqlite;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>A world of four zones on disk, made once. Every test changes a copy of its own.</summary>
public sealed class SavedWorld : IDisposable
{
    private readonly string _parent = Directory.CreateTempSubdirectory("app2d-reroll-").FullName;
    private int _copies;

    public SavedWorld() => WorldFolder.Write(Path.Combine(_parent, "made"), WorldGenerator.Create(2, LevelFiles.HeroTraversal(), zoneCount: 4));

    public string Copy()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_parent, $"copy-{++_copies}")).FullName;
        foreach (var file in Directory.GetFiles(Path.Combine(_parent, "made")))
        {
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        }

        return folder;
    }

    public void Dispose() => SmokeLevel.Delete(_parent);
}

/// <summary>One zone of a saved world made again, and everything that has to stay as it was.</summary>
public sealed class ZoneRerollTests(SavedWorld world) : IClassFixture<SavedWorld>
{
    private const float Tile = WorldPlan.TileSize;
    /// <summary>A zone between two others, and the last one, which has a horse, a lift, a tree and save points.</summary>
    private const int Between = 2, Last = 3;
    /// <summary>High in the open sky.</summary>
    private const int Sky = 280;

    private static readonly Traversal Hero = LevelFiles.HeroTraversal();
    private static readonly TileCell2D Rock = new(TileKind2D.Solid, 1);

    private readonly string _folder = world.Copy();

    [Theory]
    [InlineData(0)]
    [InlineData(Between)]
    [InlineData(Last)]
    public void RerollingGroundChangesNothingOutsideTheZone(int index)
    {
        var start = Read();
        var (zone, width) = (start.Plan.Zones[index], start.Map.Width);
        var end = zone.Left + zone.Width;
        // Right beside its borders something is changed by hand. What stands on a border belongs to the zone on its right.
        int[] beside = [.. new[] { zone.Left - 1, end }.Where(x => x >= 0 && x < width)];
        Paint([.. beside.Select(x => (x, Sky, Rock))]);
        var inside = Place("save-point", zone.Left * Tile, Sky * Tile);
        // What stands outside the world is in no zone, not even in the first or the last one.
        PlacedThing[] outside = [Place("save-point", -1f, Sky * Tile), Place("save-point", (width * Tile) + 1f, Sky * Tile), .. beside.Select(x => Place("save-point", x * Tile, Sky * Tile))];
        var manifest = JsonNode.Parse(File.ReadAllText(PathOf("world.json")))!;
        manifest["briefing"] = "My own words.";
        manifest["zoom"] = 1.5;
        File.WriteAllText(PathOf("world.json"), manifest.ToJsonString());
        File.WriteAllText(PathOf("zones.json"), File.ReadAllText(PathOf("zones.json")).Replace(zone.Name, "My own name", StringComparison.Ordinal));
        var (before, regions) = (Read(), File.ReadAllBytes(PathOf("zones.json")));

        var plan = ZoneReroll.Ground(_folder, before.Plan, index, Hero);

        var after = Read();
        AssertSame(before.Plan with { Zones = before.Plan.Zones.SetItem(index, zone with { GroundSeed = WorldSeeds.Derive(zone.GroundSeed, "reroll"), EnemySeed = WorldSeeds.Derive(zone.EnemySeed, "reroll") }) }, after.Plan);
        AssertSame(plan, after.Plan);
        Assert.Equal((before.Info, "My own words."), (after.Info, after.Info.Briefing));
        Assert.Equal(regions, File.ReadAllBytes(PathOf("zones.json")));

        Assert.Equal(Cells(before.Map, 0, zone.Left), Cells(after.Map, 0, zone.Left));
        Assert.Equal(Cells(before.Map, end, before.Map.Width), Cells(after.Map, end, after.Map.Width));
        Assert.NotEqual(Cells(before.Map, zone.Left, end), Cells(after.Map, zone.Left, end));
        Assert.Equal(before.Things.Where(thing => !IsIn(zone, thing)), after.Things.Where(thing => !IsIn(zone, thing)));
        Assert.All(outside, thing => Assert.Contains(thing, after.Things));
        Assert.DoesNotContain(after.Things, thing => thing.ThingId == inside.ThingId);
        Assert.Equal(after.Zones.Select(item => Math.Abs(item.Index - index) == 1), after.Zones.Select(item => item.ChangedByHand));
    }

    [Fact]
    public void RerollingGroundSavesOneBackupAndClearsTheMark()
    {
        var untouched = Read().Plan;
        var (x, end) = (untouched.Zones[Between].Left, untouched.Zones[Between].Left + untouched.Zones[Between].Width);
        Paint((x + 9, Sky, Rock));
        var first = ZoneReroll.Ground(_folder, untouched, Between, Hero);
        Paint((x + 5, Sky, Rock));
        var mine = Place("save-point", (x + 5.5f) * Tile, (Sky + 1) * Tile);
        var before = Read();
        Assert.True(before.Zones[Between].ChangedByHand);
        // Somebody looked into the first backup. The connection pool keeps it open, and yet it has to give way.
        using (var backup = LevelDatabase.OpenRead(PathOf("level.before-reroll.db")))
        {
            Assert.True(backup.Load().IsSolid(x + 9, Sky));
        }

        ZoneReroll.Ground(_folder, first, Between, Hero);

        Assert.Equal(["level.before-reroll.db", "level.db", "picture.png", "world.json", "zones.json"], Directory.GetFileSystemEntries(_folder).Select(Path.GetFileName).Order());
        using (var backup = LevelDatabase.OpenRead(PathOf("level.before-reroll.db")))
        {
            Assert.Equal(Cells(before.Map, 0, before.Map.Width), Cells(backup.Load(), 0, before.Map.Width));
            Assert.Equal(before.Things, backup.LoadPositionThings());
            Assert.Contains(mine, before.Things);
            Assert.Equal(before.Zones, backup.LoadGeneratedZones());
        }

        var after = Read();
        Assert.False(after.Zones[Between].ChangedByHand);
        Assert.Equal(TileKind2D.Empty, after.Map.GetTileKind(x + 5, Sky));
        // No thing gets the number of one that is gone, not even of the last one in the map. A saved game would find it under that.
        Assert.Empty(before.Things.Where(thing => IsIn(first.Zones[Between], thing)).Select(thing => thing.ThingId).Intersect(after.Things.Select(thing => thing.ThingId)));
        // The seed of the second reroll follows from that of the first, so it makes another zone and not the same one again.
        Assert.NotEqual(Cells(before.Map, x, end), Cells(after.Map, x, end));
    }

    /// <summary>One rerolls until one likes the zone, and only then knows that nothing is better than what one had made.</summary>
    [Fact]
    public void TheBackupHoldsTheLastWorkByHandHoweverOftenOneRerolls()
    {
        var plan = Read().Plan;
        var x = plan.Zones[Between].Left + 5;
        Paint((x, Sky, Rock));
        plan = ZoneReroll.Ground(_folder, plan, Between, Hero);
        var backup = Bytes()["level.before-reroll.db"];
        AssertBackupHas(x);

        plan = ZoneReroll.Ground(_folder, plan, Between, Hero);
        plan = ZoneReroll.Ground(_folder, plan, 0, Hero);
        ZoneReroll.Enemies(_folder, plan, Between, Hero);

        Assert.Equal(backup, Bytes()["level.before-reroll.db"]);
        Assert.False(Read().Map.IsSolid(x, Sky));
    }

    [Fact]
    public void RerollingGroundThatNobodyChangedLeavesNoBackup()
    {
        var plan = Read().Plan;
        // A change in another zone is not lost, so it needs none either.
        Paint((plan.Zones[0].Left + 5, Sky, Rock));

        ZoneReroll.Ground(_folder, plan, Between, Hero);

        Assert.Equal(["level.db", "picture.png", "world.json", "zones.json"], Directory.GetFileSystemEntries(_folder).Select(Path.GetFileName).Order());
        Assert.True(Read().Map.IsSolid(plan.Zones[0].Left + 5, Sky));
    }

    [Fact]
    public void AFailedRerollChangesNoFile()
    {
        // With a backup from before, because that must stay too.
        var plan = RerollWithBackup();
        var (zone, gate) = (plan.Zones[Between], plan.Gates[Between + 1]);
        // Somebody closed both ends of the zone with rock.
        Paint([.. Enumerable.Range(0, WorldPlan.Height).SelectMany(y => new[] { (zone.Left, y, Rock), (zone.Left + zone.Width - 1, y, Rock) })]);
        var before = Bytes();

        var error = Assert.Throws<WorldGenerationException>(() => ZoneReroll.Ground(_folder, plan with { Gates = plan.Gates.SetItem(Between + 1, gate with { Ground = 290, High = null }) }, Between, Hero));
        Assert.Contains($"zone {Between + 1} ", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, Bytes());

        error = Assert.Throws<WorldGenerationException>(() => ZoneReroll.Enemies(_folder, plan, Between, Hero));
        Assert.Contains($"zone {Between + 1} ", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, Bytes());

        // The plan of another world would put the zone into other columns.
        Assert.ThrowsAny<ArgumentException>(() => ZoneReroll.Ground(_folder, WorldPlan.Create(3, zoneCount: 4), Between, Hero));
        Assert.ThrowsAny<ArgumentException>(() => ZoneReroll.Ground(Path.Combine(_folder, "nowhere"), plan, Between, Hero));
        Assert.Equal(before, Bytes());

        // The plan is saved after the map, so a world.json that cannot be read has to be noticed before that.
        File.WriteAllText(PathOf("world.json"), "{");
        before = Bytes();
        Assert.Throws<JsonException>(() => ZoneReroll.Ground(_folder, plan, Between, Hero));
        Assert.Equal(before, Bytes());
    }

    /// <summary>The backup may be all that is left of what was made by hand in another zone. A reroll of a changed zone has made a copy by then, and it goes again.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ARerollThatFailsWhileItWritesKeepsTheBackup(bool isChanged, bool onlyAtTheEnd)
    {
        var plan = RerollWithBackup();
        if (isChanged)
        {
            Paint((plan.Zones[Between].Left, Sky, Rock));
        }

        RefuseToDelete(onlyAtTheEnd);
        var before = Bytes();

        Assert.Throws<SqliteException>(() => ZoneReroll.Ground(_folder, plan, Between, Hero));

        Assert.Equal(before, Bytes());
    }

    /// <summary>
    /// The game may stop when the new map is saved, and the copy of the old one is not yet the backup. The next reroll puts this
    /// in order first, also when it needs no copy itself, and also when it then fails.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheCopyOfARerollThatWasSavedBecomesTheBackup(bool nextOneFails)
    {
        var plan = RerollWithBackup();
        var backup = Bytes()["level.before-reroll.db"];
        Paint((plan.Zones[Between].Left, Sky, Rock));
        plan = ZoneReroll.Ground(_folder, plan, Between, Hero);
        var replaced = Bytes()["level.before-reroll.db"];
        File.Move(PathOf("level.before-reroll.db"), PathOf("level.next.before-reroll.db"));
        File.WriteAllBytes(PathOf("level.before-reroll.db"), Convert.FromHexString(backup));
        Assert.NotEqual(backup, replaced);

        RerollUntouched(plan, nextOneFails);

        Assert.Equal(replaced, Bytes()["level.before-reroll.db"]);
        Assert.False(File.Exists(PathOf("level.next.before-reroll.db")));
    }

    /// <summary>
    /// The game may also stop before the new map is saved. The copy is then of no use, and may be cut off. The next reroll changes
    /// the count of rerolls in the map, so the copy has to go before that, or it would pass for one of a reroll that was saved.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TheCopyOfARerollThatWasNotSavedDoesNotReplaceTheBackup(bool isCutOff, bool nextOneFails)
    {
        var plan = RerollWithBackup();
        var files = Bytes();
        File.WriteAllBytes(PathOf("level.next.before-reroll.db"), isCutOff ? [] : Convert.FromHexString(files["level.db"]));
        // What the user does afterwards makes the map another one than the copy.
        Paint((plan.Zones[Between].Left, Sky, Rock));

        RerollUntouched(plan, nextOneFails);

        Assert.Equal(files["level.before-reroll.db"], Bytes()["level.before-reroll.db"]);
        Assert.False(File.Exists(PathOf("level.next.before-reroll.db")));
    }

    [Fact]
    public void AnOutdatedPlanIsRefused()
    {
        var outdated = Read().Plan;
        ZoneReroll.Ground(_folder, outdated, 0, Hero);
        var before = Bytes();

        // Saving it would say that zone 0 still has its first seeds.
        Assert.Contains("world.json", Assert.ThrowsAny<ArgumentException>(() => ZoneReroll.Ground(_folder, outdated, Between, Hero)).Message, StringComparison.Ordinal);
        Assert.Contains("world.json", Assert.ThrowsAny<ArgumentException>(() => ZoneReroll.Enemies(_folder, outdated, Between, Hero)).Message, StringComparison.Ordinal);
        Assert.Equal(before, Bytes());
    }

    /// <summary>The game may stop between the map and <c>world.json</c>. What was made by hand is in the backup then, and stays there.</summary>
    [Fact]
    public void AMapThatIsNewerThanItsPlanLoadsAndCanBeRerolled()
    {
        var (old, manifest) = (Read(), File.ReadAllBytes(PathOf("world.json")));
        Paint((old.Plan.Zones[Between].Left, Sky, Rock));
        ZoneReroll.Ground(_folder, old.Plan, Between, Hero);
        var rerolled = Read();
        File.WriteAllBytes(PathOf("world.json"), manifest);

        var stopped = Read();
        AssertSame(old.Plan, stopped.Plan);

        // The old seed leads to the zone that is there already.
        ZoneReroll.Ground(_folder, stopped.Plan, Between, Hero);
        var again = Read();
        AssertSame(rerolled.Plan, again.Plan);
        Assert.Equal(Cells(rerolled.Map, 0, rerolled.Map.Width), Cells(again.Map, 0, again.Map.Width));
        AssertBackupHas(old.Plan.Zones[Between].Left);
    }

    [Fact]
    public void AnOpenEditorSeesTheRerollAndCanStillSave()
    {
        using var editor = OpenMap();
        var before = editor.Load();
        ZoneReroll.Ground(_folder, Read().Plan, Between, Hero);

        var map = editor.Load();
        Assert.NotEqual(Cells(before, 0, before.Width), Cells(map, 0, map.Width));
        map.SetTile(3, Sky, Rock);
        editor.SaveChunks(map, [map.TileToChunk(3, Sky)], byHand: true);
        Assert.True(Read().Map.IsSolid(3, Sky));
    }

    /// <summary>The start of the world is a thing like any other, but there must be one, and only one.</summary>
    [Fact]
    public void TheWorldKeepsItsOneStart()
    {
        var plan = Read().Plan;
        var spawn = Read().Things.Single(IsStart);
        var zone = plan.Zones[Between];
        using (var database = OpenMap())
        {
            spawn = database.UpdatePositionThing(spawn with { X = (zone.Left + 100) * Tile, Y = Sky * Tile });
        }

        // It is in another zone now, so the generator does not put a second one where the first was.
        plan = ZoneReroll.Ground(_folder, plan, 0, Hero);
        Assert.Equal(spawn, Read().Things.Single(IsStart));

        // Where the generator puts none, it stays near where the user had it, on a floor of the new zone.
        ZoneReroll.Ground(_folder, plan, Between, Hero);
        using var level = Load();
        var moved = level.PositionThings.Single(IsStart);
        Assert.True(IsIn(zone, moved));
        WorldRules.Check(level);

        static bool IsStart(PlacedThing thing) => thing.TypeKey == ThingTypes.PlayerSpawn.TypeKey;
    }

    [Fact]
    public void RerollingEnemiesChangesNoTileAndKeepsYours()
    {
        var start = Read();
        var zone = start.Plan.Zones[Last];
        var generated = start.Things.Where(thing => IsIn(zone, thing) && IsEnemy(thing)).ToArray();
        PlacedThing placed, moved, changed;
        // On the right edge of the world, which belongs to the last zone although no zone is on its right.
        placed = Place(generated[0].TypeKey, (zone.Left + zone.Width) * Tile, Sky * Tile);
        using (var database = OpenMap())
        {
            moved = database.UpdatePositionThing(generated[1] with { X = generated[1].X + 64f });
            changed = database.UpdatePositionThing(generated[2] with { Name = "Mine", Enabled = false });
        }

        var before = Read();

        var plan = ZoneReroll.Enemies(_folder, before.Plan, Last, Hero);

        var after = Read();
        AssertSame(before.Plan with { Zones = before.Plan.Zones.SetItem(Last, zone with { EnemySeed = WorldSeeds.Derive(zone.EnemySeed, "reroll") }) }, after.Plan);
        AssertSame(plan, after.Plan);
        Assert.Equal(Cells(before.Map, 0, before.Map.Width), Cells(after.Map, 0, after.Map.Width));
        Assert.Equal(before.Zones, after.Zones);
        Assert.True(after.Zones[Last].ChangedByHand);
        Assert.False(File.Exists(PathOf("level.before-reroll.db")));

        bool IsReplaced(PlacedThing thing) => IsIn(zone, thing) && IsEnemy(thing) && thing.Generated;
        var kept = before.Things.Where(thing => !IsReplaced(thing)).ToArray();
        Assert.Equal(kept, after.Things.Where(thing => !IsReplaced(thing)));
        Assert.All(new[] { placed, moved, changed }, mine => Assert.Contains(mine, kept));
        Assert.All(new[] { Roster.Horse.Key, "save-point", "object", ThingTypes.GiantTreeKey }, key => Assert.Contains(kept, thing => IsIn(zone, thing) && thing.TypeKey == key));

        var enemies = after.Things.Where(IsReplaced).ToArray();
        Assert.Empty(before.Things.Where(IsReplaced).Select(thing => thing.ThingId).Intersect(enemies.Select(thing => thing.ThingId)));
        Assert.NotEqual(before.Things.Where(IsReplaced).Select(PositionOf), enemies.Select(PositionOf));
        Assert.InRange(enemies.Length, generated.Length - 5, generated.Length - 1);
        Assert.All(enemies, enemy => Assert.All(new[] { moved, changed }, mine => Assert.True((PositionOf(enemy) - PositionOf(mine)).Length() >= 6 * Tile)));
        var saves = after.Things.Where(thing => thing.TypeKey == "save-point").ToArray();
        Assert.All(enemies, enemy => Assert.All(saves, save => Assert.True((PositionOf(enemy) - PositionOf(save)).Length() >= 14 * Tile)));
    }

    [Fact]
    public void RerollingEnemiesUsesHandEditedFloors()
    {
        var plan = Read().Plan;
        var zone = plan.Zones[Between];
        // The same reroll of an untouched copy tells where the enemies would stand.
        var untouched = world.Copy();
        ZoneReroll.Enemies(untouched, plan, Between, Hero);
        GeneratedThing[] expected = [.. EnemiesOf(Read(untouched), zone)];
        var changes = new List<(int X, int Y, TileCell2D Tile)>();
        foreach (var enemy in expected.Take(expected.Length / 2))
        {
            var (x, y) = ((int)(enemy.Position.X / Tile), (int)(enemy.Position.Y / Tile));
            // All of the floor below its body, down to where nothing carries it.
            changes.AddRange(from column in Enumerable.Range(x - 2, 5) from row in Enumerable.Range(y - 5, 5) select (column, row, default(TileCell2D)));
        }

        // Somebody also closed the way in from the left, and left a hole in the rock where the gate was.
        var gate = plan.Gates[Between].Ground;
        changes.AddRange(from column in new[] { zone.Left, zone.Left + 1 } from row in Enumerable.Range(0, WorldPlan.Height) where column > zone.Left || row < gate || row > gate + 3 select (column, row, Rock));
        Paint([.. changes]);

        ZoneReroll.Enemies(_folder, plan, Between, Hero);

        var after = Read();
        var check = new ReachCheck(Hero, ReachGrid.From(after.Map, ThingTypes.ToGiantTrees(after.Things), zone.Left, zone.Width));
        var reach = check.From(new(zone.Left + zone.Width - 1, plan.Gates[Between + 1].Ground));
        Assert.Contains(expected, enemy => WorldRules.WhyNoRoom(enemy, check, reach) is not null);
        GeneratedThing[] enemies = [.. EnemiesOf(after, zone)];
        Assert.InRange(enemies.Length, expected.Length / 2, expected.Length * 2);
        Assert.All(enemies, enemy => Assert.Null(WorldRules.WhyNoRoom(enemy, check, reach)));
        Assert.True(after.Zones[Between].ChangedByHand);
    }

    private static void AssertSame(WorldPlan expected, WorldPlan actual)
    {
        Assert.Equal(expected.Seed, actual.Seed);
        Assert.Equal(expected.Zones.ToArray(), actual.Zones.ToArray());
        Assert.Equal(expected.Gates.ToArray(), actual.Gates.ToArray());
    }

    private static IEnumerable<GeneratedThing> EnemiesOf(Contents contents, ZonePlan zone) =>
        contents.Things.Where(thing => IsIn(zone, thing) && IsEnemy(thing)).Select(thing => new GeneratedThing(thing.TypeKey, PositionOf(thing)));

    private static bool IsEnemy(PlacedThing thing) => ThingTypes.Require(thing.TypeKey).Enemy is not null;

    private static bool IsIn(ZonePlan zone, PlacedThing thing) => thing.X >= zone.Left * Tile && (thing.X < (zone.Left + zone.Width) * Tile || (zone.Index == Last && thing.X == (zone.Left + zone.Width) * Tile));

    private static Vector2f PositionOf(PlacedThing thing) => new(thing.X, thing.Y);

    private static TileCell2D[] Cells(EditableTileMap2D map, int left, int end) => [.. from x in Enumerable.Range(left, end - left) from y in Enumerable.Range(0, map.Height) select map.GetTile(x, y)];

    private string PathOf(string file) => Path.Combine(_folder, file);

    private LevelDatabase OpenMap() => LevelDatabase.Open(PathOf("level.db"));

    private LevelData Load() => LevelFiles.Load(PathOf("world.json"));

    private void Paint(params (int X, int Y, TileCell2D Tile)[] tiles)
    {
        using var database = OpenMap();
        var map = database.Load();
        foreach (var (x, y, tile) in tiles)
        {
            map.SetTile(x, y, tile);
        }

        database.SaveChunks(map, [.. tiles.Select(tile => map.TileToChunk(tile.X, tile.Y)).Distinct()], byHand: true);
    }

    private PlacedThing Place(string typeKey, float x, float y)
    {
        using var database = OpenMap();
        return database.CreatePositionThing(new(database.LoadThingDefinitions().First(definition => definition.TypeKey == typeKey).DefinitionId, null, true, x, y));
    }

    /// <summary>Rerolls the first zone after a change by hand, so that there is a backup.</summary>
    private WorldPlan RerollWithBackup()
    {
        var plan = Read().Plan;
        Paint((plan.Zones[0].Left, Sky, Rock));
        plan = ZoneReroll.Ground(_folder, plan, 0, Hero);
        AssertBackupHas(plan.Zones[0].Left);
        return plan;
    }

    /// <summary>Rerolls the last zone, which nobody has changed, so that the reroll makes no copy.</summary>
    private void RerollUntouched(WorldPlan plan, bool fails)
    {
        Assert.False(Read().Zones[Last].ChangedByHand);
        if (fails)
        {
            RefuseToDelete();
            Assert.Throws<SqliteException>(() => ZoneReroll.Ground(_folder, plan, Last, Hero));
        }
        else
        {
            ZoneReroll.Ground(_folder, plan, Last, Hero);
        }
    }

    private void AssertBackupHas(int columnOfRock)
    {
        using var backup = LevelDatabase.OpenRead(PathOf("level.before-reroll.db"));
        Assert.True(backup.Load().IsSolid(columnOfRock, Sky));
    }

    /// <summary>Makes the map refuse a reroll when a part of it is written already, or only when all of it is and the transaction ends.</summary>
    private void RefuseToDelete(bool onlyAtTheEnd = false)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = PathOf("level.db"), Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = onlyAtTheEnd
            ? """
              CREATE TABLE refused(thing_id INTEGER REFERENCES things(thing_id) DEFERRABLE INITIALLY DEFERRED);
              CREATE TRIGGER refuse AFTER DELETE ON things BEGIN INSERT INTO refused VALUES(-1); END;
              """
            : "CREATE TRIGGER refuse BEFORE DELETE ON things BEGIN SELECT RAISE(ABORT, 'refused'); END;";
        command.ExecuteNonQuery();
    }

    private sealed record Contents(WorldPlan Plan, LevelInfo Info, EditableTileMap2D Map, IReadOnlyList<PlacedThing> Things, IReadOnlyList<GeneratedZone> Zones);

    private Contents Read() => Read(_folder);

    private static Contents Read(string folder)
    {
        using var level = LevelFiles.Load(Path.Combine(folder, "world.json"));
        using var database = LevelDatabase.OpenRead(level.Maps[0].DatabasePath);
        return new(level.Plan!, level.Info, level.Maps[0].TileMap, level.PositionThings, database.LoadGeneratedZones());
    }

    /// <summary>Every file of the folder. SQLite holds on to its own until it is told to let go.</summary>
    private Dictionary<string, string> Bytes() => Directory.GetFileSystemEntries(_folder).ToDictionary(file => Path.GetFileName(file), file =>
    {
        LevelDatabase.ReleaseFile(file);
        return Convert.ToHexString(File.ReadAllBytes(file));
    });
}

/// <summary>A class of its own, because it takes as long as all the others and only classes run at the same time.</summary>
public sealed class ZoneRerollTestsOfTheRules(SavedWorld world) : IClassFixture<SavedWorld>
{
    [Fact]
    public void ARerolledWorldStillPassesTheRules()
    {
        var (folder, hero) = (world.Copy(), LevelFiles.HeroTraversal());
        WorldPlan plan;
        using (var start = LevelFiles.Load(Path.Combine(folder, "world.json")))
        {
            plan = start.Plan!;
        }

        for (var zone = 0; zone < plan.Zones.Length; zone++)
        {
            plan = ZoneReroll.Ground(folder, plan, zone, hero);
        }

        using (var level = LevelFiles.Load(Path.Combine(folder, "world.json")))
        {
            WorldRules.Check(level);
        }

        for (var zone = 0; zone < plan.Zones.Length; zone++)
        {
            plan = ZoneReroll.Enemies(folder, plan, zone, hero);
        }

        using var again = LevelFiles.Load(Path.Combine(folder, "world.json"));
        WorldRules.Check(again);
        // A gate still has the floors that both sides share.
        var check = new ReachCheck(hero, ReachGrid.From(again.TileMap, again.GiantTrees));
        Assert.All(plan.Gates.Skip(1).SkipLast(1), gate => Assert.All(new[] { gate.Ground, gate.Cave, gate.High }.OfType<int>(), row =>
            Assert.True(check.CanStand(gate.X - 1, row) && check.CanStand(gate.X, row), $"Row {row} is no floor on both sides of column {gate.X}.")));
    }
}
