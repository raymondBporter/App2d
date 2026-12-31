using App2d.Core.Input;
using App2d.Simulation.Wilds;
using System.Collections.Immutable;
using static App2d.CrossingControls;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d;

/// <summary>Point with the right stick, turn pages with the bumpers and press RT once per action.</summary>
public sealed class CrossingWheel
{
    public sealed record Page(string Name, ImmutableArray<string> Actions);

    public static ImmutableArray<Page> Pages { get; } =
    [
        new("Trade", [Buy, Sell, NextItem, Drop, Cart, ListGoods, Steal, Craft]),
        new("Field", [Use, Chop, Build, WildsControls.Rockfall, Glider, Feed, Stay]),
        new("Powers", [Fire, Ice, Lightning, Wind, Blast, Earth, GravityWell, Slow, Pull]),
        new("Journal", [Pack, Map, Inspect, Save])
    ];

    private const Pad WheelButtons = Pad.LeftShoulder | Pad.RightShoulder | Pad.RightTrigger;
    private int _page;
    public Page Current => Pages[_page];
    public int Selected { get; private set; } = -1;
    public bool Open => Selected >= 0;
    public Pad Blocked { get; private set; }
    public static string? PageFor(string action) => Pages.FirstOrDefault(p => p.Actions.Contains(action))?.Name;

    public void Reset()
    {
        Selected = -1;
        Blocked = Pad.None;
    }

    public string? Update(GamepadState2D pad)
    {
        // Holding a bumper or trigger while closing must never dash, cast or swing on the next tick.
        Blocked &= pad.Down;
        var stick = pad.RightStick;
        var threshold = Open ? .32f : .58f;
        if (stick.LengthSquared() < threshold * threshold)
        {
            Selected = -1;
            return null;
        }

        Blocked |= WheelButtons;
        var delta = (pad.WasPressed(Pad.RightShoulder) ? 1 : 0) - (pad.WasPressed(Pad.LeftShoulder) ? 1 : 0);
        _page = (_page + delta + Pages.Length) % Pages.Length;
        var count = Current.Actions.Length;
        // XInput's positive Y points up. Sectors run clockwise from twelve o'clock.
        float turns = MathF.Atan2(stick.X, stick.Y) / MathF.Tau;
        Selected = ((int)MathF.Floor(turns * count + .5f) + count) % count;
        return delta == 0 && pad.WasPressed(Pad.RightTrigger) ? Current.Actions[Selected] : null;
    }
}
