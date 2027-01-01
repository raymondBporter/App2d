using App2d.Simulation.Player;
using App2d.WorldGeneration;
using Microsoft.Data.Sqlite;
using System.Collections.Immutable;
using System.Globalization;

namespace App2d.Editor;

/// <summary>
/// What the World tab does: it makes worlds, makes their zones again, checks them and keeps them. The long work is done beside
/// the game, one thing at a time, and only on files. <see cref="Update"/> then has the game open the world that came out of it.
/// </summary>
/// <param name="worldsFolder">Where new worlds are made.</param>
/// <param name="levelsFolder">Where a world is kept, and where <c>open-world.json</c> is.</param>
/// <param name="open">
/// Puts a loaded world in place of the open one, with the player near a place or as at a start of the game, and calls
/// <see cref="Show"/>. It is told whether this is the world that the game opens.
/// </param>
public sealed class WorldTools(string worldsFolder, string levelsFolder, Traversal traversal, Action<LevelData, bool, Vector2f?> open) : IDisposable
{
    private LevelData? _level;
    private Func<Vector2f> _playerPosition = static () => default;
    private bool _isOpenedWorld;
    private ImmutableArray<bool> _changedByHand = [];
    private Task<Result>? _work;
    private volatile string? _busy;
    private string _message = "";
    private bool _isProblem;
    private string? _whyNotSeen;
    private volatile bool _isDisposed;

    /// <summary>What came out of some work: what to say, and what to open or to mark.</summary>
    private sealed record Result(string Message, bool IsProblem = false)
    {
        /// <summary>The <c>world.json</c> of the world to open.</summary>
        public string? Opens { get; init; }
        /// <summary>What to say as well, but not before that world is loaded.</summary>
        public string OnceLoaded { get; init; } = "";
        /// <summary>The player stays where it is, because it is the same world.</summary>
        public bool StaysInPlace { get; init; }
        /// <summary>The files of the world that is open were changed. It has to be loaded again before anybody edits it.</summary>
        public bool IsChanged { get; init; }
        public ImmutableArray<FloorSpan>? LostFloors { get; init; }
    }

    /// <summary>How many zones a new world has.</summary>
    public int ZoneCount { get; init; } = WorldPlan.DefaultZoneCount;

    public string SeedText { get; set; } = "";

    /// <summary>Whether the text is a whole number from 0 to <see cref="ulong.MaxValue"/>.</summary>
    public bool HasSeed => TryReadSeed(out _);

    /// <summary>What is being done, or null.</summary>
    public string? Busy => _busy;

    /// <summary>What came out of the last work, or why it failed, and why the world could not be looked at.</summary>
    public string Message => _whyNotSeen is null ? _message : $"{_message} {_whyNotSeen}".TrimStart();
    public bool IsProblem => _isProblem || _whyNotSeen is not null;

    /// <summary>The floors that the last check found out of reach. They stay marked while they are mended one by one, until the next check.</summary>
    public ImmutableArray<FloorSpan> LostFloors { get; private set; } = [];

    /// <summary>Changes when the picture has to be drawn again.</summary>
    public int PictureVersion { get; private set; }

    public LevelData? Level => _level;

    public Vector2f PlayerPosition => _playerPosition();

    /// <summary>The zone in which the player is, counted from 0, or null in a level that was not generated.</summary>
    public int? Zone
    {
        get
        {
            if (_level?.Plan is not { } plan)
            {
                return null;
            }

            var column = PlayerPosition.X / WorldPlan.TileSize;
            var zone = plan.Zones.Length - 1;
            while (zone > 0 && column < plan.Zones[zone].Left)
            {
                zone--;
            }

            return zone;
        }
    }

    /// <summary>Whether there is a world to keep, and it is not the one that the game opens already.</summary>
    public bool CanKeep => _level?.Plan is not null && !_isOpenedWorld;

    /// <summary>Whether another world is open than the one that the game opens.</summary>
    public bool CanGoBack => _level is not null && !_isOpenedWorld;

