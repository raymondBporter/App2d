using App2d.Core.Tiles;
using App2d.Core.Validation;
using App2d.WorldGeneration;
using Microsoft.Data.Sqlite;
using System.Buffers.Binary;
using System.Globalization;

namespace App2d.Levels;

/// <summary>
/// One authored level in one SQLite file. Tiles are run-length encoded per chunk so a
/// single edit rewrites a single row rather than the whole level.
/// </summary>
public sealed partial class LevelDatabase : IDisposable
{
    public const int CurrentFormatVersion = 4;
    /// <summary>How long to wait for another program that has locked the file.</summary>
    private const int DefaultSecondsToWait = 30;
    private const string GroundRerollsKey = "ground_rerolls";

    private readonly SqliteConnection _connection;

    private LevelDatabase(SqliteConnection connection) => _connection = connection;

    public int FormatVersion => (int)ReadScalarLong("PRAGMA user_version;");

    public int ChunkRowCount => (int)ReadScalarLong("SELECT COUNT(*) FROM chunks;");

    /// <summary>Opens a current level for editing, or creates the current schema in an empty database.</summary>
    public static LevelDatabase Open(string path) => Open(path, DefaultSecondsToWait);

    private static LevelDatabase Open(string path, int secondsToWait)
    {
        Ensure.NotNullOrWhiteSpace(path);
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var connection = CreateConnection(path, SqliteOpenMode.ReadWriteCreate);
        connection.DefaultTimeout = secondsToWait;
        connection.Open();

        try
        {
            EnableForeignKeys(connection);
            Initialize(connection);
        }
        catch
        {
            connection.Dispose();
            throw;
        }

        return new LevelDatabase(connection);
    }

