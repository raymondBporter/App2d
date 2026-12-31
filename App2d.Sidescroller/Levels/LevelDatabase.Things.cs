using App2d.Core.Validation;
using App2d.WorldGeneration;
using Microsoft.Data.Sqlite;
using System.Collections.Immutable;

namespace App2d.Levels;

public sealed partial class LevelDatabase
{
    /// <summary>The thing type whose definition places an authored object file.</summary>
    public const string ObjectTypeKey = "object";

    private const string ThingSchemaSql = """
        CREATE TABLE thing_definitions(
            definition_id INTEGER PRIMARY KEY,
            type_key TEXT NOT NULL,
            name TEXT NOT NULL);
        CREATE TABLE things(
            thing_id INTEGER PRIMARY KEY,
            definition_id INTEGER NOT NULL
                REFERENCES thing_definitions(definition_id) ON DELETE RESTRICT,
            name TEXT,
            enabled INTEGER NOT NULL DEFAULT 1 CHECK(enabled IN (0, 1)),
            generated INTEGER NOT NULL DEFAULT 0 CHECK(generated IN (0, 1)));
        CREATE TABLE transforms(
            thing_id INTEGER PRIMARY KEY
                REFERENCES things(thing_id) ON DELETE CASCADE,
            x REAL NOT NULL,
            y REAL NOT NULL,
            rotation REAL NOT NULL DEFAULT 0);
        CREATE INDEX things_definition_id_idx ON things(definition_id);
        """;

    private const string ObjectReferencesSql = """
        CREATE TABLE object_references(
            definition_id INTEGER PRIMARY KEY
                REFERENCES thing_definitions(definition_id) ON DELETE CASCADE,
            asset TEXT NOT NULL);
        """;

