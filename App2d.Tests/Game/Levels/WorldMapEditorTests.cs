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
}
