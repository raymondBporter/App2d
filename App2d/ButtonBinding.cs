using App2d.Core.Input;

namespace App2d;

/// <summary>One gameplay action can be held by any of its physical controls.</summary>
internal readonly record struct ButtonBinding(GamepadButton2D Xbox, Keys Key, Keys Alternate = Keys.None)
{
    public (bool Held, bool Pressed) Read(InputState input, MouseButtons mouse)
    {
        var held = input.Gamepad.IsDown(Xbox) || input.Mouse.IsDown(mouse);
        var pressed = input.Gamepad.WasPressed(Xbox) || input.Mouse.WasPressed(mouse);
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
