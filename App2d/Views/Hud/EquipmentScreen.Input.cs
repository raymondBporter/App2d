using App2d.Core.Input;
using App2d.Views.Hero;
using ImGuiNET;
using System.Numerics;

namespace App2d.Views.Hud;

internal sealed partial class EquipmentScreen
{
    private const double HoldSeconds = .18, DoubleTapSeconds = .35;
    private const float DragDistance = 5;
    private Cell? _hovered, _pressed, _lastTap;
    private Vector2f _pressPosition;
    private double _pressTime, _lastTapTime;
    private bool _usingGamepad, _closePressed;
    private Point _heldDirection;
    private double _nextMoveTime, _lastPadTime;
    private string? _message;

    public bool IsOpen { get; private set; }
    // Panel coordinates keep stick speed and hit testing independent of window size and DPI.
    internal Vector2f CursorPosition { get; private set; }
    internal bool IsDragging { get; private set; }
    private bool OverClose => CloseButton.Contains(CursorPosition.X, CursorPosition.Y);
    private Cell? DragSource => IsDragging ? _pressed : null;

    public void Toggle(bool usingGamepad = false)
    {
        IsOpen = !IsOpen;
        _usingGamepad = usingGamepad;
        _heldDirection = default;
        _lastPadTime = 0;
        CancelPress();
        if (IsOpen) MovePointer(Cells[0].Center);
        else _hovered = null;
    }

    private void CancelPress()
    {
        _lastTap = _pressed = null;
        _closePressed = IsDragging = false;
        _message = null;
    }

    public void UpdateGamepad(GamepadState2D pad, double now)
    {
        var seconds = _lastPadTime == 0 ? World.TickSeconds : (float)Math.Clamp(now - _lastPadTime, 0, .05);
        _lastPadTime = now;
        var direction = ReadDPad(pad);
        var step = direction != Point.Empty && (direction != _heldDirection || now >= _nextMoveTime);
        if (step) _nextMoveTime = now + (direction == _heldDirection ? .11 : .35);
        _heldDirection = direction;

        var stick = pad.LeftStick;
        if (!_usingGamepad)
        {
            if (_pressed is not null || (!step && stick == Vector2f.Zero &&
                !pad.WasPressed(GamepadButton2D.A | GamepadButton2D.B | GamepadButton2D.X))) return;
            _usingGamepad = true;
            CancelPress();
            if (_hovered is null && !OverClose) MovePointer(Cells[0].Center);
        }

        if (pad.WasPressed(GamepadButton2D.B))
        {
            if (_pressed is not null || _closePressed) CancelPress();
            else Toggle();
            return;
        }
        if (step) StepToCell(direction);
        else if (stick != Vector2f.Zero)
        {
            // XInput already applies a radial dead zone. Keep fine movements slow and full travel brisk.
            var speed = 180 + 600 * stick.Length();
            var offset = stick * new Vector2f(1, -1) * (speed * seconds);
            MovePointer(Vector2f.Clamp(CursorPosition + offset, Vector2f.Zero, PanelSize - Vector2f.One));
        }

        var press = pad.WasPressed(GamepadButton2D.A);
        var release = pad.WasReleased(GamepadButton2D.A);
        var down = pad.IsDown(GamepadButton2D.A);
        if (press && OverClose)
        {
            CancelPress();
            _closePressed = true;
        }
        if (_closePressed)
        {
            if (release && OverClose) Toggle();
            if (!down) _closePressed = false;
            return;
        }
        if (!down && _pressed is null && pad.WasPressed(GamepadButton2D.X))
        {
            QuickEquip();
            return;
        }
        HandleItemPress(press, down, release, now);
    }

    private static Point ReadDPad(GamepadState2D pad)
    {
        if (pad.IsDown(GamepadButton2D.DPadLeft)) return new(-1, 0);
        if (pad.IsDown(GamepadButton2D.DPadRight)) return new(1, 0);
        if (pad.IsDown(GamepadButton2D.DPadUp)) return new(0, -1);
        if (pad.IsDown(GamepadButton2D.DPadDown)) return new(0, 1);
        return default;
    }