    public IReadOnlyList<ThingDefinition> LoadThingDefinitions()
    {
        var records = new List<ThingDefinition>();
        using var command = _connection.CreateCommand();
        command.CommandText = """
            SELECT d.definition_id, d.type_key, d.name, o.asset
            FROM thing_definitions d
            LEFT JOIN object_references o USING(definition_id)
            ORDER BY d.name, d.definition_id;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            records.Add(new ThingDefinition(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3)));
        }
        return records;
    }

    public IReadOnlyList<PlacedThing> LoadPositionThings()
    {
        var records = new List<PlacedThing>();
        using var command = _connection.CreateCommand();
        command.CommandText = """
            SELECT
                t.thing_id, t.definition_id, d.type_key, d.name, t.name, t.enabled,
                x.x, x.y, x.rotation, o.asset, t.generated
            FROM things t
            JOIN thing_definitions d USING(definition_id)
            LEFT JOIN transforms x USING(thing_id)
            LEFT JOIN object_references o USING(definition_id)
            ORDER BY t.thing_id;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var thingId = reader.GetInt64(0);
            var typeKey = reader.GetString(2);
            RequireThingPiece(reader, 6, thingId, "transforms", typeKey);
            records.Add(new PlacedThing(
                thingId,
                reader.GetInt64(1),
                typeKey,
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetInt64(5) != 0,
                reader.GetFloat(6),
                reader.GetFloat(7),
                reader.GetFloat(8),
                reader.IsDBNull(9) ? null : reader.GetString(9),
                reader.GetInt64(10) != 0));
        }
        return records;
    }

    /// <summary>An <c>object</c> definition names the asset file it places; every other type takes none.</summary>
    public ThingDefinition CreateThingDefinition(string typeKey, string name, string? asset = null)
    {
        using var transaction = _connection.BeginTransaction();
        var definition = InsertThingDefinition(typeKey, name, asset);
        transaction.Commit();
        return definition;
    }

    private ThingDefinition InsertThingDefinition(string typeKey, string name, string? asset)
    {
        Ensure.NotNullOrWhiteSpace(typeKey);
        Ensure.NotNullOrWhiteSpace(name);
        var normalizedAsset = NormalizeAsset(typeKey.Trim(), asset);
        long definitionId;
        using (var command = _connection.CreateCommand())
        {
            command.CommandText = """
                INSERT INTO thing_definitions(type_key, name)
                VALUES($type_key, $name)
                RETURNING definition_id;
                """;
            command.Parameters.AddWithValue("$type_key", typeKey.Trim());
            command.Parameters.AddWithValue("$name", name.Trim());
            definitionId = Convert.ToInt64(command.ExecuteScalar());
        }
        WriteObjectReference(definitionId, normalizedAsset);
        return new ThingDefinition(definitionId, typeKey.Trim(), name.Trim(), normalizedAsset);
    }

    public ThingDefinition UpdateThingDefinition(ThingDefinition record)
    {
        Ensure.NotNull(record);
        Ensure.NotNullOrWhiteSpace(record.TypeKey);
        Ensure.NotNullOrWhiteSpace(record.Name);
        var normalizedAsset = NormalizeAsset(record.TypeKey, record.Asset);
        using var transaction = _connection.BeginTransaction();
        using (var command = _connection.CreateCommand())
        {
            command.CommandText = """
                UPDATE thing_definitions SET name = $name
                WHERE definition_id = $definition_id AND type_key = $type_key;
                """;
            command.Parameters.AddWithValue("$name", record.Name.Trim());
            command.Parameters.AddWithValue("$definition_id", record.DefinitionId);
            command.Parameters.AddWithValue("$type_key", record.TypeKey);
            if (command.ExecuteNonQuery() != 1)
            {
                Ensure.ThrowInvalid($"Thing definition {record.DefinitionId} of type '{record.TypeKey}' does not exist.");
            }
        }
        WriteObjectReference(record.DefinitionId, normalizedAsset);
        transaction.Commit();
        return record with
        {
            Name = record.Name.Trim(),
            Asset = normalizedAsset
        };
    }

    private static string? NormalizeAsset(string typeKey, string? asset)
    {
        var isObject = string.Equals(typeKey, ObjectTypeKey, StringComparison.Ordinal);
        if (isObject && string.IsNullOrWhiteSpace(asset))
        {
            throw Ensure.CreateInvalid("An object definition needs an asset file.", nameof(asset));
        }
        if (!isObject && !string.IsNullOrWhiteSpace(asset))
        {
            throw Ensure.CreateInvalid($"Thing type '{typeKey}' does not take an asset file.", nameof(asset));
        }
        return isObject ? asset!.Trim() : null;
    }

    private void WriteObjectReference(long definitionId, string? asset)
    {
        using var command = _connection.CreateCommand();
        if (asset is null)
        {
            command.CommandText = "DELETE FROM object_references WHERE definition_id = $definition_id;";
        }
        else
        {
            command.CommandText = """
                INSERT INTO object_references(definition_id, asset) VALUES($definition_id, $asset)
                ON CONFLICT(definition_id) DO UPDATE SET asset = excluded.asset;
                """;
            command.Parameters.AddWithValue("$asset", asset);
        }
        command.Parameters.AddWithValue("$definition_id", definitionId);
        command.ExecuteNonQuery();
    }

    public void DeleteThingDefinition(long definitionId)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "DELETE FROM thing_definitions WHERE definition_id = $definition_id;";
        command.Parameters.AddWithValue("$definition_id", definitionId);
        if (command.ExecuteNonQuery() != 1)
        {
            Ensure.ThrowInvalid($"Thing definition {definitionId} does not exist.");
        }
    }

    public PlacedThing CreatePositionThing(NewThing input)
    {
        Ensure.NotNull(input);
        ValidateTransform(input.X, input.Y, input.Rotation);
        using var transaction = _connection.BeginTransaction();
        var thing = InsertPositionThing(input, RequireThingDefinition(input.DefinitionId));
        if (!input.Generated)
        {
            MarkZonesAt(input.X);
        }

        transaction.Commit();
        return thing;
    }

    /// <summary>Places what a generator made, all of it in one transaction. A world has hundreds of things, and each transaction waits for the disk.</summary>
    internal ImmutableArray<PlacedThing> CreateGeneratedThings(IEnumerable<GeneratedThing> things)
    {
        using var transaction = _connection.BeginTransaction();
        var placed = InsertGeneratedThings(things);
        transaction.Commit();
        return placed;
    }

    /// <summary>What a reroll of a zone's enemies writes: these things for those in the zone that <paramref name="isReplaced"/> names.</summary>
    internal void ReplaceThings(int zone, Func<PlacedThing, bool> isReplaced, IEnumerable<GeneratedThing> things)
    {
        using var transaction = _connection.BeginTransaction();
        ReplaceThingsOf(zone, isReplaced, things);
        transaction.Commit();
    }

    /// <summary>The things that stand in the columns of a zone.</summary>
    public IReadOnlyList<PlacedThing> LoadThingsOf(int zone)
    {
        var (_, first, last, _) = RequireZone(zone);
        var columnOf = ReadColumns();
        return [.. LoadPositionThings().Where(thing => columnOf(thing.X) >= first && columnOf(thing.X) <= last)];
    }

    private void ReplaceThingsOf(int zone, Func<PlacedThing, bool> isReplaced, IEnumerable<GeneratedThing> things)
    {
        var replaced = LoadThingsOf(zone).Where(isReplaced).ToArray();
        // The new ones come before the old ones go, because SQLite would give them the same numbers again, and a saved game knows a save point by its number.
        InsertGeneratedThings(things);
        foreach (var thing in replaced)
        {
            DeleteThing(thing.ThingId);
        }
    }

    /// <summary>The first definition of a kind of thing serves for all of them, whatever somebody has named it.</summary>
    private ImmutableArray<PlacedThing> InsertGeneratedThings(IEnumerable<GeneratedThing> things)
    {
        var definitions = LoadThingDefinitions().OrderBy(definition => definition.DefinitionId).ToList();
        return [.. things.Select(Insert)];

        PlacedThing Insert(GeneratedThing thing)
        {
            var definition = definitions.Find(item => item.TypeKey == thing.TypeKey && item.Asset == thing.Asset);
            if (definition is null)
            {
                var name = thing.Asset is null ? ThingTypes.Require(thing.TypeKey).DisplayName : Path.GetFileNameWithoutExtension(thing.Asset);
                definition = InsertThingDefinition(thing.TypeKey, name, thing.Asset);
                definitions.Add(definition);
            }

            return InsertPositionThing(new(definition.DefinitionId, null, true, thing.Position.X, thing.Position.Y, Generated: true), definition);
        }
    }

    private PlacedThing InsertPositionThing(NewThing input, ThingDefinition definition)
    {
        long thingId;
        using (var thing = _connection.CreateCommand())
        {
            thing.CommandText = """
                INSERT INTO things(definition_id, name, enabled, generated)
                VALUES($definition_id, $name, $enabled, $generated)
                RETURNING thing_id;
                """;
            thing.Parameters.AddWithValue("$definition_id", input.DefinitionId);
            thing.Parameters.AddWithValue("$name", (object?)NormalizeOptionalName(input.Name) ?? DBNull.Value);
            thing.Parameters.AddWithValue("$enabled", input.Enabled ? 1 : 0);
            thing.Parameters.AddWithValue("$generated", input.Generated ? 1 : 0);
            thingId = Convert.ToInt64(thing.ExecuteScalar());
        }
        using (var transform = _connection.CreateCommand())
        {
            transform.CommandText = "INSERT INTO transforms(thing_id, x, y, rotation) VALUES($id, $x, $y, $rotation);";
            transform.Parameters.AddWithValue("$id", thingId);
            transform.Parameters.AddWithValue("$x", input.X);
            transform.Parameters.AddWithValue("$y", input.Y);
            transform.Parameters.AddWithValue("$rotation", input.Rotation);
            transform.ExecuteNonQuery();
        }
        return new PlacedThing(
            thingId,
            definition.DefinitionId,
            definition.TypeKey,
            definition.Name,
            NormalizeOptionalName(input.Name),
            input.Enabled,
            input.X,
            input.Y,
            input.Rotation,
            definition.Asset,
            input.Generated);
    }

    /// <summary>Whoever changes a thing makes it their own: it no longer counts as generated.</summary>
    public PlacedThing UpdatePositionThing(PlacedThing record)
    {
        Ensure.NotNull(record);
        ValidateTransform(record.X, record.Y, record.Rotation);
        using var transaction = _connection.BeginTransaction();
        MarkZonesAt(RequirePositionThing(record.ThingId).X, record.X);
        var definition = RequireThingDefinition(record.DefinitionId);
        Ensure.ThrowIf(
            !string.Equals(definition.TypeKey, record.TypeKey, StringComparison.Ordinal),
            $"Thing definition {record.DefinitionId} has type '{definition.TypeKey}', not '{record.TypeKey}'.");
        using (var thing = _connection.CreateCommand())
        {
            thing.CommandText = "UPDATE things SET name = $name, enabled = $enabled, generated = 0 WHERE thing_id = $thing_id AND definition_id = $definition_id;";
            thing.Parameters.AddWithValue("$name", (object?)NormalizeOptionalName(record.Name) ?? DBNull.Value);
            thing.Parameters.AddWithValue("$enabled", record.Enabled ? 1 : 0);
            thing.Parameters.AddWithValue("$thing_id", record.ThingId);
            thing.Parameters.AddWithValue("$definition_id", record.DefinitionId);
            if (thing.ExecuteNonQuery() != 1)
            {
                Ensure.ThrowInvalid($"Thing {record.ThingId} does not exist.");
            }
        }
        using (var transform = _connection.CreateCommand())
        {
            transform.CommandText = "UPDATE transforms SET x = $x, y = $y, rotation = $rotation WHERE thing_id = $thing_id;";
            transform.Parameters.AddWithValue("$x", record.X);
            transform.Parameters.AddWithValue("$y", record.Y);
            transform.Parameters.AddWithValue("$rotation", record.Rotation);
            transform.Parameters.AddWithValue("$thing_id", record.ThingId);
            if (transform.ExecuteNonQuery() != 1)
            {
                Ensure.ThrowInvalid($"Thing {record.ThingId} is missing transforms.");
            }
        }
        transaction.Commit();
        return record with
        {
            DefinitionName = definition.Name,
            Name = NormalizeOptionalName(record.Name),
            Asset = definition.Asset,
            Generated = false
        };
    }

    public PlacedThing DeletePositionThing(long thingId)
    {
        using var transaction = _connection.BeginTransaction();
        var record = RequirePositionThing(thingId);
        DeleteThing(thingId);
        MarkZonesAt(record.X);
        transaction.Commit();
        return record;
    }

    private void DeleteThing(long thingId)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "DELETE FROM things WHERE thing_id = $thing_id;";
        command.Parameters.AddWithValue("$thing_id", thingId);
        command.ExecuteNonQuery();
    }

    /// <summary>Takes back a deletion. The thing is again what it was, generated or not. Its zone stays marked.</summary>
    public void RestorePositionThing(PlacedThing record)
    {
        Ensure.NotNull(record);
        ValidateTransform(record.X, record.Y, record.Rotation);
        using var transaction = _connection.BeginTransaction();
        RequireThingDefinition(record.DefinitionId);
        using (var thing = _connection.CreateCommand())
        {
            thing.CommandText = "INSERT INTO things(thing_id, definition_id, name, enabled, generated) VALUES($thing_id, $definition_id, $name, $enabled, $generated);";
            thing.Parameters.AddWithValue("$thing_id", record.ThingId);
            thing.Parameters.AddWithValue("$definition_id", record.DefinitionId);
            thing.Parameters.AddWithValue("$name", (object?)NormalizeOptionalName(record.Name) ?? DBNull.Value);
            thing.Parameters.AddWithValue("$enabled", record.Enabled ? 1 : 0);
            thing.Parameters.AddWithValue("$generated", record.Generated ? 1 : 0);
            thing.ExecuteNonQuery();
        }
        using (var transform = _connection.CreateCommand())
        {
            transform.CommandText = "INSERT INTO transforms(thing_id, x, y, rotation) VALUES($thing_id, $x, $y, $rotation);";
            transform.Parameters.AddWithValue("$thing_id", record.ThingId);
            transform.Parameters.AddWithValue("$x", record.X);
            transform.Parameters.AddWithValue("$y", record.Y);
            transform.Parameters.AddWithValue("$rotation", record.Rotation);
            transform.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private PlacedThing RequirePositionThing(long thingId) =>
        LoadPositionThings().SingleOrDefault(item => item.ThingId == thingId) ??
        throw new InvalidOperationException($"Position thing {thingId} does not exist.");

    private ThingDefinition RequireThingDefinition(long definitionId) =>
        LoadThingDefinitions().SingleOrDefault(item => item.DefinitionId == definitionId) ??
        throw new InvalidOperationException($"Thing definition {definitionId} does not exist.");

    private static void ValidateTransform(float x, float y, float rotation)
    {
        Ensure.Finite(x);
        Ensure.Finite(y);
        Ensure.Finite(rotation);
    }

    private static string? NormalizeOptionalName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? null : name.Trim();

    private static void RequireThingPiece(SqliteDataReader reader, int ordinal, long thingId, string table, string typeKey) =>
        Ensure.ThrowIf(
            reader.IsDBNull(ordinal),
            $"Thing {thingId} of type '{typeKey}' is missing required piece '{table}'.");
}
