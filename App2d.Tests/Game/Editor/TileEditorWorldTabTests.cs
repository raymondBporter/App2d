using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Core.Tiles;

namespace App2d.Tests.Game.Editor;

/// <summary>What keeps the editor from writing old tiles while the World tab changes the files of a world, and after that.</summary>
public sealed class TileEditorWorldTabTests : IDisposable
{
    private static readonly Vector2f Spot = new(144f, 144f);

    private readonly string _root = Directory.CreateTempSubdirectory("app2d-world-tab-editor-").FullName;
    private readonly string _path;
    private readonly EditableTileMap2D _map = new(16, 16, 32f, 4);
    private readonly Camera2D _camera = new() { Position = Spot };
    private readonly InputState _input = new();
    private readonly TileEditor _editor;

    public TileEditorWorldTabTests()
    {
        _path = Path.Combine(_root, "map.db");
        using (var database = LevelDatabase.Open(_path))
        {
            database.Save(_map, 0);
        }

        _editor = CreateEditor();
        _input.Mouse.SetClientPosition(_camera.WorldToDevice(Spot));
        Tap(Keys.F1);
        Assert.True(_editor.IsActive);
    }

    [Fact]
    public void GoingToTheWorldTabSavesAStrokeAndNothingIsEditedThere()
    {
        _input.SetMouseButton(MouseButtons.Left, true);
        _editor.Update(_input);
        _input.EndFrame();
        Assert.False(SavedTile().Kind.IsSolid());

        _editor.SelectMode(EditorMode.World);
        Assert.True(SavedTile().Kind.IsSolid());

        // The button is still held, and then the other one erases, or would.
        _editor.Update(_input);
        _input.SetMouseButton(MouseButtons.Left, false);
        _input.SetMouseButton(MouseButtons.Right, true);
        _editor.Update(_input);
        _input.SetMouseButton(MouseButtons.Right, false);
        _input.SetKey(Keys.ControlKey, true);
        Tap(Keys.Z);
        Assert.True(_map.IsSolid(4, 4));
        Assert.True(SavedTile().Kind.IsSolid());
    }

    [Fact]
    public void ALockedEditorCanNeitherBeLeftNorTurnedToAnotherTab()
    {
        _editor.SelectMode(EditorMode.World);
        _editor.IsLocked = true;
        Tap(Keys.F1);
        _editor.RequestToggle();
        _editor.Update(_input);
        _editor.SelectMode(EditorMode.Tiles);
        Assert.Equal((true, EditorMode.World), (_editor.IsActive, _editor.Mode));

        // What was asked for meanwhile does not happen afterwards.
        _editor.IsLocked = false;
        _editor.Update(_input);
        Assert.True(_editor.IsActive);
        Tap(Keys.F1);
        Assert.False(_editor.IsActive);
    }

    [Fact]
    public void TheNextEditorKeepsTheBrushAndTheViewButNothingToUndo()
    {
        _editor.SelectKind(TileKind2D.OneWay);
        _input.SetMouseButton(MouseButtons.Left, true);
        _editor.Update(_input);
        _input.SetMouseButton(MouseButtons.Left, false);
        _editor.Update(_input);
        _input.EndFrame();
        _editor.SelectBrush(TileBrush.BackWall);
        _editor.Dispose();

        using var next = CreateEditor();
        next.TakeOverFrom(_editor, (new(200f, 100f), 2f));
        Assert.Equal((true, EditorMode.Tiles, TileKind2D.OneWay, TileBrush.BackWall), (next.IsActive, next.Mode, next.SelectedKind, next.SelectedBrush));
        next.Update(_input);
        Assert.Equal((new Vector2f(200f, 100f), 2f), (_camera.Position, _camera.Zoom));
        next.UndoTiles();
        Assert.Equal(TileKind2D.OneWay, SavedTile().Kind);
    }

    private TileEditor CreateEditor() => new(_map, () => LevelDatabase.Open(_path), _camera);

    private TileCell2D SavedTile()
    {
        using var database = LevelDatabase.OpenRead(_path);
        return database.Load().GetTile(4, 4);
    }

    private void Tap(Keys key)
    {
        _input.SetKey(key, true);
        _editor.Update(_input);
        _input.EndFrame();
        _input.SetKey(key, false);
    }

    public void Dispose()
    {
        _editor.Dispose();
        SmokeLevel.Delete(_root);
    }
}
