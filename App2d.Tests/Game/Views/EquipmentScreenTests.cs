using App2d.Core.Input;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using App2d.Tests.Characters;
using App2d.Views.Hero;
using App2d.Views.Hud;
using static App2d.Core.Input.GamepadButton2D;

namespace App2d.Tests.Game.Views;

public sealed class EquipmentScreenTests
{
    private readonly Wardrobe _wardrobe = new(new(Roster.Hero));
    private readonly EquipmentScreen _screen;
    private GamepadButton2D _down;
    private double _now;

    public EquipmentScreenTests()
    {
        _screen = new(_wardrobe);
        _screen.Toggle(usingGamepad: true);
    }

    private void Tick(GamepadButton2D down = None, Vector2f stick = default, int count = 1)
    {
        for (var i = 0; i < count; i++)
        {
            _now += World.TickSeconds;
            _screen.UpdateGamepad(new(stick, down, down & ~_down, _down & ~down) { IsConnected = true }, _now);
            _down = down;
        }
    }

    private void Tap()
    {
        Tick(A);
        Tick();
    }

    private void MoveTo(Vector2f destination, GamepadButton2D held = None)
    {
        for (var i = 0; i < 120; i++)
        {
            var delta = destination - _screen.CursorPosition;
            if (delta.Length() < 8) return;
            Tick(held, Vector2f.Normalize(delta) * new Vector2f(1, -1));
        }
        Assert.Fail($"Cursor could not reach {destination}.");
    }

    [Fact]
    public void StickMovesDiagonallyAtLowDeflectionAndStopsBetweenCells()
    {
        var start = _screen.CursorPosition;
        Tick(stick: new(.25f, .25f));
        var offset = _screen.CursorPosition - start;
        Assert.InRange(offset.X, .1f, 4f);
        Assert.InRange(offset.Y, -4f, -.1f);
        MoveTo(new(340, 300));
        var stopped = _screen.CursorPosition;
        Tick(count: 30);
        Assert.Equal(stopped, _screen.CursorPosition);
        Tick(stick: Vector2f.UnitY, count: 80);
        Assert.Equal(0, _screen.CursorPosition.Y);
    }

    [Fact]
    public void OnlyTwoQuickTapsOnTheSameItemEquipOrUnequip()
    {
        var collar = _wardrobe.Inventory[1];
        Tap();
        Tick(count: 30);
        Tap();
        Assert.Null(_wardrobe.Equipped(EquipmentSlot.Head));
        Tick(DPadRight);
        Tap();
        Assert.Null(_wardrobe.Equipped(EquipmentSlot.Neck));
        Tap();
        Assert.Same(collar, _wardrobe.Equipped(EquipmentSlot.Neck));
        Assert.Null(_wardrobe.Inventory[1]);
        MoveTo(new(73, 267));
        Tap();
        Tap();
        Assert.Null(_wardrobe.Equipped(EquipmentSlot.Neck));
        Assert.Contains(collar, _wardrobe.Inventory);
    }

    [Fact]
    public void DPadAndQuickEquipCanSwapAllArmorRowsAndReachTheLastInventoryCell()
    {
        const int armorRows = 6;
        for (var row = 0; row < armorRows; row++)
        {
            for (var step = 0; step < EquipmentState.Columns; step++)
            {
                var col = row % 2 == 0 ? step : EquipmentState.Columns - 1 - step;
                var cell = row * EquipmentState.Columns + col;
                var item = _wardrobe.Inventory[cell];
                var slot = item?.Slot ?? EquipmentSlot.Head;
                var previous = _wardrobe.Equipped(slot);
                Tick(X);
                Assert.Same(item ?? previous, _wardrobe.Equipped(slot));
                Assert.Same(item is null ? null : previous, _wardrobe.Inventory[cell]);
                if (step < EquipmentState.Columns - 1) Tick(row % 2 == 0 ? DPadRight : DPadLeft);
            }
            Tick(DPadDown);
        }
        for (var col = 1; col < EquipmentState.Columns; col++)
        {
            Tick(DPadRight);
            Tick();
        }
        // The armor loop already stepped onto the first non-armor row. Drag from just above the last cell.
        for (var row = armorRows; row < EquipmentState.Rows - 2; row++)
        {
            Tick(DPadDown);
            Tick();
        }
        var source = _wardrobe.Inventory.Count - EquipmentState.Columns - 1;
        var capeCell = Enumerable.Range(0, _wardrobe.Inventory.Count).Single(i => _wardrobe.Inventory[i]?.Id == "cape");
        if (capeCell != source) Assert.True(_wardrobe.Equipment.Move(capeCell, source));
        var cape = _wardrobe.Inventory[source];
        Assert.Equal("cape", cape?.Id);
        Tick(A);
        Tick(A | DPadDown);
        Tick();
        Assert.Same(cape, _wardrobe.Inventory[^1]);
    }

