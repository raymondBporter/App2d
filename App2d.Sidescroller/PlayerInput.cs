using App2d.Core.Input;
using App2d.Core.Validation;
using App2d.Simulation.Player;
using static App2d.GameAction;

namespace App2d;

/// <summary>The simulation receives held actions only. A tap inside one tick still counts as a one-tick hold.</summary>
public sealed class PlayerInput
{
    private readonly GameControls _controls;
    private readonly bool[] _held = new bool[GameControls.Actions.Length];

    public PlayerInput() : this(new GameControls()) { }
    public PlayerInput(GameControls controls) => _controls = Ensure.RequireNotNull(controls);

    public PlayerCommand Capture(InputState input) => Capture(input, GamepadButton2D.None);

    public PlayerCommand Capture(InputState input, GamepadButton2D blocked)
    {
        Ensure.NotNull(input);
        if (input.IsSuppressed)
        {
            Reset();
            return default;
        }

        Span<bool> active = stackalloc bool[_held.Length];
        for (var index = 0; index < _held.Length; index++)
        {
            var action = (GameAction)index;
            var mouse = GameControls.Actions[index].Mouse;
            var (held, pressed) = _controls[action].Read(input, mouse, blocked);
            active[index] = held || (pressed && !_held[index]);
            _held[index] = held;
        }
        var stick = input.Gamepad.LeftStick;
        // Crossing also uses the right stick for its wheel. Only send aim with a spell.
        var casting = active[(int)Spell1] || active[(int)Spell2] || active[(int)Spell3] || active[(int)Spell4];
        return new PlayerCommand(
            Axis(Left, Right, stick.X),
            Axis(Down, Up, stick.Y),
            JumpHeld: active[(int)Jump],
            DashHeld: active[(int)Dash],
            DownHeld: _held[(int)Down] || stick.Y < -0.5f,
            LeftWeaponHeld: active[(int)LeftWeapon],
            RightWeaponHeld: active[(int)RightWeapon],
            Spell1Held: active[(int)Spell1],
            Spell2Held: active[(int)Spell2],
            Spell3Held: active[(int)Spell3],
            Spell4Held: active[(int)Spell4],
            MountHeld: active[(int)Mount],
            Aim: casting ? ReadAim(input) : default);
    }

    private static Vector2f ReadAim(InputState input)
    {
        if (input.Gamepad.RightStick != default) return input.Gamepad.RightStick;
        int Key(Keys key) => input.Keyboard.IsDown(key) ? 1 : 0;
        return new(Key(Keys.L) - Key(Keys.J), Key(Keys.I) - Key(Keys.K));
    }

    public void Reset() => Array.Clear(_held);

    private float Axis(GameAction negative, GameAction positive, float analog) =>
        Math.Clamp((_held[(int)positive] ? 1f : 0f) - (_held[(int)negative] ? 1f : 0f) + analog, -1f, 1f);
}
