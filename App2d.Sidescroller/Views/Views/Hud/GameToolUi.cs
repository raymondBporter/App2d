using App2d.Core;
using App2d.Core.Hosting;
using App2d.Core.Input;
using App2d.EditorUi;
using App2d.Views.Hero;
using ImGuiNET;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Views.Hud;

/// <summary>Shared ImGui host for the debug panel, resource browser, and in-game equipment screen.</summary>
public class GameToolUi(DebugPanel debug, GameControls controls) : IGameToolUi2D
{
    private EquipmentScreen? _paperDoll;
    private Control? _surface;
    private WinFormsImGuiPlatform? _platform;
    private ImGuiHost? _gui;
    private bool _shortcutCaptured;
    private GraphicsDevice? _device;

    public bool IsPaperDollOpen => _paperDoll?.IsOpen == true;
    public bool PauseMenuOpen { get; set; }
    public DebugPanelUi DebugPanel { get; } = new(debug);
    public ResourceBrowserUi ResourceBrowser { get; } = new();
    protected GraphicsDevice? Device => _device;
    protected ImGuiHost? GuiOrNull => _gui;
    public ImGuiHost Gui => _gui ?? throw new InvalidOperationException("The tool UI has not begun a frame.");

    protected virtual bool CanOpenEquipment => true;
    protected virtual bool ExtraCapturesMouse => false;
    protected virtual bool ExtraCapturesKeyboard => false;

    public bool CaptureMouse => !PauseMenuOpen && (IsPaperDollOpen || _gui?.WantCaptureMouse == true || ExtraCapturesMouse);
    public bool CaptureKeyboard => !PauseMenuOpen && (IsPaperDollOpen || _shortcutCaptured || _gui?.WantCaptureKeyboard == true || ExtraCapturesKeyboard);

    public void ShowWardrobe(Wardrobe wardrobe)
    {
        _paperDoll?.ReleaseDevice(_gui);
        _paperDoll = new(wardrobe, controls);
    }

    public void UpdateEquipment(GamepadState2D pad, double now)
    {
        if (!CanOpenEquipment || _paperDoll is null) return;
        if (pad.WasPressed(GamepadButton2D.View)) _paperDoll.Toggle(usingGamepad: true);
        else if (_paperDoll.IsOpen) _paperDoll.UpdateGamepad(pad, now);
    }

    public void Attach(Control surface)
    {
        _surface = surface;
        _platform = new(surface);
    }

    public void BeginFrame(GraphicsDevice device, FrameTime time)
    {
        _device = device;
        _gui ??= new(device, _platform ??= new(_surface ?? throw new InvalidOperationException("Attach the tool UI first.")));
        _gui.Begin(time.DeltaSeconds);
        _shortcutCaptured = false;
        OnBeforeDraw(device, _gui);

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
        _shortcutCaptured |= _paperDoll?.Draw(device, Gui, time, canOpen: CanOpenEquipment) ?? false;
        if (IsPaperDollOpen) return;

        if (OnDrawExtraUi(device, Gui))
            _shortcutCaptured = true;
    }

    protected virtual void OnBeforeDraw(GraphicsDevice device, ImGuiHost gui) { }
    protected virtual bool OnDrawExtraUi(GraphicsDevice device, ImGuiHost gui) => false;
    protected virtual void OnReleaseDevice(ImGuiHost? gui) { }

    public void Render() => _gui?.Render();

    public void ReleaseDevice()
    {
        _paperDoll?.ReleaseDevice(_gui);
        OnReleaseDevice(_gui);
        _gui?.Dispose();
        _gui = null;
        _platform?.Dispose();
        _platform = null;
        _device = null;
    }

    public void Dispose() => ReleaseDevice();
}