    [Fact]
    public void HoldingAfterATapStartsADragAndOnlyTheReleaseSwapsGear()
    {
        TestArmor.EquipSet(_wardrobe, "plate");
        var helmet = _wardrobe.Inventory[0];
        var worn = _wardrobe.Equipped(EquipmentSlot.Head);
        Tap();
        Tick(A, count: 14);
        Assert.True(_screen.IsDragging);
        MoveTo(new(73, 159), A);
        Assert.Same(helmet, _wardrobe.Inventory[0]);
        Tick();
        Assert.False(_screen.IsDragging);
        Assert.Same(helmet, _wardrobe.Equipped(EquipmentSlot.Head));
        Assert.Same(worn, _wardrobe.Inventory[0]);

        Tick(A);
        MoveTo(new(751, 168), A); // Body armor cannot replace a helmet.
        Tick();
        Assert.Same(helmet, _wardrobe.Equipped(EquipmentSlot.Head));
        Assert.Equal("leather-body", _wardrobe.Inventory[2]?.Id);
    }

    [Fact]
    public void DroppingOnCloseCancelsTheDragAndASeparateClickCloses()
    {
        var helmet = _wardrobe.Inventory[0];
        Tick(A);
        MoveTo(new(993, 43), A);
        Tick();
        Assert.True(_screen.IsOpen);
        Assert.False(_screen.IsDragging);
        Assert.Same(helmet, _wardrobe.Inventory[0]);
        Tap();
        Assert.False(_screen.IsOpen);
    }

    [Fact]
    public void ControllerDisconnectDoesNotActAsAReleaseOverAValidTarget()
    {
        var helmet = _wardrobe.Inventory[0];
        Tick(A);
        MoveTo(new(677, 168), A);
        Assert.True(_screen.IsDragging);
        _screen.UpdateGamepad(default, _now + World.TickSeconds);
        Assert.False(_screen.IsDragging);
        Assert.Same(helmet, _wardrobe.Inventory[0]);
    }

    [Fact]
    public void ShouldersSwitchBetweenGearAndSpellsTabs()
    {
        Assert.False(_screen.IsSpellsTab);
        Tick(RightShoulder);
        Tick();
        Assert.True(_screen.IsSpellsTab);
        Tick(LeftShoulder);
        Tick();
        Assert.False(_screen.IsSpellsTab);
    }

    [Fact]
    public void QuickEquipOnSpellsTabClearsAndAssignsSpellbookSpells()
    {
        Tick(RightShoulder);
        Tick();
        Assert.True(_screen.IsSpellsTab);
        Assert.Equal(SpellId.EnergyBolt, _wardrobe.Equipment.Spells[0]);

        // Cursor starts on active slot 0; pressing X clears it.
        Tick(X);
        Tick();
        Assert.Equal(SpellId.None, _wardrobe.Equipment.Spells[0]);

        // Step right onto the Spellbook (first entry is Heal) and press X to equip into empty slot 0.
        Tick(DPadRight);
        Tick();
        Tick(X);
        Tick();
        Assert.Equal(SpellId.Heal, _wardrobe.Equipment.Spells[0]);
    }

