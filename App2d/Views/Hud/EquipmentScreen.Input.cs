using App2d.Core.Input;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using ImGuiNET;
using System.Numerics;

namespace App2d.Views.Hud;

internal sealed partial class EquipmentScreen
{
    private const double HoldSeconds = .18, DoubleTapSeconds = .35;
    private const float DragDistance = 5;
    private Tab _tab;
    private int _selectedSpellSlot;
    private Cell? _hovered, _pressed, _lastTap;
    private Vector2f _pressPosition;
    private double _pressTime, _lastTapTime;
    private bool _usingGamepad, _closePressed;
    private Point _heldDirection;
    private double _nextMoveTime, _lastPadTime;
    private string? _message;

    public bool IsOpen { get; private set; }
    internal bool IsSpellsTab => _tab == Tab.Spells;
    // Panel coordinates keep stick speed and hit testing independent of window size and DPI.
    internal Vector2f CursorPosition { get; private set; }
    internal bool IsDragging { get; private set; }
    private bool OverClose => CloseButton.Contains(CursorPosition.X, CursorPosition.Y);
    private bool OverGearTab => GearTabButton.Contains(CursorPosition.X, CursorPosition.Y);
    private bool OverSpellsTab => SpellsTabButton.Contains(CursorPosition.X, CursorPosition.Y);
    private Cell? DragSource => IsDragging ? _pressed : null;

    public void Toggle(bool usingGamepad = false)
    {
        IsOpen = !IsOpen;
        _usingGamepad = usingGamepad;
        _heldDirection = default;
        _lastPadTime = 0;
        CancelPress();
        if (IsOpen) MovePointer(ActiveCells[0].Center);
        else _hovered = null;
    }

