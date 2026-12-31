using App2d.Core.Input;
using App2d.Simulation.Player;
using App2d.Simulation.Wilds;
using static App2d.CrossingControls;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d;

/// <summary>Local panels and save requests never go over the network. Gameplay sends one command per tick.</summary>
public sealed class CrossingPlayerInput(GameControls controls)
{
    private static readonly HashSet<string> KnownActions =
        new(CrossingControls.Actions.Select(static a => a.Action), StringComparer.Ordinal);

    public CrossingWheel Wheel { get; } = new();
    public bool OverlayOpen => Wheel.Open || BagOpen || ShowMap;
    public bool BagOpen { get; private set; }
    public bool ShowMap { get; private set; }
    public bool Inspecting { get; private set; }
    private bool _connected;
    public bool UsingPad { get; private set; }
    public bool SaveRequested { get; private set; }

    public (PlayerCommand Player, WildsCommand Wilds, int Action) Capture(
        InputState input, PlayerInput player, WildsInput wilds)
    {
        SaveRequested = false;
        if (input.IsSuppressed)
        {
            Wheel.Reset();
            player.Reset();
            wilds.Reset();
            return default;
        }

        var pad = input.Gamepad;
        var chosen = Wheel.Update(pad);
        if (pad.IsConnected && !_connected) UsingPad = true;
        _connected = pad.IsConnected;
        if (!pad.IsConnected || input.Keyboard.PressedKey != Keys.None || input.Mouse.WasPressed(MouseButtons.Left) || input.Mouse.WasPressed(MouseButtons.Right))
            UsingPad = false;
        if (Wheel.Open || pad.Pressed != Pad.None || pad.LeftStick.LengthSquared() > .16f) UsingPad = true;
        var command = player.Capture(input, Wheel.Blocked);
        var wildsCommand = wilds.Capture(input, Wheel.Blocked);
        if (string.Equals(chosen, WildsControls.Rockfall, StringComparison.Ordinal))
            return (command, wildsCommand with { RockfallHeld = true }, 0);

        // Local toggles can coincide with a keyboard gameplay action.
        bool Press(string action) => string.Equals(chosen, action, StringComparison.Ordinal) ||
            (chosen is null && controls[action].Read(input, blocked: Wheel.Blocked).Pressed);
        if (Press(Pack)) { BagOpen = !BagOpen; ShowMap = false; }
        if (Press(Map)) { ShowMap = !ShowMap; BagOpen = false; }
        if (Press(Inspect)) Inspecting = !Inspecting;
        SaveRequested = Press(Save);
        foreach (var item in FieldActions)
        {
            if (item.Action is Pack or Map or Inspect or Save) continue;
            if (Press(item.Action)) return (command, wildsCommand, Command(item.Action));
        }
        foreach (var item in Powers)
            if (Press(item.Action)) return (command, wildsCommand, Command(item.Action));
        return (command, wildsCommand, 0);
    }

    // Resolve prompts locally. A host and its guests can use different bindings.
    public string Format(string text)
    {
        string? lastPage = null;
        int start = text.IndexOf('{');
        while (start >= 0)
        {
            int end = text.IndexOf('}', start);
            if (end < 0) break;
            var token = text.Substring(start + 1, end - start - 1);
            if (KnownActions.Contains(token))
            {
                var page = UsingPad && controls[token].Xbox == Pad.None ? CrossingWheel.PageFor(token) : null;
                var hint = page is null ? Hint(token) : page == lastPage ? "" : $"[{page}]";
                lastPage = page;
                text = string.Concat(text.AsSpan(0, start), hint, text.AsSpan(end + 1));
                start = text.IndexOf('{', start + hint.Length);
            }
            else start = text.IndexOf('{', end + 1);
        }
        return text;
    }

    private string Hint(string action)
    {
        if (!UsingPad) return controls.KeyboardHint(action);
        var button = controls[action].Xbox;
        return button != Pad.None ? GameControls.ButtonName(button) : CrossingWheel.PageFor(action) ?? "—";
    }
}