    /// <summary>As of the last <see cref="Look"/>.</summary>
    public bool IsChangedByHand(int zone) => zone < _changedByHand.Length && _changedByHand[zone];

    /// <summary>Points the tools at the world now being played.</summary>
    public void Show(LevelData level, bool isOpenedWorld, Func<Vector2f> playerPosition)
    {
        // A seed that is typed in while the same world is loaded again stays.
        if (level.Plan is { } plan && level.Root != _level?.Root)
        {
            SeedText = plan.Seed.ToString(CultureInfo.InvariantCulture);
        }

        (_level, _isOpenedWorld, _playerPosition) = (level, isOpenedWorld, playerPosition);
        LostFloors = [];
        PictureVersion++;
    }

    /// <summary>
    /// Looks how the world is now: its picture, and which zones were changed by hand. The editor has saved everything by the time
    /// it shows the tab. When the file cannot be used, the message says why, and nobody knows which zones were changed. The game
    /// stands still meanwhile, so a file that another program has locked is not waited for as long as the work beside the game may.
    /// </summary>
    internal WorldPixels? Look()
    {
        var map = RequireLevel().Maps[0];
        (_whyNotSeen, _changedByHand) = (null, []);
        try
        {
            using var database = LevelDatabase.OpenRead(map.DatabasePath, secondsToWait: 1);
            _changedByHand = [.. database.LoadGeneratedZones().Select(zone => zone.ChangedByHand)];
            return WorldPicture.Draw(map.TileMap, database.LoadPositionThings(), LostFloors);
        }
        catch (Exception error) when (IsShown(error))
        {
            _whyNotSeen = error.Message;
            return null;
        }
    }

    /// <summary>Makes the world of the seed and opens it. One that was made before is opened as it is.</summary>
    public void NewWorld()
    {
        if (Busy is not null || !TryReadSeed(out var seed))
        {
            return;
        }

        var folder = Path.Combine(worldsFolder, $"world-{seed}");
        if (Directory.Exists(folder))
        {
            Start($"Opening world {seed}", () => new($"World {seed} was made before. It is as you left it in {folder}.") { Opens = ManifestOf(folder) });
            return;
        }

        Start($"Making world {seed}", () =>
        {
            var layout = Path.Combine(levelsFolder, "overworld.json");
            var plan = File.Exists(layout) ? Overworld.Plan(seed, layout) : WorldPlan.Create(seed, ZoneCount);
            WorldFolder.Write(folder, WorldGenerator.Create(plan, traversal));
            return new($"World {seed} is new.") { Opens = ManifestOf(folder) };
        });
    }

    public void NextSeed()
    {
        if (Busy is null && TryReadSeed(out var seed))
        {
            SeedText = unchecked(seed + 1).ToString(CultureInfo.InvariantCulture);
            NewWorld();
        }
    }

    public void RerollGround(int zone)
    {
        var isCopied = false;
        Reroll($"Making zone {zone + 1} again", $"Zone {zone + 1} is new.",
            (folder, plan) =>
            {
                // Only a zone that was changed leaves a copy, and afterwards nothing says any more that it was.
                using (var database = LevelDatabase.OpenRead(MapOf(folder)))
                {
                    isCopied = database.LoadGeneratedZones()[zone].ChangedByHand;
                }

                ZoneReroll.Ground(folder, plan, zone, traversal);
            },
            folder =>
            {
                var replaced = $"Zone {zone + 1} was replaced all the same.";
                if (!isCopied)
                {
                    return replaced;
                }

                // When the last step of the reroll fails, the old map is still under the name of the copy.
                var old = File.Exists(Path.Combine(folder, ZoneReroll.CopyFile)) ? ZoneReroll.CopyFile : ZoneReroll.BackupFile;
                return $"{replaced} The old one is in {old} until the next reroll of ground that you changed by hand.";
            });
    }

    public void RerollEnemies(int zone) => Reroll($"Placing new enemies in zone {zone + 1}", $"Zone {zone + 1} has new enemies.",
        (folder, plan) => ZoneReroll.Enemies(folder, plan, zone, traversal),
        _ => $"Zone {zone + 1} has new enemies all the same.");

