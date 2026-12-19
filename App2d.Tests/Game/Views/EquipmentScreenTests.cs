using App2d.Core.Input;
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
        var worn = _wardrobe.Equipped(WardrobeSlot.Shoes);
        var sandal = _wardrobe.Inventory[1];
        Tap();
        Tick(count: 30);
        Tap();
        Assert.Same(worn, _wardrobe.Equipped(WardrobeSlot.Shoes));
        Tick(DPadRight);
        Tap();
        Assert.Same(worn, _wardrobe.Equipped(WardrobeSlot.Shoes));
        Tap();
        Assert.Same(sandal, _wardrobe.Equipped(WardrobeSlot.Shoes));
        Assert.Same(worn, _wardrobe.Inventory[1]);
        MoveTo(new(469, 399));
        Tap();
        Tap();
        Assert.Null(_wardrobe.Equipped(WardrobeSlot.Shoes));
        Assert.Contains(sandal, _wardrobe.Inventory);
    }

    [Fact]
    public void HoldingAfterATapStartsADragAndOnlyTheReleaseSwapsGear()
    {
        var boot = _wardrobe.Inventory[0];
        var worn = _wardrobe.Equipped(WardrobeSlot.Shoes);
        Tap();
        Tick(A, count: 14);
        Assert.True(_screen.IsDragging);
        MoveTo(new(469, 399), A);
        Assert.Same(boot, _wardrobe.Inventory[0]);
        Tick();
        Assert.False(_screen.IsDragging);
        Assert.Same(boot, _wardrobe.Equipped(WardrobeSlot.Shoes));
        Assert.Same(worn, _wardrobe.Inventory[0]);

        Tick(A);
        MoveTo(new(751, 209), A); // A glove cannot replace the equipped boots.
        Tick();
        Assert.Same(boot, _wardrobe.Equipped(WardrobeSlot.Shoes));
        Assert.Equal("glove-leather", _wardrobe.Inventory[2]?.Id);
    }

    [Fact]
    public void DroppingOnCloseCancelsTheDragAndASeparateClickCloses()
    {
        var boot = _wardrobe.Inventory[0];
        Tick(A);
        MoveTo(new(993, 43), A);
        Tick();
        Assert.True(_screen.IsOpen);
        Assert.False(_screen.IsDragging);
        Assert.Same(boot, _wardrobe.Inventory[0]);
        Tap();
        Assert.False(_screen.IsOpen);
    }

    [Fact]
    public void ControllerDisconnectDoesNotActAsAReleaseOverAValidTarget()
    {
        var boot = _wardrobe.Inventory[0];
        Tick(A);
        MoveTo(new(677, 209), A);
        Assert.True(_screen.IsDragging);
        _screen.UpdateGamepad(default, _now + World.TickSeconds);
        Assert.False(_screen.IsDragging);
        Assert.Same(boot, _wardrobe.Inventory[0]);
    }
}
