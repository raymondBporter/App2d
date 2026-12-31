using App2d.Core.Hosting;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.EditorUi;
using App2d.Views.Hero;
using App2d.Views.Hud;
using ImGuiNET;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Editor;

/// <summary>ImGui host extending <see cref="GameToolUi"/> with the map editor sidebar, thing inspector, and world tab.</summary>
public sealed class ToolUi(TextureCache2D textures, DebugPanel debug, GameControls controls, WorldTab worldTab)
    : GameToolUi(debug, controls)
{
    private TileEditor _editor = null!;
    private readonly Dictionary<string, nint> _textureIds = [];
    private readonly List<Microsoft.Xna.Framework.Graphics.Texture2D> _previews = [];

    public WorldTab WorldTab => worldTab;
    /// <summary>How much of the right side of the screen the map editor covered last, in pixels.</summary>
    public float SidebarWidth { get; private set; }

    protected override bool CanOpenEquipment => !_editor.IsActive;
    protected override bool ExtraCapturesMouse => _editor.IsActive && _editor.IsPointerOverUi;

    /// <summary>Points the map editor and the equipment screen at the level now being played.</summary>
    public void Show(TileEditor levelEditor, Wardrobe wardrobe)
    {
        _editor = levelEditor;
        ShowWardrobe(wardrobe);
    }

    protected override void OnBeforeDraw(GraphicsDevice device, ImGuiHost gui)
    {
        _editor.IsPointerOverUi = false;
        if (!_editor.IsActive || _editor.Mode != EditorMode.World)
        {
            worldTab.Close(gui);
        }
    }

    protected override bool OnDrawExtraUi(GraphicsDevice device, ImGuiHost gui)
    {
        if (!_editor.IsActive) return false;

        SidebarWidth = Ui.Sidebar("Map editor", () =>
        {
            Ui.Header("Map editor");
            Ui.Button(_editor.MapLabel + " [next map]", () => _editor.CycleMap(1));
            Ui.Row(
                () => Ui.Button("Tiles", () => _editor.SelectMode(EditorMode.Tiles), !_editor.IsLocked),
                () => Ui.Button("Things", () => _editor.SelectMode(EditorMode.Things), !_editor.IsLocked),
#if DEBUG
                () => Ui.Button("World", () => _editor.SelectMode(EditorMode.World), !_editor.IsLocked),
#endif
                () => Ui.Button("Play [F1]", _editor.RequestToggle, !_editor.IsLocked));
            ImGui.Separator();
            if (_editor.Mode == EditorMode.Tiles)
            {
                TileMenu.Draw(_editor, textures, TextureId);
            }
            else if (_editor.Mode == EditorMode.World)
            {
                worldTab.Draw(device, gui);
            }
            else
            {
                _editor.InspectorView.Draw();
            }
        }, width: _editor.Mode == EditorMode.World ? 900 : 360);

        var io = ImGui.GetIO();
        var pointer = io.MousePos;
        var sidebar = new ScreenRectangle2D(io.DisplaySize.X - SidebarWidth, 0f, io.DisplaySize.X, io.DisplaySize.Y);
        _editor.IsPointerOverUi = gui.WantCaptureMouse || sidebar.Contains(pointer.X, pointer.Y);
        var shortcutCaptured = false;
        if (ImGui.IsKeyPressed(ImGuiKey.F1, false))
        {
            _editor.RequestToggle();
            shortcutCaptured = true;
        }
        if (!io.WantTextInput && io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Z))
        {
            shortcutCaptured = true;
            if (_editor.Mode == EditorMode.Tiles)
            {
                _editor.UndoTiles();
            }
            else if (_editor.Mode == EditorMode.Things)
            {
                _editor.UndoThingEdit();
            }
        }
        return shortcutCaptured;
    }

    protected override void OnReleaseDevice(ImGuiHost? gui)
    {
        worldTab.Close(gui);
        _textureIds.Clear();
        foreach (var preview in _previews)
        {
            preview.Dispose();
        }
        _previews.Clear();
    }

    private nint TextureId(string path)
    {
        if (!_textureIds.TryGetValue(path, out var id))
        {
            var source = textures.Load(path);
            var preview = new Microsoft.Xna.Framework.Graphics.Texture2D(Device!, source.Width, source.Height);
            preview.SetData(source.CopyPixels());
            _previews.Add(preview);
            _textureIds[path] = id = Gui.Register(preview);
        }
        return id;
    }
}