    public void RerollAllEnemies()
    {
        var (count, replaced, counter) = (0, 0, 0u);
        Reroll("Placing new enemies", "Every zone has new enemies.",
            (folder, plan) =>
            {
                count = plan.Zones.Length;
                for (var zone = 0; zone < count && !_isDisposed; zone++)
                {
                    _busy = $"Placing new enemies in zone {zone + 1} of {count}";
                    counter = LevelDatabase.ReadChangeCounter(MapOf(folder));
                    plan = ZoneReroll.Enemies(folder, plan, zone, traversal);
                    replaced++;
                }
            },
            folder =>
            {
                // The zone that failed has new enemies too, if it was a file after the map that could not be written.
                replaced += LevelDatabase.ReadChangeCounter(MapOf(folder)) == counter ? 0 : 1;
                return replaced == count ? "Every zone has new enemies all the same."
                    : replaced == 1 ? "Zone 1 has new enemies, the others do not."
                    : $"Zones 1 to {replaced} have new enemies, the others do not.";
            });
    }

    /// <summary>Looks for floors that the player cannot reach from the start of the world, and changes nothing.</summary>
    public void CheckWorld()
    {
        var (root, old) = (RequireLevel().Root, RequireLevel().Maps[0]);
        Start("Checking the world", () =>
        {
            var map = WorldFile.LoadMap(old.DatabasePath, old.Id, old.Name, old.ZoneId, old.Identity, root);
            var start = StandingPlace.Nearest(map.TileMap, map.GiantTrees, traversal, map.Arrival(traversal.PlayerColliderSize.Y, traversal.GroundProbeDistance));
            var check = new ReachCheck(traversal, ReachGrid.From(map.TileMap, map.GiantTrees));
            var lost = check.From(StandingPlace.FloorAt(start - map.TileMap.Origin, traversal)).LostFloors;
            var message = lost.Length switch
            {
                0 => "Every floor can be reached.",
                1 => "1 floor cannot be reached. It is red on the picture.",
                _ => $"{lost.Length} floors cannot be reached. They are red on the picture.",
            };
            return new(message, IsProblem: !lost.IsEmpty) { LostFloors = lost };
        });
    }

    /// <summary>Copies the world to the levels and makes it the one that the game opens. From then on the copy is played and changed.</summary>
    public void KeepWorld()
    {
        if (!CanKeep)
        {
            return;
        }

        var (folder, first) = (RequireLevel().Root, $"world-{RequireLevel().Plan!.Seed}");
        Start("Keeping this world", () =>
        {
            var name = first;
            for (var number = 2; Path.Exists(Path.Combine(levelsFolder, name)); number++)
            {
                name = $"{first}-{number}";
            }

            var kept = Path.Combine(levelsFolder, name);
            WorldFolder.Write(kept, partial => Copy(folder, partial));
            try
            {
                LevelFiles.SetOpenedWorld(name, levelsFolder);
            }
            catch (Exception error) when (IsShown(error))
            {
                return new($"The world was copied to {kept}, but the game does not open it yet. {error.Message}", IsProblem: true);
            }

            return new($"Kept as {name}. The game opens it from now on.") { Opens = ManifestOf(kept), StaysInPlace = true };
        });
    }

    /// <summary>Opens the world that the game opens, after others were tried. The player goes on from its save.</summary>
    public void BackToYourWorld()
    {
        if (!CanGoBack)
        {
            return;
        }

        Start("Opening your world", () =>
        {
            var name = LevelFiles.OpenedWorld(levelsFolder);
            return new("") { Opens = ManifestOf(Path.Combine(levelsFolder, name)), OnceLoaded = $"This is {name}, the world that the game opens." };
        });
    }

