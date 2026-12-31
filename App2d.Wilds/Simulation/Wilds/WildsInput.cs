using App2d.Core.Input;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Simulation.Wilds;

/// <summary>One tick of held wilds-specific actions (rock lifting, herd rallying, rockfall).</summary>
public readonly record struct WildsCommand(
    bool GravityHeld = false,
    bool RallyHeld = false,
    bool RockfallHeld = false);

/// <summary>Action IDs, defaults, and profile for games that include Wilds mechanics.</summary>
public static class WildsControls
{
    public const string Gravity = "Gravity";
    public const string Rally = "Rally";
    public const string Rockfall = "Rockfall";

    public static ImmutableArray<ActionDefinition<string>> ExtraActions { get; } =
    [
        new(Gravity, "Lift rock (wilds)", new(GamepadButton2D.RightThumb, Keys.B)),
        new(Rally, "Call herd (wilds)", new(GamepadButton2D.LeftThumb, Keys.H)),
        new(Rockfall, "Rockfall (wilds)", new(GamepadButton2D.None, Keys.T))
    ];

    public static ImmutableArray<ActionDefinition<string>> Actions { get; } =
        [.. GameControls.Actions, .. ExtraActions];

    public static ControlProfile Profile { get; } = new(
        "wilds",
        Actions,
        [new ControlTab("Controls", "EQUIPPED", Actions, GameControls.EquippedDetail, GameControls.DefaultFooterTip)]);
}

/// <summary>Captures held wilds actions from input devices. A tap inside one tick counts as a one-tick hold.</summary>
public sealed class WildsInput(GameControls controls)
{
    private readonly GameControls _controls = Ensure.RequireNotNull(controls);
    private bool _gravityHeld, _rallyHeld, _rockfallHeld;

    public WildsCommand Capture(InputState input, GamepadButton2D blocked = GamepadButton2D.None)
    {
        Ensure.NotNull(input);
        if (input.IsSuppressed)
        {
            Reset();
            return default;
        }

        return new(
            Read(WildsControls.Gravity, ref _gravityHeld, input, blocked),
            Read(WildsControls.Rally, ref _rallyHeld, input, blocked),
            Read(WildsControls.Rockfall, ref _rockfallHeld, input, blocked));
    }

    public void Reset() => _gravityHeld = _rallyHeld = _rockfallHeld = false;

    private bool Read(string action, ref bool wasHeld, InputState input, GamepadButton2D blocked)
    {
        var (held, pressed) = _controls[action].Read(input, blocked: blocked);
        var active = held || (pressed && !wasHeld);
        wasHeld = held;
        return active;
    }
}
