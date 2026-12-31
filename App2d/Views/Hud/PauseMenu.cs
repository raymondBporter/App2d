using App2d.Core.Input;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d.Views.Hud;

internal enum PauseResult { Stay, Resume, SaveSettings, Quit }

/// <summary>Menu controls stay fixed, including while the player is changing gameplay buttons.</summary>
internal sealed partial class PauseMenu(GameSettings settings, bool wilds = false)
{
    private enum Page { Pause, Controls, Audio, Quit, ResetControls, ResetAudio }
    private enum Column { Xbox, Key, Alternate }

    private Page _page;
    private Column _column;
    private int _row;
    private bool _capturing, _dragging, _usingPad;
    private Vector2f _pointer;
    private Point _direction;
    private double _repeatAt;
    private string? _note;
    public bool Dirty { get; private set; }

    private int _tab;
    private bool Crossing => settings.Controls.IsCrossing;
    private int AudioIndex => Crossing ? 3 : 1;
    private int VisibleActions => _tab switch
    {
        1 when Crossing => CrossingControls.FieldActions.Length,
        2 when Crossing => CrossingControls.Powers.Length,
        _ => wilds || Crossing ? GameControls.Actions.Length : (int)GameAction.Gravity
    };

    private ActionDefinition<GameAction> Item(int row) => _tab switch
    {
        1 => CrossingControls.FieldActions[row],
        2 => CrossingControls.Powers[row],
        _ => settings.Controls.Definitions[row]
    };

    private void SelectTab(int index)
    {
        _tab = index;
        Show(index == AudioIndex ? Page.Audio : Page.Controls);
    }

    private bool InSettings => _page is Page.Controls or Page.Audio;
    private int RowCount => _page switch
    {
        Page.Pause => 3,
        Page.Controls => VisibleActions + 1,
        Page.Audio => 4,
        _ => 2
    };

    public void Open(InputState input)
    {
        _usingPad = input.Gamepad.WasPressed(Pad.Menu);
        _pointer = input.Mouse.PositionDevice;
        Show(Page.Pause);
        _direction = Direction(input);
        _repeatAt = double.PositiveInfinity;
    }

    public void SaveCompleted(bool success)
    {
        Dirty = !success;
        _note = success ? "Settings saved" : "Could not save settings. Changes apply for this session.";
    }

    private void Show(Page page, int row = 0)
    {
        _page = page;
        _row = row;
        _capturing = _dragging = false;
        _note = null;
    }