    /// <summary>Finishes work that is done. Call it on the game's own thread, where a world can be opened.</summary>
    public void Update()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return;
        }

        (_work, _busy) = (null, null);
        Result result;
        try
        {
            result = work.GetAwaiter().GetResult();
        }
        catch (Exception error) when (IsShown(error))
        {
            (_message, _isProblem) = (error.Message, true);
            return;
        }

        (_message, _isProblem) = (result.Message, result.IsProblem);
        if (result.LostFloors is { } lost)
        {
            LostFloors = lost;
            PictureVersion++;
        }

        if (result.Opens is not { } path)
        {
            return;
        }

        LevelData level;
        bool isOpenedWorld;
        try
        {
            // The same world loaded again is the opened one as much as it was. Asked first, because a loaded world would have to be let go again.
            var folder = Path.GetDirectoryName(path)!;
            isOpenedWorld = folder == _level?.Root ? _isOpenedWorld : LevelFiles.IsOpenedWorld(folder, levelsFolder);
            level = LevelFiles.Load(path);
        }
        // When a changed world does not load again, the game ends, because the editor would write the old tiles over the new ones.
        catch (Exception error) when (IsShown(error) && !result.IsChanged)
        {
            (_message, _isProblem) = ($"{result.Message} {error.Message}".TrimStart(), true);
            return;
        }

        _message += result.OnceLoaded;
        // An error from here on is not shown: the world that was open is gone, and there is nothing to go on with.
        open(level, isOpenedWorld, result.StaysInPlace ? PlayerPosition : null);
    }

    /// <summary>Waits for work that is still writing.</summary>
    public void Dispose()
    {
        _isDisposed = true;
        if (_work is { } work)
        {
            Task.WaitAny(work);
        }
    }

    /// <summary>
    /// What another seed, a disk with room on it or a file that nobody holds puts right. Of SQLite's errors that is a database that
    /// is busy, locked, read-only, cannot be read, is full or cannot be opened. Everything else is a mistake in the game or in its files.
    /// </summary>
    internal static bool IsShown(Exception error) => error is WorldGenerationException or IOException or UnauthorizedAccessException or SqliteException { SqliteErrorCode: 5 or 6 or 8 or 10 or 13 or 14 };

    private void Reroll(string busy, string done, Action<string, WorldPlan> reroll, Func<string, string> whatIsSaved)
    {
        if (RequireLevel() is not { Plan: not null, Root: var folder })
        {
            return;
        }

        Start(busy, () =>
        {
            var map = MapOf(folder);
            var before = LevelDatabase.ReadChangeCounter(map);
            var again = new Result(done) { Opens = ManifestOf(folder), StaysInPlace = true, IsChanged = true };
            try
            {
                // The plan is read every time, because after a reroll that failed nobody can tell which one the file has.
                reroll(folder, WorldFolder.ReadManifest(folder).Generator!);
                return again;
            }
            catch (Exception error) when (IsShown(error) && LevelDatabase.ReadChangeCounter(map) != before)
            {
                // The map on disk is not the one that is open any more.
                return again with { Message = $"{error.Message} {whatIsSaved(folder)}", IsProblem = true };
            }
        });
    }

    private void Start(string busy, Func<Result> work)
    {
        if (Busy is not null)
        {
            return;
        }

        (_busy, _message, _isProblem) = (busy, "", false);
        _work = Task.Run(work);
    }

    private LevelData RequireLevel() => _level ?? throw new InvalidOperationException("Show a world first.");

    private bool TryReadSeed(out ulong seed) => ulong.TryParse(SeedText, NumberStyles.None, CultureInfo.InvariantCulture, out seed);

    private static string MapOf(string folder) => Path.Combine(folder, WorldFolder.MapFile);

    private static string ManifestOf(string folder) => Path.Combine(folder, WorldFolder.ManifestFile);

    /// <summary>The map from before a reroll stays behind, with the world that is left as it is.</summary>
    private static void Copy(string folder, string destination)
    {
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Where(file => !file.Contains(ZoneReroll.BackupSuffix, StringComparison.Ordinal)))
        {
            var copy = Path.Combine(destination, Path.GetRelativePath(folder, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
    }
}
