using App2d.Core;
using App2d.Core.Hosting;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.EditorUi;
using App2d.Views.Hero;
using App2d.Views.Hud;
using ImGuiNET;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Editor;

/// <summary>Shared ImGui host for the map palette, thing inspector and debug panel. The editor owns all editing commands.</summary>
internal sealed class ToolUi(TextureCache2D textures, DebugPanel debug, GameControls controls, WorldTab worldTab) : IGameToolUi2D
{
    private TileEditor editor = null!;
    private EquipmentScreen? _paperDoll;
    private Control? _surface;
    private WinFormsImGuiPlatform? _platform;
    private ImGuiHost? _gui;
    private bool _shortcutCaptured;
    private readonly Dictionary<string, nint> _textureIds = [];
    private readonly List<Microsoft.Xna.Framework.Graphics.Texture2D> _previews = [];
    private GraphicsDevice? _device;
    public bool IsPaperDollOpen => _paperDoll?.IsOpen == true;
    public bool PauseMenuOpen { get; set; }
    public void UpdateEquipment(GamepadState2D pad, double now)
    {
        if (editor.IsActive || _paperDoll is null) return;
        if (pad.WasPressed(GamepadButton2D.View)) _paperDoll.Toggle(usingGamepad: true);
        else if (_paperDoll.IsOpen) _paperDoll.UpdateGamepad(pad, now);
    }

    public DebugPanelUi DebugPanel { get; } = new(debug);
    public ResourceBrowserUi ResourceBrowser { get; } = new();
    public WorldTab WorldTab => worldTab;
    /// <summary>How much of the right side of the screen the map editor covered last, in pixels.</summary>
    public float SidebarWidth { get; private set; }
    public bool CaptureMouse => !PauseMenuOpen && (IsPaperDollOpen || _gui?.WantCaptureMouse == true || (editor.IsActive && editor.IsPointerOverUi));
    public bool CaptureKeyboard => !PauseMenuOpen && (IsPaperDollOpen || _shortcutCaptured || _gui?.WantCaptureKeyboard == true);
    public ImGuiHost Gui => _gui ?? throw new InvalidOperationException("The map UI has not begun a frame.");
    /// <summary>Points the map editor and the equipment screen at the level now being played.</summary>
    public void Show(TileEditor levelEditor, Wardrobe wardrobe)
    {
        _paperDoll?.ReleaseDevice(_gui);
        editor = levelEditor;
        _paperDoll = new(wardrobe, controls);
    }

    public void Attach(Control surface)
    {
        _surface = surface;
        _platform = new(surface);
    }

    public void BeginFrame(GraphicsDevice device, FrameTime time)
    {
        _device = device;
        _gui ??= new(device, _platform ??= new(_surface ?? throw new InvalidOperationException("Attach the map UI first.")));
        _gui.Begin(time.DeltaSeconds);
        _shortcutCaptured = false;
        editor.IsPointerOverUi = false;
        if (!editor.IsActive || editor.Mode != EditorMode.World)
        {
            worldTab.Close(_gui);
        }

        if (PauseMenuOpen) return;
        if (ImGui.IsKeyPressed(DebugPanelUi.ToggleKey, false))
        {
            DebugPanel.IsOpen = !DebugPanel.IsOpen;
            _shortcutCaptured = true;
        }
        if (ImGui.IsKeyPressed(ResourceBrowserUi.ToggleKey, false))
        {
            ResourceBrowser.IsOpen = !ResourceBrowser.IsOpen;
            _shortcutCaptured = true;
        }

        DebugPanel.Draw();
        ResourceBrowser.Draw();
        _shortcutCaptured |= _paperDoll?.Draw(device, Gui, time, canOpen: !editor.IsActive) ?? false;
        if (IsPaperDollOpen || !editor.IsActive)
        {
            return;
        }

        SidebarWidth = Ui.Sidebar("Map editor", () =>
        {
            Ui.Header("Map editor");
            Ui.Button(editor.MapLabel + " [next map]", () => editor.CycleMap(1));
            Ui.Row(
                () => Ui.Button("Tiles", () => editor.SelectMode(EditorMode.Tiles), !editor.IsLocked),
                () => Ui.Button("Things", () => editor.SelectMode(EditorMode.Things), !editor.IsLocked),
#if DEBUG
                () => Ui.Button("World", () => editor.SelectMode(EditorMode.World), !editor.IsLocked),
#endif
                () => Ui.Button("Play [F1]", editor.RequestToggle, !editor.IsLocked));
            ImGui.Separator();
            if (editor.Mode == EditorMode.Tiles)
            {
                TileMenu.Draw(editor, textures, TextureId);
            }
            else if (editor.Mode == EditorMode.World)
            {
                worldTab.Draw(_device!, Gui);
            }
            else
            {
                editor.InspectorView.Draw();
            }
        }, width: editor.Mode == EditorMode.World ? 900 : 360);
        var io = ImGui.GetIO();
        var pointer = io.MousePos;
        var sidebar = new ScreenRectangle2D(io.DisplaySize.X - SidebarWidth, 0f, io.DisplaySize.X, io.DisplaySize.Y);
        editor.IsPointerOverUi = _gui.WantCaptureMouse || sidebar.Contains(pointer.X, pointer.Y);
        if (ImGui.IsKeyPressed(ImGuiKey.F1, false))
        {
            editor.RequestToggle();
            _shortcutCaptured = true;
        }
        if (!io.WantTextInput && io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Z))
        {
            _shortcutCaptured = true;
            if (editor.Mode == EditorMode.Tiles)
            {
                editor.UndoTiles();
            }
            else if (editor.Mode == EditorMode.Things)
            {
                editor.UndoThingEdit();
            }
        }
    }
    private nint TextureId(string path)
    {
        if (!_textureIds.TryGetValue(path, out var id))
        {
            var source = textures.Load(path);
            var preview = new Microsoft.Xna.Framework.Graphics.Texture2D(_device!, source.Width, source.Height);
            preview.SetData(source.CopyPixels());
            _previews.Add(preview);
            _textureIds[path] = id = Gui.Register(preview);
        }
        return id;
    }
    public void Render() => _gui?.Render();
    public void ReleaseDevice()
    {
        _paperDoll?.ReleaseDevice(_gui);
        worldTab.Close(_gui);
        _gui?.Dispose();
        _gui = null;
        _platform?.Dispose();
        _platform = null;
        _textureIds.Clear();
        foreach (var preview in _previews)
        {
            preview.Dispose();
        }

        _previews.Clear();
        _device = null;
    }
    public void Dispose() => ReleaseDevice();
}