    public PauseResult Update(InputState input, Vector2f viewport, double now)
    {
        if (input.IsSuppressed)
        {
            _capturing = _dragging = false;
            return PauseResult.Stay;
        }

        var keyboard = input.Keyboard;
        var pad = input.Gamepad;
        var mouse = input.Mouse;
        var (origin, scale) = Layout(viewport);
        var local = scale > 0 ? (mouse.PositionDevice - origin) / scale : new Vector2f(-1);
        var click = mouse.WasPressed(MouseButtons.Left);
        var rightClick = mouse.WasPressed(MouseButtons.Right);
        var moved = _pointer != mouse.PositionDevice;
        _pointer = mouse.PositionDevice;
        if (pad.Pressed != Pad.None || pad.LeftStick.LengthSquared() > .3f) _usingPad = true;
        if (keyboard.PressedKey != Keys.None || moved || click || rightClick) _usingPad = false;

        var direction = Direction(input);
        var step = direction != Point.Empty && (direction != _direction || now >= _repeatAt);
        if (step) _repeatAt = now + (direction == _direction ? .1 : .36);
        _direction = direction;

        var cancel = keyboard.WasPressed(Keys.Escape) || pad.WasPressed(Pad.Menu) ||
            (InSettings && click && BackButton.Contains(local.X, local.Y));
        if (_capturing)
        {
            // A, B, X, the bumpers and the D-pad must all be bindable during capture.
            _repeatAt = double.PositiveInfinity;
            if (cancel || rightClick || (_column != Column.Xbox && pad.WasPressed(Pad.B)))
            {
                _capturing = false;
                _note = null;
            }
            else
            {
                Capture(input);
            }

            return PauseResult.Stay;
        }
        if (cancel || keyboard.WasPressed(Keys.P) || pad.WasPressed(Pad.B)) return Back();

        if (InSettings)
        {
            if (keyboard.WasPressed(Keys.Tab) || pad.WasPressed(Pad.LeftShoulder | Pad.RightShoulder))
            {
                int delta = pad.WasPressed(Pad.LeftShoulder) ? -1 : 1;
                SelectTab((_tab + delta + AudioIndex + 1) % (AudioIndex + 1));
                return PauseResult.Stay;
            }
            if (click)
            {
                for (var i = 0; i <= AudioIndex; i++)
                {
                    if (!TabBounds(i).Contains(local.X, local.Y)) continue;
                    SelectTab(i);
                    return PauseResult.Stay;
                }
            }
        }

        if (_dragging)
        {
            _dragging = mouse.IsDown(MouseButtons.Left);
            if (_dragging || mouse.WasReleased(MouseButtons.Left)) SetSlider(local.X);
            return PauseResult.Stay;
        }

        if (step) Navigate(direction);

        var overRow = false;
        if (moved || click || rightClick)
        {
            for (var row = 0; row < RowCount; row++)
            {
                if (!Row(row).Contains(local.X, local.Y)) continue;
                overRow = true;
                _row = row;
                if (_page == Page.Controls)
                {
                    if (row == RowCount - 1) _column = local.X < PanelSize.X / 2 ? Column.Xbox : Column.Key;
                    else if (local.X >= XboxLeft)
                        _column = (Column)Math.Min(2, (int)((local.X - XboxLeft) / ColumnWidth));
                }
                if (_page == Page.Audio && row < 3 && click && MathF.Abs(local.Y - TrackY(row)) <= 27)
                {
                    _dragging = mouse.IsDown(MouseButtons.Left);
                    SetSlider(local.X);
                    return PauseResult.Stay;
                }
                break;
            }
        }

        if (_page == Page.Controls && _row < RowCount - 1 &&
            (keyboard.WasPressed(Keys.Delete) || pad.WasPressed(Pad.X) || (rightClick && overRow)))
        {
            Assign(Pad.None, Keys.None);
            return PauseResult.Stay;
        }
        if (keyboard.WasPressed(Keys.Enter) || pad.WasPressed(Pad.A) || (click && overRow))
            return Activate();
        return PauseResult.Stay;
    }

    private void Navigate(Point direction)
    {
        if (direction.Y != 0)
        {
            _row = (_row + direction.Y + RowCount) % RowCount;
            _note = null;
        }
        else if (_page == Page.Controls)
        {
            var columns = _row == RowCount - 1 ? 2 : 3;
            var current = Math.Min((int)_column, columns - 1);
            _column = (Column)((current + columns + direction.X) % columns);
            _note = null;
        }
        else if (_page == Page.Audio && _row < 3)
        {
            SetVolume(Volume(_row) + direction.X * 5);
        }
    }

    private PauseResult Activate()
    {
        switch (_page)
        {
            case Page.Pause:
                if (_row == 0) return PauseResult.Resume;
                _column = _usingPad ? Column.Xbox : Column.Key;
                if (_row == 1) SelectTab(0);
                // Keep Cancel under the mouse if the player double-clicks Quit.
                else Show(Page.Quit, 1);
                break;
            case Page.Controls:
                if (_row == RowCount - 1)
                {
                    Show(Page.ResetControls);
                }
                else
                {
                    _note = null;
                    _capturing = true;
                }
                break;
            case Page.Audio:
                if (_row == RowCount - 1) Show(Page.ResetAudio);
                break;
            case Page.Quit:
                return _row == 1 ? Back() : PauseResult.Quit;
            case Page.ResetControls:
            case Page.ResetAudio:
                if (_row == 0) return Back();
                if (_page == Page.ResetAudio) settings.Audio = new();
                else settings.Controls.RestoreDefaults(_column == Column.Xbox);
                Dirty = true;
                Show(_page == Page.ResetAudio ? Page.Audio : Page.Controls);
                _note = "Defaults restored";
                break;
        }
        return PauseResult.Stay;
    }