    [Fact]
    public void DraggingOnSpellsTabSwapsActiveSlotsAndEquipsFromSpellbook()
    {
        Tick(RightShoulder);
        Tick();
        var slot0Before = _wardrobe.Equipment.Spells[0];
        var slot1Before = _wardrobe.Equipment.Spells[1];

        // Drag active slot 0 down to active slot 1 (y = 152 + 112 + 48 = 312).
        Tick(A);
        MoveTo(new(276, 312), A);
        Assert.True(_screen.IsDragging);
        Tick();
        Assert.False(_screen.IsDragging);
        Assert.Equal(slot1Before, _wardrobe.Equipment.Spells[0]);
        Assert.Equal(slot0Before, _wardrobe.Equipment.Spells[1]);

        // Drag Flamestrike, Poison, Meteor Swarm and Telekinesis into the four slots.
        MoveTo(new(804, 401));
        Tick(A);
        MoveTo(new(276, 200), A);
        Assert.True(_screen.IsDragging);
        Tick();
        Assert.False(_screen.IsDragging);
        Assert.Equal(SpellId.Flamestrike, _wardrobe.Equipment.Spells[0]);

        MoveTo(new(804, 440));
        Tick(A);
        MoveTo(new(276, 312), A);
        Assert.True(_screen.IsDragging);
        Tick();
        Assert.False(_screen.IsDragging);
        Assert.Equal(SpellId.Poison, _wardrobe.Equipment.Spells[1]);

        MoveTo(new(804, 479));
        Tick(A);
        MoveTo(new(276, 424), A);
        Assert.True(_screen.IsDragging);
        Tick();
        Assert.False(_screen.IsDragging);
        Assert.Equal(SpellId.MeteorSwarm, _wardrobe.Equipment.Spells[2]);

        MoveTo(new(804, 518));
        Tick(A);
        MoveTo(new(276, 536), A);
        Tick();
        Assert.Equal(SpellId.Telekinesis, _wardrobe.Equipment.Spells[3]);

        MoveTo(new(804, 557));
        Tick(A);
        MoveTo(new(276, 200), A);
        Tick();
        Assert.Equal(SpellId.Curse, _wardrobe.Equipment.Spells[0]);
        MoveTo(new(804, 596));
        Tick(A);
        MoveTo(new(276, 312), A);
        Tick();
        Assert.Equal(SpellId.MagicDart, _wardrobe.Equipment.Spells[1]);
    }

    [Fact]
    public void GamepadHoverShowsTooltipForInventoryAndEquippedWeaponsAndHidesWhileDragging()
    {
        // Starts on inventory cell 0.
        Assert.Equal(_wardrobe.Inventory[0]?.Name, _screen.HoveredTooltip);

        // Move to Left weapon slot (equipped with starting Sword).
        MoveTo(new(73, 591));
        Assert.Equal(_wardrobe.Equipped(EquipmentSlot.LeftWeapon)?.Name, _screen.HoveredTooltip);

        // Move to Right weapon slot (equipped with starting Bow).
        MoveTo(new(473, 591));
        Assert.Equal(_wardrobe.Equipped(EquipmentSlot.RightWeapon)?.Name, _screen.HoveredTooltip);

        // Move to an inventory weapon (row 6, col 0 -> center x = 570 + 33 = 603, y = 144 + 6 * 48 + 22 = 454).
        MoveTo(new(603, 454));
        var weaponIndex = 6 * EquipmentState.Columns;
        Assert.NotNull(_wardrobe.Inventory[weaponIndex]?.Weapon);
        Assert.Equal(_wardrobe.Inventory[weaponIndex]?.Name, _screen.HoveredTooltip);

        // Tooltip hides while dragging.
        Tick(A, count: 14);
        Assert.True(_screen.IsDragging);
        Assert.Null(_screen.HoveredTooltip);
        Tick(B);
        Assert.False(_screen.IsDragging);
        Assert.Equal(_wardrobe.Inventory[weaponIndex]?.Name, _screen.HoveredTooltip);

        // Tooltip hides over empty space and on the Spells tab.
        MoveTo(new(340, 300));
        Assert.Null(_screen.HoveredTooltip);
        MoveTo(new(603, 454));
        Assert.NotNull(_screen.HoveredTooltip);
        Tick(RightShoulder);
        Tick();
        Assert.Null(_screen.HoveredTooltip);
    }

    [Fact]
    public void TooltipLayoutFlipsInsidePanelNearRightAndBottomEdges()
    {
        var size = new Vector2f(140, 28);

        var normal = EquipmentScreen.LayoutTooltip(new(603, 166), size);
        Assert.True(normal.Left > 603);
        Assert.True(normal.Top > 166);

        var rightEdge = EquipmentScreen.LayoutTooltip(new(973, 166), size);
        Assert.True(rightEdge.Right < 973);
        Assert.True(rightEdge.Right <= 1068);

        var bottomEdge = EquipmentScreen.LayoutTooltip(new(473, 591), size);
        Assert.True(bottomEdge.Bottom < 591);
        Assert.True(bottomEdge.Bottom <= 630);
    }
}
