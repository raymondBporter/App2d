using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Core.Tiles;
using Microsoft.Data.Sqlite;

namespace App2d.Tests.Game.Editor;

public sealed class TileEditorBackWallTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "app2d-back-wall-editor-" + Guid.NewGuid().ToString("N"));

    public TileEditorBackWallTests() => Directory.CreateDirectory(_root);

    [Fact]
    public void TheSwitchPaintsAndErasesOneHalfOfACell()
    {
        var path = Path.Combine(_root, "map.db");
        var map = new EditableTileMap2D(16, 16, 32f, 4, tilesetIds: ["cave", "moss"]);
        using (var database = LevelDatabase.Open(path))
        {
            database.Save(map, 0);
        }

        var camera = new Camera2D { Position = new(144, 144) };
        using var editor = new TileEditor(map, () => LevelDatabase.Open(path), camera);
        var input = new InputState();
        input.Mouse.SetClientPosition(camera.WorldToDevice(new(144, 144)));
        input.SetKey(Keys.F1, true);
        editor.Update(input);
        input.EndFrame();
        input.SetKey(Keys.F1, false);
        editor.SelectTileset(1);

        // A tile, then a wall of the other tileset behind it.
        Click(MouseButtons.Left);
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 1), Cell());
        editor.SelectTileset(0);
        editor.SelectBrush(TileBrush.BackWall);
        Click(MouseButtons.Left);
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 1, 1), Cell());

        // The right button takes away only the selected half.
        editor.SelectBrush(TileBrush.Tile);
        Click(MouseButtons.Right);
        Assert.Equal(new TileCell2D(TileKind2D.Empty, 0, 1), Cell());
        editor.UndoTiles();
        editor.SelectBrush(TileBrush.BackWall);
        Click(MouseButtons.Right);
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 1), Cell());

        TileCell2D Cell()
        {
            using var database = LevelDatabase.OpenRead(path);
            return database.Load().GetTile(4, 4);
        }

        void Click(MouseButtons button)
        {
            input.SetMouseButton(button, true);
            editor.Update(input);
            input.EndFrame();
            input.SetMouseButton(button, false);
            editor.Update(input);
            input.EndFrame();
        }
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_root, recursive: true);
    }
}