    private PauseResult Back()
    {
        switch (_page)
        {
            case Page.Pause:
                return PauseResult.Resume;
            case Page.Quit:
                Show(Page.Pause, 2);
                break;
            case Page.ResetControls:
                Show(Page.Controls, VisibleActions);
                break;
            case Page.ResetAudio:
                Show(Page.Audio, 3);
                break;
            default:
                Show(Page.Pause, 1);
                if (Dirty) return PauseResult.SaveSettings;
                break;
        }
        return PauseResult.Stay;
    }

    private void Capture(InputState input)
    {
        if (_column == Column.Xbox)
        {
            var button = input.Gamepad.Pressed;
            if (button == Pad.None) return;
            if (GameControls.CanBind(button)) Assign(button, Keys.None);
            else _note = "Press one button. View is reserved for equipment.";
        }
        else
        {
            var key = input.Keyboard.PressedKey switch
            {
                Keys.LShiftKey or Keys.RShiftKey => Keys.ShiftKey,
                Keys.LControlKey or Keys.RControlKey => Keys.ControlKey,
                var other => other
            };
            if (key == Keys.None) return;
            if (GameControls.CanBind(key, Crossing)) Assign(Pad.None, key);
            else _note = "That key is reserved. Choose another key.";
        }
    }

    private void Assign(Pad button, Keys key)
    {
        var item = Item(_row);
        var other = _column == Column.Xbox
            ? settings.Controls.Bind(item.Action, button)
            : settings.Controls.Bind(item.Action, key, _column == Column.Alternate);
        _note = other is { } swapped && swapped != item.Action
            ? $"Swapped bindings with {settings.Controls.Definitions.First(a => a.Action == swapped).Name}"
            : button == Pad.None && key == Keys.None ? "Binding cleared" : "Binding updated";
        Dirty = true;
        _capturing = false;
    }

    private int Volume(int row) => row switch { 0 => settings.Audio.Master, 1 => settings.Audio.SoundEffects, _ => settings.Audio.Music };
    private void SetSlider(float x) => SetVolume((int)MathF.Round((x - TrackLeft) * 100f / (TrackRight - TrackLeft)));
    private void SetVolume(int value)
    {
        value = Math.Clamp(value, 0, 100);
        if (value == Volume(_row)) return;
        settings.Audio = _row switch
        {
            0 => settings.Audio with { Master = value },
            1 => settings.Audio with { SoundEffects = value },
            _ => settings.Audio with { Music = value }
        };
        Dirty = true;
        _note = null;
    }

    private static Point Direction(InputState input)
    {
        var pad = input.Gamepad;
        var stick = pad.LeftStick;
        var vertical = Math.Abs(stick.Y) >= Math.Abs(stick.X);
        if (Held(Keys.Up, Pad.DPadUp) || (vertical && stick.Y > .55f)) return new(0, -1);
        if (Held(Keys.Down, Pad.DPadDown) || (vertical && stick.Y < -.55f)) return new(0, 1);
        if (Held(Keys.Left, Pad.DPadLeft) || (!vertical && stick.X < -.55f)) return new(-1, 0);
        if (Held(Keys.Right, Pad.DPadRight) || (!vertical && stick.X > .55f)) return new(1, 0);
        return default;

        bool Held(Keys key, Pad button) => input.Keyboard.IsDown(key) || input.Keyboard.WasPressed(key) || pad.IsDown(button) || pad.WasPressed(button);
    }
}