    private void StepToCell(Point direction)
    {
        var start = _hovered ?? Cells.MinBy(cell => Vector2f.DistanceSquared(cell.Center, CursorPosition));
        var closest = start;
        var best = (int.MaxValue, int.MaxValue);
        foreach (var cell in Cells)
        {
            var dx = cell.X - start.X;
            var dy = cell.Y - start.Y;
            var forward = dx * direction.X + dy * direction.Y;
            if (forward <= 0 || (direction.Y != 0 && dx != 0)) continue;
            var distance = (forward, Math.Abs(dy));
            if (distance.CompareTo(best) >= 0) continue;
            best = distance;
            closest = cell;
        }
        MovePointer(closest.Center);
    }

    private void UpdateMouse(ImGuiIOPtr io, double now)
    {
        var left = ImGui.IsMouseClicked(ImGuiMouseButton.Left);
        var right = ImGui.IsMouseClicked(ImGuiMouseButton.Right);
        if (_usingGamepad)
        {
            if (!left && !right && (_pressed is not null || _closePressed || io.MouseDelta == Vector2.Zero)) return;
            _usingGamepad = false;
            CancelPress();
        }
        MovePointer((new Vector2f(io.MousePos) - _origin) / _scale);
        if (right && _hovered?.Slot is not null && _pressed is null) QuickEquip();
        else HandleItemPress(left, ImGui.IsMouseDown(ImGuiMouseButton.Left), ImGui.IsMouseReleased(ImGuiMouseButton.Left), now);
    }

    private void MovePointer(Vector2f position)
    {
        CursorPosition = position;
        Cell? target = null;
        foreach (var cell in Cells)
        {
            if (!cell.Bounds.Contains(position.X, position.Y)) continue;
            target = cell;
            break;
        }
        if (target != _hovered) _message = null;
        _hovered = target;
    }

    private void HandleItemPress(bool press, bool down, bool release, double now)
    {
        if (press)
        {
            _message = null;
            _pressed = _hovered is { } cell && Item(cell) is not null ? cell : null;
            _pressPosition = CursorPosition;
            _pressTime = now;
            if (_pressed != _lastTap) _lastTap = null;
        }
        if (_pressed is not { } source) return;

        if (now - _pressTime >= HoldSeconds || Vector2f.DistanceSquared(CursorPosition, _pressPosition) >= DragDistance * DragDistance)
            IsDragging = true;

        if (!release)
        {
            // Losing focus or unplugging the controller must never commit a drop.
            if (!down) CancelPress();
            return;
        }

        var wasDrag = IsDragging;
        var doubleTap = source == _lastTap && now - _lastTapTime <= DoubleTapSeconds;
        CancelPress();
        if (_hovered is not { } target) return;
        if (wasDrag)
        {
            if (target != source) Transfer(source, target);
        }
        else if (target == source)
        {
            if (doubleTap) QuickEquip();
            else
            {
                _lastTap = source;
                _lastTapTime = now;
            }
        }
    }

    private void QuickEquip()
    {
        _lastTap = null;
        if (_hovered is not { } cell || Item(cell) is not { } item) return;
        if (cell.Slot is { } slot)
            _message = wardrobe.Unequip(slot) ? $"Returned {item.Name} to inventory." : "Inventory is full.";
        else if (wardrobe.Equip(cell.Index))
            _message = $"Equipped {item.Name}.";
    }

    // A swap also needs somewhere for the displaced item to go.
    private bool CanDrop(Cell source, Cell target) =>
        source != target && Item(source) is { } item &&
        (target.Slot is not { } to || item.Fits(to)) &&
        (source.Slot is not { } from || Item(target) is not { } replacement || replacement.Fits(from));

    private void Transfer(Cell source, Cell target)
    {
        var changed = CanDrop(source, target) && (target.Slot is { } slot
            ? source.Slot is { } from ? wardrobe.SwapEquipped(from, slot) : wardrobe.Equip(source.Index, slot)
            : source.Slot is { } worn ? wardrobe.Unequip(worn, target.Index) : wardrobe.Move(source.Index, target.Index));
        _message = changed ? "Loadout updated." : "That item doesn't fit there.";
    }
}