    private void SwitchTab(Tab tab)
    {
        if (_tab == tab) return;
        _tab = tab;
        CancelPress();
        _hovered = null;
        if (_usingGamepad) MovePointer(ActiveCells[0].Center);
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
                !pad.WasPressed(GamepadButton2D.A | GamepadButton2D.B | GamepadButton2D.X |
                                GamepadButton2D.LeftShoulder | GamepadButton2D.RightShoulder)))
            {
                return;
            }

            _usingGamepad = true;
            CancelPress();
            if (_hovered is null && !OverClose && !OverGearTab && !OverSpellsTab) MovePointer(ActiveCells[0].Center);
        }

        if (pad.WasPressed(GamepadButton2D.B))
        {
            if (_pressed is not null || _closePressed) CancelPress();
            else Toggle();
            return;
        }
        if (_pressed is null && pad.WasPressed(GamepadButton2D.RightShoulder))
        {
            SwitchTab(Tab.Spells);
            return;
        }
        if (_pressed is null && pad.WasPressed(GamepadButton2D.LeftShoulder))
        {
            SwitchTab(Tab.Gear);
            return;
        }
        if (step)
        {
            StepToCell(direction);
        }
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
        if (press && OverGearTab)
        {
            SwitchTab(Tab.Gear);
            return;
        }
        if (press && OverSpellsTab)
        {
            SwitchTab(Tab.Spells);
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
        var cells = ActiveCells;
        var start = _hovered ?? cells.MinBy(cell => Vector2f.DistanceSquared(cell.Center, CursorPosition));
        var closest = start;
        var best = (int.MaxValue, int.MaxValue);
        foreach (var cell in cells)
        {
            var dx = cell.X - start.X;
            var dy = cell.Y - start.Y;
            var forward = dx * direction.X + dy * direction.Y;
            if (forward <= 0) continue;
            if (direction.Y != 0 && dx != 0) continue;
            var distance = direction.X != 0
                ? (_tab == Tab.Spells ? (Math.Abs(dy), forward) : (forward, Math.Abs(dy)))
                : (forward, Math.Abs(dx));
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
        if (left && _pressed is null)
        {
            if (OverGearTab)
            {
                SwitchTab(Tab.Gear);
                return;
            }
            if (OverSpellsTab)
            {
                SwitchTab(Tab.Spells);
                return;
            }
        }
        if (right && _pressed is null && (_hovered?.Slot is not null || _hovered?.SpellSlot is not null)) QuickEquip();
        else HandleItemPress(left, ImGui.IsMouseDown(ImGuiMouseButton.Left), ImGui.IsMouseReleased(ImGuiMouseButton.Left), now);
    }

    private void MovePointer(Vector2f position)
    {
        CursorPosition = position;
        Cell? target = null;
        foreach (var cell in ActiveCells)
        {
            if (!cell.Bounds.Contains(position.X, position.Y)) continue;
            target = cell;
            break;
        }
        if (target != _hovered) _message = null;
        _hovered = target;
    }

    private bool HasContent(Cell cell) =>
        cell.IsSpellCell ? SpellOf(cell) != SpellId.None : Item(cell) is not null;

    private void HandleItemPress(bool press, bool down, bool release, double now)
    {
        if (press)
        {
            _message = null;
            if (_hovered is { SpellSlot: { } slot }) _selectedSpellSlot = slot;
            _pressed = _hovered is { } cell && HasContent(cell) ? cell : null;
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
        if (wasDrag)
        {
            if (_tab == Tab.Spells)
            {
                TransferSpell(source);
            }
            else if (_hovered is { } target && target != source)
            {
                Transfer(source, target);
            }
        }
        else if (_hovered is { } target && target == source)
        {
            if (doubleTap)
            {
                QuickEquip();
            }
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
        if (_hovered is not { } cell) return;

        if (_tab == Tab.Spells)
        {
            if (cell.SpellSlot is { } slot)
            {
                var name = SpellPresentation.Get(Equipment.Spells[slot]).Name;
                _message = Equipment.UnequipSpell(slot) ? $"Cleared {name} from {controls.SpellBadge(slot)}." : "Slot is already empty.";
            }
            else if (cell.BookSpell is { } spell)
            {
                var existing = Equipment.Spells.IndexOf(spell);
                if (existing >= 0)
                {
                    _selectedSpellSlot = existing;
                    _message = $"{SpellPresentation.Get(spell).Name} is on {controls.SpellBadge(existing)}.";
                    return;
                }
                var targetSlot = FirstEmptySpellSlot() ?? _selectedSpellSlot;
                if (Equipment.EquipSpell(spell, targetSlot))
                {
                    _selectedSpellSlot = targetSlot;
                    _message = $"Equipped {SpellPresentation.Get(spell).Name} on {controls.SpellBadge(targetSlot)}.";
                }
            }
            return;
        }

        if (Item(cell) is not { } item) return;
        if (cell.Slot is { } gearSlot)
            _message = Equipment.Unequip(gearSlot) ? $"Returned {item.Name} to inventory." : "Inventory is full.";
        else if (Equipment.Equip(cell.Index))
            _message = $"Equipped {item.Name}.";
    }

    private int? FirstEmptySpellSlot()
    {
        for (var i = 0; i < SpellLoadout.SlotCount; i++)
            if (Equipment.Spells[i] == SpellId.None) return i;
        return null;
    }

    private void TransferSpell(Cell source)
    {
        if (_hovered is { SpellSlot: { } targetSlot })
        {
            if (source.SpellSlot is { } fromSlot)
            {
                if (fromSlot != targetSlot && Equipment.SwapSpells(fromSlot, targetSlot))
                {
                    _selectedSpellSlot = targetSlot;
                    _message = $"Swapped {controls.SpellBadge(fromSlot)} and {controls.SpellBadge(targetSlot)}.";
                }
            }
            else if (source.BookSpell is { } spell && Equipment.EquipSpell(spell, targetSlot))
            {
                _selectedSpellSlot = targetSlot;
                _message = $"Equipped {SpellPresentation.Get(spell).Name} on {controls.SpellBadge(targetSlot)}.";
            }
        }
        else if (source.SpellSlot is { } from && SpellbookArea.Contains(CursorPosition.X, CursorPosition.Y))
        {
            var name = SpellPresentation.Get(Equipment.Spells[from]).Name;
            if (Equipment.UnequipSpell(from))
                _message = $"Cleared {name} from {controls.SpellBadge(from)}.";
        }
    }

    private EquipmentItem? Gear(Cell cell) => cell.Slot is { } slot ? Equipment.Equipped(slot) : Equipment.Inventory[cell.Index];

    // A swap also needs somewhere for the displaced item to go.
    private bool CanDrop(Cell source, Cell target) =>
        source != target && !source.IsSpellCell && !target.IsSpellCell && Gear(source) is { } item &&
        (target.Slot is not { } to || item.Fits(to)) &&
        (source.Slot is not { } from || Gear(target) is not { } replacement || replacement.Fits(from));

    private void Transfer(Cell source, Cell target)
    {
        var changed = CanDrop(source, target) && (target.Slot is { } slot
            ? source.Slot is { } from ? Equipment.SwapEquipped(from, slot) : Equipment.Equip(source.Index, slot)
            : source.Slot is { } worn ? Equipment.Unequip(worn, target.Index) : Equipment.Move(source.Index, target.Index));
        _message = changed ? "Loadout updated." : "That item doesn't fit there.";
    }
}
