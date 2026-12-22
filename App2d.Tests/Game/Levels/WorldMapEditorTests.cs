using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Simulation.Level;
using Microsoft.Data.Sqlite;
using System.Collections.Immutable;

namespace App2d.Tests.Game.Levels;

public sealed class WorldMapEditorTests
{
    [Fact]
    public void SwitchingCommitsToOldFileAndUndoRemainsLocal()
    {
        var root = Path.Combine(Path.GetTempPath(), "app2d-map-editor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            MapData Create(string id, int identity, float x)
            {
                var path = Path.Combine(root, id + ".db");
                using (var db = LevelDatabase.Open(path))
                {
                    db.Save(new(16, 16, 32, 4, new(x, 0)), 0);
                }

                return WorldFile.LoadMap(path, id, id, "zone", identity);
            }
            var left = Create("left", 0, 0);
            var right = Create("right", 1, 512);
            var camera = new Camera2D { Position = new(128, 128) };
            using var editor = new TileEditor(left.TileMap, () => LevelDatabase.Open(left.DatabasePath), camera);
            editor.ConfigureMaps([left, right]);
            var input = new InputState();
            input.Mouse.SetClientPosition(new(400, 300));
            input.SetKey(Keys.F1, true);
            editor.Update(input);
            input.EndFrame();
            input.SetKey(Keys.F1, false);
            input.SetMouseButton(MouseButtons.Left, true);
            editor.Update(input);
            Assert.True(left.TileMap.IsSolid(4, 4));
            editor.CycleMap(1); // Still holding the mouse: commit the old map before changing files.
            Assert.Equal(1, editor.SelectedMapIndex);
            Assert.Equal(right.TileMap.WorldBounds, editor.MapBounds);
            using (var db = LevelDatabase.OpenRead(left.DatabasePath))
            {
                Assert.True(db.Load().IsSolid(4, 4));
            }

            input.SetMouseButton(MouseButtons.Left, false);
            input.CancelButtons();
            input.EndFrame();
            input.SetMouseButton(MouseButtons.Left, true);
            editor.Update(input);
            Assert.True(right.TileMap.IsSolid(8, 8));
            editor.CycleMap(-1);
            input.SetMouseButton(MouseButtons.Left, false);
            input.CancelButtons();
            input.EndFrame();
            input.SetKey(Keys.ControlKey, true);
            input.SetKey(Keys.Z, true);
            editor.Update(input);
            Assert.False(left.TileMap.IsSolid(4, 4));
            Assert.True(right.TileMap.IsSolid(8, 8));
            using (var db = LevelDatabase.OpenRead(left.DatabasePath))
            {
                Assert.False(db.Load().IsSolid(4, 4));
            }

            using (var db = LevelDatabase.OpenRead(right.DatabasePath))
            {
                Assert.True(db.Load().IsSolid(8, 8));
            }
        }
        finally
        {
            foreach (var path in Directory.EnumerateFiles(root, "*.db"))
            {
                foreach (var mode in new[] { SqliteOpenMode.ReadOnly, SqliteOpenMode.ReadWriteCreate })
                {
                    using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode }.ToString());
                    SqliteConnection.ClearPool(connection);
                }
            }

            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void PlacingMovingAndUndoingATreeReachesTheRunningLevel()
    {
        var root = Path.Combine(Path.GetTempPath(), "app2d-map-editor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "map.db");
        try
        {
            using (var db = LevelDatabase.Open(path))
            {
                db.Save(new(16, 16, 32, 4, new(0, 0)), 0);
            }

            var map = WorldFile.LoadMap(path, "map", "Map", "zone", 0);
            var camera = new Camera2D { Position = new(128, 128) };
            using var editor = new TileEditor(map.TileMap, () => LevelDatabase.Open(map.DatabasePath), camera);
            editor.ConfigureMaps([map]);
            ImmutableArray<GiantTree> trees = [];
            editor.PlacementsChanged += (_, changed) => trees = changed;
            var input = new InputState();
            input.Mouse.SetClientPosition(new(400, 300));
            input.SetKey(Keys.F1, true);
            editor.Update(input);
            input.EndFrame();
            input.SetKey(Keys.F1, false);
            editor.SelectMode(EditorMode.Things);

            editor.ApplyPositionDefinition(null, ThingTypes.GiantTree.TypeKey, new() { Name = "Oak" });
            editor.BeginThingPlacement();
            input.SetMouseButton(MouseButtons.Left, true);
            editor.Update(input);
            input.SetMouseButton(MouseButtons.Left, false);
            input.EndFrame();
            var placed = trees;
            Assert.Single(placed);
            Assert.Equal(new Vector2f(128, 128), placed[0].Root);

            // Press on the root, drag it two tiles right, release.
            input.SetMouseButton(MouseButtons.Left, true);
            editor.Update(input);
            input.EndFrame();
            input.Mouse.SetClientPosition(new(464, 300));
            editor.Update(input);
            input.SetMouseButton(MouseButtons.Left, false);
            editor.Update(input);
            input.EndFrame();
            var moved = new Vector2f(192, 128);
            var treesAfterMove = trees;
            Assert.Equal(moved, treesAfterMove[0].Root);

            // The saved map grows the same tree, and it is not handed to the world as a position thing.
            var saved = WorldFile.LoadMap(path, "map", "Map", "zone", 0);
            using (var level = new LevelData([saved], []) { Root = root })
            {
                var setup = LevelFiles.CreateSetup(level, null);
                Assert.Equal([.. treesAfterMove[0].Branches], [.. Assert.Single(setup.GiantTrees).Branches]);
                Assert.Empty(setup.Things);
            }

            editor.UndoThingEdit();
            Assert.Equal(new Vector2f(128, 128), Assert.Single(trees).Root);
            editor.UndoThingEdit();
            var treesAfterUndo = trees;
            Assert.Empty(treesAfterUndo);
        }
        finally
        {
            foreach (var mode in new[] { SqliteOpenMode.ReadOnly, SqliteOpenMode.ReadWriteCreate })
            {
                using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode }.ToString());
                SqliteConnection.ClearPool(connection);
            }

            Directory.Delete(root, true);
        }
    }

    /// <summary>Four zones of four columns, and what is changed in them by hand.</summary>
    private static readonly GeneratedZone[] FourZones = [new(0, 0, 3, false), new(1, 4, 7, false), new(2, 8, 11, false), new(3, 12, 15, false)];

    [Fact]
    public void AStrokeAcrossABorderMarksBothZones()
    {
        var root = Directory.CreateTempSubdirectory("app2d-map-editor-").FullName;
        try
        {
            var map = CreateZones(root);
            using var editor = Edit(map, out var input);
            // From column 8 to column 7, with the camera on the corner of tile 8, 8.
            input.SetMouseButton(MouseButtons.Left, true);
            editor.Update(input);
            input.EndFrame();
            input.Mouse.SetClientPosition(new(380, 300));
            editor.Update(input);
            input.EndFrame();
            Assert.Equal(FourZones, ReadZones(map));
            input.SetMouseButton(MouseButtons.Left, false);
            editor.Update(input);
            Assert.True(map.TileMap.IsSolid(7, 8) && map.TileMap.IsSolid(8, 8));
            Assert.Equal([false, true, true, false], Marks(map));

            // The zones were changed, even if they look now as they did before.
            editor.UndoTiles();
            Assert.False(map.TileMap.IsSolid(7, 8) || map.TileMap.IsSolid(8, 8));
            Assert.Equal([false, true, true, false], Marks(map));
        }
        finally
        {
            SmokeLevel.Delete(root);
        }
    }

    [Fact]
    public void PlacingMovingAndDeletingMarkTheRightZones()
    {
        var root = Directory.CreateTempSubdirectory("app2d-map-editor-").FullName;
        try
        {
            var map = CreateZones(root);
            PlacedThing first, second;
            using (var database = LevelDatabase.Open(map.DatabasePath))
            {
                // What the generator places changes no zone. The second one is right on the border before column 12.
                var definition = database.CreateThingDefinition("save-point", "Save point");
                first = database.CreatePositionThing(new(definition.DefinitionId, null, true, 256f, 256f, Generated: true));
                second = database.CreatePositionThing(new(definition.DefinitionId, null, true, 384f, 32f, Generated: true));
                Assert.Equal([false, false, false, false], Marks(map));
            }

            using var editor = Edit(map, out var input);
            editor.SelectMode(EditorMode.Things);

            // Dragged three columns to the left, from zone 2 into zone 1.
            Drag(new(400, 300), new(304, 300));
            Assert.Equal([false, true, true, false], Marks(map));
            Assert.Equal([first with { X = 160f, Generated = false }, second], editor.PositionThings);
            editor.UndoThingEdit();
            Assert.Equal([first with { Generated = false }, second], editor.PositionThings);
            Assert.Equal([false, true, true, false], Marks(map));

            // Deleted, and brought back as the generator had placed it.
            Clear();
            Drag(new(528, 524), new(528, 524));
            editor.DeleteSelectedThing();
            Assert.Equal([false, false, false, true], Marks(map));
            editor.UndoThingEdit();
            Assert.Equal([first with { Generated = false }, second], editor.PositionThings);
            Assert.Equal([false, false, false, true], Marks(map));

            // Placed on the border before column 4.
            Clear();
            editor.SelectDefinition(first.DefinitionId);
            editor.BeginThingPlacement();
            Drag(new(272, 300), new(272, 300));
            var placed = Assert.Single(editor.PositionThings, thing => thing.X == 128f);
            Assert.False(placed.Generated);
            Assert.Equal([false, true, false, false], Marks(map));

            // The right edge of the world belongs to the last zone. What is outside the world belongs to none.
            using (var database = LevelDatabase.Open(map.DatabasePath))
            {
                Clear();
                placed = database.UpdatePositionThing(placed with { X = 512f });
                Assert.Equal([false, true, false, true], Marks(map));
                Clear();
                placed = database.UpdatePositionThing(placed with { X = 513f });
                Assert.Equal([false, false, false, true], Marks(map));
                Clear();
                database.UpdatePositionThing(placed with { X = -1f });
                Assert.Equal([false, false, false, false], Marks(map));
            }

            void Drag(Vector2f from, Vector2f to)
            {
                input.Mouse.SetClientPosition(from);
                input.SetMouseButton(MouseButtons.Left, true);
                editor.Update(input);
                input.EndFrame();
                input.Mouse.SetClientPosition(to);
                editor.Update(input);
                input.SetMouseButton(MouseButtons.Left, false);
                editor.Update(input);
                input.EndFrame();
            }

            void Clear()
            {
                using var database = LevelDatabase.Open(map.DatabasePath);
                database.WriteGeneratedZones(FourZones);
            }
        }
        finally
        {
            SmokeLevel.Delete(root);
        }
    }

    private static MapData CreateZones(string root)
    {
        var path = Path.Combine(root, "map.db");
        using (var database = LevelDatabase.Open(path))
        {
            database.Save(new(16, 16, 32, 4, new(0, 0)), 0);
            database.WriteGeneratedZones(FourZones);
        }

        return WorldFile.LoadMap(path, "map", "Map", "zone", 0);
    }

    /// <summary>An open editor with the mouse in the middle of its view, which is the middle of the map.</summary>
    private static TileEditor Edit(MapData map, out InputState input)
    {
        var editor = new TileEditor(map.TileMap, () => LevelDatabase.Open(map.DatabasePath), new Camera2D { Position = new(256, 256) });
        editor.ConfigureMaps([map]);
        input = new();
        input.Mouse.SetClientPosition(new(400, 300));
        input.SetKey(Keys.F1, true);
        editor.Update(input);
        input.EndFrame();
        input.SetKey(Keys.F1, false);
        return editor;
    }

    private static IReadOnlyList<GeneratedZone> ReadZones(MapData map)
    {
        using var database = LevelDatabase.OpenRead(map.DatabasePath);
        return database.LoadGeneratedZones();
    }

    private static bool[] Marks(MapData map) => [.. ReadZones(map).Select(zone => zone.ChangedByHand)];
}
