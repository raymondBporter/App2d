namespace App2d.Core.Input;

/// <summary>One gameplay action can be held by any of its physical controls.</summary>
public readonly record struct ButtonBinding(GamepadButton2D Xbox, Keys Key, Keys Alternate = Keys.None)
{
    public (bool Held, bool Pressed) Read(InputState input, MouseButtons mouse = MouseButtons.None, GamepadButton2D blocked = GamepadButton2D.None)
    {
        var held = input.Gamepad.IsDown(Xbox & ~blocked) || input.Mouse.IsDown(mouse);
        var pressed = input.Gamepad.WasPressed(Xbox & ~blocked) || input.Mouse.WasPressed(mouse);
        ReadKey(Key, input.Keyboard, ref held, ref pressed);
        ReadKey(Alternate, input.Keyboard, ref held, ref pressed);
        return (held, pressed);
    }

    private static void ReadKey(Keys key, KeyboardState2D keyboard, ref bool held, ref bool pressed)
    {
        if (key == Keys.None) return;
        held |= keyboard.IsDown(key);
        pressed |= keyboard.WasPressed(key);
        if (key == Keys.ShiftKey)
        {
            held |= keyboard.IsShiftDown;
            pressed |= keyboard.WasPressed(Keys.LShiftKey) || keyboard.WasPressed(Keys.RShiftKey);
        }
        if (key == Keys.ControlKey)
        {
            held |= keyboard.IsControlDown;
            pressed |= keyboard.WasPressed(Keys.LControlKey) || keyboard.WasPressed(Keys.RControlKey);
        }
    }
}