    /// <summary>
    /// Opens an existing level for reading only. Loading must not write: opening
    /// read-write and running DDL bumps SQLite's file change counter, which dirties
    /// the committed level asset in git on every game launch.
    /// </summary>
    public static LevelDatabase OpenRead(string path, int secondsToWait = DefaultSecondsToWait)
    {
        Ensure.NotNullOrWhiteSpace(path);
        Ensure.ThrowIf(!File.Exists(path), $"The level file '{path}' does not exist.");
        if (File.Exists(path + "-journal"))
        {
            // A game that stopped in the middle of a change leaves this. SQLite takes the change back, but not for one who only reads.
            Open(path, secondsToWait).Dispose();
        }

        var connection = CreateConnection(path, SqliteOpenMode.ReadOnly);
        connection.DefaultTimeout = secondsToWait;
        connection.Open();

        try
        {
            EnableForeignKeys(connection);
            var database = new LevelDatabase(connection);
            RequireCurrentVersion(database.FormatVersion);
            return database;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    /// <summary>Lets go of a level file that was closed. SQLite's connection pool keeps it open until then, and it can be neither moved nor deleted.</summary>
    public static void ReleaseFile(string path)
    {
        foreach (var mode in new[] { SqliteOpenMode.ReadWriteCreate, SqliteOpenMode.ReadOnly })
        {
            using var connection = CreateConnection(path, mode);
            SqliteConnection.ClearPool(connection);
        }
    }

    /// <summary>A number that is another one after every change that was saved in a level file, whoever made it. SQLite counts them in the head of the file.</summary>
    public static uint ReadChangeCounter(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        file.Position = 24;
        Span<byte> counter = stackalloc byte[sizeof(uint)];
        file.ReadExactly(counter);
        return BinaryPrimitives.ReadUInt32BigEndian(counter);
    }

    public void Save(EditableTileMap2D map, ulong sourceSeed)
    {
        Ensure.NotNull(map);

        using var transaction = _connection.BeginTransaction();
        WriteMeta("width", map.Width);
        WriteMeta("height", map.Height);
        WriteMeta("tile_size", map.TileSize);
        WriteMeta("chunk_size", map.ChunkSize);
        WriteMeta("origin_x", map.Origin.X);
        WriteMeta("origin_y", map.Origin.Y);
        WriteMeta("source_seed", sourceSeed.ToString(CultureInfo.InvariantCulture));
        WriteTilesetCatalog(map.TilesetIds);

        using (var clear = _connection.CreateCommand())
        {
            clear.CommandText = "DELETE FROM chunks;";
            clear.ExecuteNonQuery();
        }

        var buffer = new TileCell2D[map.ChunkSize * map.ChunkSize];
        for (var cy = 0; cy < map.ChunkRows; cy++)
        {
            for (var cx = 0; cx < map.ChunkColumns; cx++)
            {
                WriteChunk(map, new TileChunk2D(cx, cy), buffer);
            }
        }

        transaction.Commit();
    }

    /// <summary>Commits one chunk in its own transaction. A convenience wrapper over <see cref="SaveChunks"/>.</summary>
    public void SaveChunk(EditableTileMap2D map, TileChunk2D chunk) =>
        SaveChunks(map, [chunk]);

    /// <summary>
    /// Commits every given chunk in a single transaction. Microsoft.Data.Sqlite has no
    /// nested transactions, so phase 2's per-stroke write-through -- which can touch several
    /// chunks per stroke -- must call this once per stroke rather than <see cref="SaveChunk"/>
    /// per chunk, or a crash mid-stroke could leave part of the stroke durable while the
    /// in-memory undo stack is gone. A change <paramref name="byHand"/> marks the zones that the chunks belong to.
    /// </summary>
    public void SaveChunks(EditableTileMap2D map, ReadOnlySpan<TileChunk2D> chunks, bool byHand = false)
    {
        Ensure.NotNull(map);
        var buffer = new TileCell2D[map.ChunkSize * map.ChunkSize];
        using var transaction = _connection.BeginTransaction();
        WriteTilesetCatalog(map.TilesetIds);
        foreach (var chunk in chunks)
        {
            WriteChunk(map, chunk, buffer);
            if (byHand)
            {
                MarkZones(chunk.X * map.ChunkSize, (chunk.X * map.ChunkSize) + map.ChunkWidth(chunk.X) - 1);
            }
        }

        transaction.Commit();
    }

    /// <summary>
    /// What a reroll of a zone's ground writes: the zone's chunks of the map, and these things for all that stood in the zone,
    /// which then counts as unchanged. If somebody had changed the zone, the file as it was before goes to <paramref name="backupPath"/>.
    /// The one that is there from last time may be all that is left of somebody's work. So a zone that nobody changed leaves it
    /// alone, and any other is copied to <paramref name="copyPath"/> first, and only a reroll that is saved makes the copy the backup.
    /// </summary>
    internal void ReplaceZone(int zone, EditableTileMap2D map, IEnumerable<GeneratedThing> things, string copyPath, string backupPath)
    {
        Ensure.NotNull(map);
        // Also when this reroll makes no copy: it changes the count that tells whether one that is left over was of use.
        SettleCopy(copyPath, backupPath);
        try
        {
            // The transaction locks other writers out first. A change between the copy and the lock would be in neither file.
            using var transaction = _connection.BeginTransaction();
            var (_, first, last, isChangedByHand) = RequireZone(zone);
            if (isChangedByHand)
            {
                CopyTo(copyPath);
            }

            WriteMeta(GroundRerollsKey, (ReadGroundRerolls(_connection) ?? 0) + 1);
            var buffer = new TileCell2D[map.ChunkSize * map.ChunkSize];
            for (var cx = first / map.ChunkSize; cx <= last / map.ChunkSize; cx++)
            {
                for (var cy = 0; cy < map.ChunkRows; cy++)
                {
                    WriteChunk(map, new(cx, cy), buffer);
                }
            }

            ReplaceThingsOf(zone, static _ => true, things);
            using (var unmark = _connection.CreateCommand())
            {
                unmark.CommandText = "UPDATE generated_zones SET changed = 0 WHERE zone_index = $zone;";
                unmark.Parameters.AddWithValue("$zone", zone);
                unmark.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            // Cleanup must not hide why the reroll failed. What stays behind is settled by the next one.
            try
            {
                SettleCopy(copyPath, backupPath);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or SqliteException) { }

            throw;
        }

        SettleCopy(copyPath, backupPath);
    }

    public EditableTileMap2D Load()
    {
        var width = (int)RequireMetaLong("width");
        var height = (int)RequireMetaLong("height");
        var chunkSize = (int)RequireMetaLong("chunk_size");
        var tileSize = RequireMetaFloat("tile_size");
        var origin = new Vector2f(RequireMetaFloat("origin_x"), RequireMetaFloat("origin_y"));

        var tilesetIds = ReadTilesetCatalog();
        var map = new EditableTileMap2D(width, height, tileSize, chunkSize, origin, tilesetIds);
        var buffer = new TileCell2D[chunkSize * chunkSize];

        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT cx, cy, tiles FROM chunks;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var chunk = new TileChunk2D(reader.GetInt32(0), reader.GetInt32(1));
            var encoded = (byte[])reader["tiles"];
            var tileCount = map.ChunkWidth(chunk.X) * map.ChunkHeight(chunk.Y);
            var tiles = buffer.AsSpan(0, tileCount);
            TileRunCodec.Decode(encoded, tiles);
            map.SetChunkCells(chunk, tiles);
        }

        return map;
    }

    /// <summary>Replaces what the file says about the zones that its generator made.</summary>
    public void WriteGeneratedZones(IReadOnlyList<GeneratedZone> zones)
    {
        Ensure.NotNull(zones);
        using var transaction = _connection.BeginTransaction();
        using (var clear = _connection.CreateCommand())
        {
            clear.CommandText = "DELETE FROM generated_zones;";
            clear.ExecuteNonQuery();
        }

        foreach (var zone in zones)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = "INSERT INTO generated_zones(zone_index, first_column, last_column, changed) VALUES($index, $first, $last, $changed);";
            command.Parameters.AddWithValue("$index", zone.Index);
            command.Parameters.AddWithValue("$first", zone.FirstColumn);
            command.Parameters.AddWithValue("$last", zone.LastColumn);
            command.Parameters.AddWithValue("$changed", zone.ChangedByHand ? 1 : 0);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>The zones from left to right. A world made by hand has none.</summary>
    public IReadOnlyList<GeneratedZone> LoadGeneratedZones()
    {
        var zones = new List<GeneratedZone>();
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT zone_index, first_column, last_column, changed FROM generated_zones ORDER BY zone_index;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            zones.Add(new(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt64(3) != 0));
        }

        return zones;
    }

    private GeneratedZone RequireZone(int zone) =>
        LoadGeneratedZones().SingleOrDefault(item => item.Index == zone) ??
        throw new InvalidOperationException($"The level file has no zone {zone}.");

    /// <summary>
    /// Tells in which column of the map something stands. On the line between two columns it is the right one, so a thing on a
    /// border belongs to the zone on its right. On the right edge of the map it is the last one. Outside the map there are no zones.
    /// </summary>
    private Func<float, int> ReadColumns()
    {
        var (left, size, width) = (RequireMetaFloat("origin_x"), RequireMetaFloat("tile_size"), (int)RequireMetaLong("width"));
        return x => (x - left) / size is var column && column == width ? width - 1 : (int)MathF.Floor(column);
    }

    /// <summary>Notes that somebody changed the zones in which these places are.</summary>
    private void MarkZonesAt(params ReadOnlySpan<float> places)
    {
        // A level made by hand has no zones, and one that is still being made may have no map.
        if (LoadGeneratedZones().Count == 0)
        {
            return;
        }

        var columnOf = ReadColumns();
        foreach (var x in places)
        {
            MarkZones(columnOf(x), columnOf(x));
        }
    }

    private void MarkZones(int firstColumn, int lastColumn)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "UPDATE generated_zones SET changed = 1 WHERE first_column <= $last AND last_column >= $first;";
        command.Parameters.AddWithValue("$first", firstColumn);
        command.Parameters.AddWithValue("$last", lastColumn);
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Makes the copy from before a reroll the backup if the reroll was saved. Otherwise the map still has all that is in the
    /// copy, or the game stopped while it was made, and it goes. The map itself tells, because the count changes with it.
    /// </summary>
    private void SettleCopy(string copyPath, string backupPath)
    {
        if (!File.Exists(copyPath))
        {
            return;
        }

        bool isSaved;
        using (var copy = OpenUnpooled(copyPath, SqliteOpenMode.ReadWrite))
        {
            isSaved = ReadGroundRerolls(copy) is { } rerolls && rerolls != ReadGroundRerolls(_connection);
        }

        if (isSaved)
        {
            ReleaseFile(backupPath);
            File.Move(copyPath, backupPath, overwrite: true);
        }
        else
        {
            File.Delete(copyPath);
        }
    }

    /// <summary>How often the ground of a zone was made again in a level file, or null when the file is empty.</summary>
    private static int? ReadGroundRerolls(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name = 'meta';";
        if (Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 0)
        {
            return null;
        }

        command.CommandText = "SELECT value FROM meta WHERE key = $key;";
        command.Parameters.AddWithValue("$key", GroundRerollsKey);
        return command.ExecuteScalar() is string count ? int.Parse(count, CultureInfo.InvariantCulture) : 0;
    }

    /// <summary>Copies the file as it is without the open transaction, which SQLite does only from another connection.</summary>
    private void CopyTo(string path)
    {
        using var source = OpenUnpooled(_connection.DataSource, SqliteOpenMode.ReadOnly);
        using var copy = OpenUnpooled(path, SqliteOpenMode.ReadWriteCreate);
        source.BackupDatabase(copy);
    }

    /// <summary>Opens a file that nothing may hold open afterwards, because it will be moved or deleted.</summary>
    private static SqliteConnection OpenUnpooled(string path, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());
        connection.Open();
        return connection;
    }

    public void Dispose() => _connection.Dispose();

    private static SqliteConnection CreateConnection(string path, SqliteOpenMode mode) => new(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode }.ToString());

