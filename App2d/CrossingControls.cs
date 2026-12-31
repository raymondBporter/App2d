using App2d.Core.Input;
using System.Collections.Immutable;
using static App2d.GameAction;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d;

internal static class CrossingControls
{
    // The left stick still moves and climbs. The three spare D-pad directions become shortcuts.
    public static ImmutableArray<ActionDefinition<GameAction>> FieldActions { get; } =
    [
        new(Use, "Use / gather", new(Pad.DPadUp, Keys.I)),
        new(Pack, "Pack", new(Pad.DPadLeft, Keys.Tab)),
        new(Map, "Road book", new(Pad.DPadRight, Keys.M)),
        new(Buy, "Buy", new(Pad.None, Keys.Y)),
        new(Sell, "Sell", new(Pad.None, Keys.U)),
        new(NextItem, "Next item", new(Pad.None, Keys.N)),
        new(Drop, "Drop item", new(Pad.None, Keys.L)),
        new(Craft, "Craft / brew", new(Pad.None, Keys.K)),
        new(Cart, "Hitch / park", new(Pad.None, Keys.Back)),
        new(ListGoods, "List / reclaim", new(Pad.None, Keys.F10)),
        new(Steal, "Steal", new(Pad.None, Keys.J)),
        new(Build, "Lift / repair", new(Pad.None, Keys.Insert)),
        new(Inspect, "Inspect", new(Pad.None, Keys.F9)),
        new(Save, "Save (host)", new(Pad.None, Keys.F8))
    ];

    public static ImmutableArray<ActionDefinition<GameAction>> Powers { get; } =
    [
        new(Chop, "Chop / cut", new(Pad.None, Keys.Z)),
        new(Fire, "Fire", new(Pad.None, Keys.D1)),
        new(Ice, "Ice", new(Pad.None, Keys.D2)),
        new(Lightning, "Lightning", new(Pad.None, Keys.D3)),
        new(Wind, "Wind", new(Pad.None, Keys.D4)),
        new(Blast, "Blast", new(Pad.None, Keys.D5)),
        new(Earth, "Earth", new(Pad.None, Keys.D6)),
        new(GravityWell, "Gravity", new(Pad.None, Keys.D7)),
        new(Slow, "Slow", new(Pad.None, Keys.D8)),
        new(Pull, "Pull", new(Pad.None, Keys.D9)),
        new(Glider, "Glider", new(Pad.None, Keys.D0)),
        new(Feed, "Feed", new(Pad.None, Keys.O)),
        new(Stay, "Stay / follow", new(Pad.None, Keys.X))
    ];

    public static ImmutableArray<ActionDefinition<GameAction>> Actions { get; } =
    [
        .. GameControls.Actions.Select(a => a.Action is Left or Right or Mount
            ? a with { Default = a.Default with { Xbox = Pad.None } } : a),
        .. FieldActions, .. Powers
    ];

    // Existing wire IDs. Changing settings order must never change a multiplayer command.
    public static int Command(GameAction action) => action switch
    {
        Chop => 1, Fire => 2, Ice => 3, Lightning => 4, Wind => 5, Blast => 6,
        Earth => 7, GravityWell => 8, Slow => 9, Pull => 10,
        Use => 11, Craft => 12, Buy => 13, Sell => 14, Steal => 15, NextItem => 16,
        Drop => 17, Glider => 18, Feed => 19, Stay => 20, Cart => 21, ListGoods => 22, Build => 23,
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };
}
