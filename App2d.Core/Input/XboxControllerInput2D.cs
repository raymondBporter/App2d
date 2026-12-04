using System.Runtime.InteropServices;

namespace App2d.Core.Input;

/// <summary>Reads physical controls only. Gameplay bindings belong to the player mapper.</summary>
internal sealed class XboxControllerInput2D
{
    private const float StickDeadZone = 7_849f;
    private int _controllerIndex = -1;
    private GamepadButton2D _previousButtons;
    private GamepadButton2D _blockedButtons;
    private bool _needsBaseline = true;
    private bool _leftTriggerDown, _rightTriggerDown;

    public GamepadState2D Capture()
    {
        if (!TryGetGamepad(out var gamepad))
        {
            Reset();
            return default;
        }
        var rawLeftStick = new Vector2f(gamepad.LeftThumbX, gamepad.LeftThumbY);
        var rawRightStick = new Vector2f(gamepad.RightThumbX, gamepad.RightThumbY);
        return Update(gamepad.Buttons, rawLeftStick, gamepad.RightTrigger, rawRightStick, gamepad.LeftTrigger);
    }

    internal GamepadState2D Update(ushort physicalButtons, Vector2f rawLeftStick, byte rightTrigger, Vector2f rawRightStick = default, byte leftTrigger = 0)
    {
        // Separate thresholds prevent repeated presses around the trigger's activation point.
        _leftTriggerDown = leftTrigger >= (_leftTriggerDown ? 25 : 40);
        _rightTriggerDown = rightTrigger >= (_rightTriggerDown ? 25 : 40);
        var buttons = (GamepadButton2D)physicalButtons;
        if (_leftTriggerDown) buttons |= GamepadButton2D.LeftTrigger;
        if (_rightTriggerDown)
        {
            buttons |= GamepadButton2D.RightTrigger;
        }

        if (_needsBaseline)
        {
            // Reconnect/resume must not turn an already held button into a fresh action.
            _blockedButtons = buttons;
            _needsBaseline = false;
        }
        _blockedButtons &= buttons;
        buttons &= ~_blockedButtons;
        var state = new GamepadState2D(ApplyDeadZone(rawLeftStick), buttons,
            buttons & ~_previousButtons, _previousButtons & ~buttons)
        {
            IsConnected = true,
            RightStick = ApplyDeadZone(rawRightStick),
            LeftTrigger = leftTrigger / 255f,
            RightTrigger = rightTrigger / 255f
        };
        _previousButtons = buttons;
        return state;
    }

    public void Reset()
    {
        _controllerIndex = -1;
        _previousButtons = _blockedButtons = GamepadButton2D.None;
        _needsBaseline = true;
        _leftTriggerDown = _rightTriggerDown = false;
    }

    private bool TryGetGamepad(out XInputGamepad gamepad)
    {
        if (_controllerIndex >= 0 && XInputGetState((uint)_controllerIndex, out var active) == 0)
        {
            gamepad = active.Gamepad;
            return true;
        }
        Reset();
        for (uint index = 0; index < 4; index++)
        {
            if (XInputGetState(index, out var state) != 0)
            {
                continue;
            }

            _controllerIndex = (int)index;
            gamepad = state.Gamepad;
            return true;
        }
        gamepad = default;
        return false;
    }

    private static Vector2f ApplyDeadZone(Vector2f stick)
    {
        var magnitude = stick.Length();
        return magnitude <= StickDeadZone
            ? Vector2f.Zero
            : stick / magnitude * Realf.Clamp01((magnitude - StickDeadZone) / (short.MaxValue - StickDeadZone));
    }

#pragma warning disable SYSLIB1054
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    private static extern uint XInputGetState(uint userIndex, out XInputState state);
#pragma warning restore SYSLIB1054

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct XInputState
    {
        public readonly uint PacketNumber;
        public readonly XInputGamepad Gamepad;
    }

    // Unused native fields still preserve the XInput ABI.
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct XInputGamepad
    {
        public readonly ushort Buttons;
        public readonly byte LeftTrigger;
        public readonly byte RightTrigger;
        public readonly short LeftThumbX;
        public readonly short LeftThumbY;
        public readonly short RightThumbX;
        public readonly short RightThumbY;
    }
}