    private static void EnableForeignKeys(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();
    }

    private static void RequireCurrentVersion(long version) =>
        Ensure.ThrowIf(version != CurrentFormatVersion,
            $"Unsupported level format version {version}; expected {CurrentFormatVersion}.");

    private static void Initialize(SqliteConnection connection)
    {
        long version;
        using (var versionCommand = connection.CreateCommand())
        {
            versionCommand.CommandText = "PRAGMA user_version;";
            version = Convert.ToInt64(versionCommand.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        // A current file is left untouched: even re-stamping the same version bumps SQLite's change counter,
        // which would dirty a committed level in git every time the editor opens it.
        if (version == CurrentFormatVersion)
        {
            return;
        }

        using (var schema = connection.CreateCommand())
        {
            schema.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name NOT GLOB 'sqlite_*';";
            if (version != 0 || Convert.ToInt64(schema.ExecuteScalar(), CultureInfo.InvariantCulture) != 0)
                RequireCurrentVersion(version);
        }

        using var transaction = connection.BeginTransaction();
        using var create = connection.CreateCommand();
        create.CommandText = $"""
            CREATE TABLE meta(key TEXT PRIMARY KEY, value TEXT NOT NULL) WITHOUT ROWID;
            CREATE TABLE chunks(cx INTEGER NOT NULL, cy INTEGER NOT NULL, tiles BLOB NOT NULL,
                PRIMARY KEY(cx, cy)) WITHOUT ROWID;
            CREATE TABLE generated_zones(zone_index INTEGER PRIMARY KEY, first_column INTEGER NOT NULL, last_column INTEGER NOT NULL,
                changed INTEGER NOT NULL CHECK(changed IN (0, 1)));
            {ThingSchemaSql}
            {ObjectReferencesSql}
            PRAGMA user_version = {CurrentFormatVersion};
            """;
        create.ExecuteNonQuery();
        transaction.Commit();
    }

    private void WriteChunk(EditableTileMap2D map, TileChunk2D chunk, TileCell2D[] buffer)
    {
        var tiles = map.GetChunkCells(chunk, buffer);

        // A missing row means a chunk of nothing but sky, so empty sky costs no rows.
        var isEmpty = true;
        foreach (var tile in tiles)
        {
            if (tile.Kind == TileKind2D.Empty && !tile.HasBackWall)
            {
                continue;
            }

            isEmpty = false;
            break;
        }

        using var command = _connection.CreateCommand();
        if (isEmpty)
        {
            command.CommandText = "DELETE FROM chunks WHERE cx = $cx AND cy = $cy;";
        }
        else
        {
            command.CommandText = """
                INSERT INTO chunks(cx, cy, tiles) VALUES($cx, $cy, $tiles)
                ON CONFLICT(cx, cy) DO UPDATE SET tiles = excluded.tiles;
                """;
            command.Parameters.AddWithValue("$tiles", TileRunCodec.Encode(tiles));
        }

        command.Parameters.AddWithValue("$cx", chunk.X);
        command.Parameters.AddWithValue("$cy", chunk.Y);
        command.ExecuteNonQuery();
    }

    private void WriteMeta(string key, int value) =>
        WriteMeta(key, value.ToString(CultureInfo.InvariantCulture));

    private void WriteMeta(string key, float value) =>
        WriteMeta(key, value.ToString("R", CultureInfo.InvariantCulture));

    private void WriteMeta(string key, string value)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            INSERT INTO meta(key, value) VALUES($key, $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }

    private void WriteTilesetCatalog(IReadOnlyList<string> tilesetIds)
    {
        WriteMeta("tileset_count", tilesetIds.Count);
        for (var index = 0; index < tilesetIds.Count; index++)
        {
            WriteMeta($"tileset_{index}", tilesetIds[index]);
        }
    }

    private string[] ReadTilesetCatalog()
    {
        var count = int.Parse(RequireMeta("tileset_count"), CultureInfo.InvariantCulture);
        Ensure.Positive(count);
        Ensure.LessThanOrEqual(count, TileCell2D.MaximumTilesetCount);

        var ids = new string[count];
        for (var index = 0; index < count; index++)
        {
            ids[index] = RequireMeta($"tileset_{index}");
        }

        return ids;
    }

    private string RequireMeta(string key)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT value FROM meta WHERE key = $key;";
        command.Parameters.AddWithValue("$key", key);
        return Ensure.RequireNotNull(command.ExecuteScalar() as string, $"The level file is missing required metadata '{key}'.");
    }

    private long RequireMetaLong(string key) => long.Parse(RequireMeta(key), CultureInfo.InvariantCulture);

    private float RequireMetaFloat(string key) => float.Parse(RequireMeta(key), CultureInfo.InvariantCulture);

    private long ReadScalarLong(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
}
