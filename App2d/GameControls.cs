using App2d.Core.Input;
using System.Collections.Immutable;
using static App2d.GameAction;

namespace App2d;

// Names are persistent IDs. Equipment chooses what occupies each slot independently of the controls.
internal enum GameAction
{
    Jump,
    Dash,
    LeftWeapon,
    RightWeapon,
    Spell1,
    Spell2,
    Spell3,
    Spell4,
    Mount,
    Left,
    Right,
    Up,
    Down,
    Gravity,
    Rally,
    Rockfall,

    // Extra actions in the Crossing profile. As above, names are stable settings keys.
    Use, Craft, Buy, Sell, Steal, NextItem, Drop, Cart, ListGoods, Build, Feed, Stay, Glider,
    Chop, Fire, Ice, Lightning, Wind, Blast, Earth, GravityWell, Slow, Pull,
    Pack, Map, Inspect, Save
}

internal sealed class GameControls : InputBindings<GameAction>
{
    public static ImmutableArray<ActionDefinition<GameAction>> Actions { get; } =
    [
        new(Jump, "Jump", new(GamepadButton2D.A, Keys.Space)),
        new(Dash, "Dash", new(GamepadButton2D.LeftShoulder, Keys.ShiftKey)),
        new(LeftWeapon, "Left hand", new(GamepadButton2D.LeftTrigger, Keys.F), MouseButtons.Left),
        new(RightWeapon, "Right hand", new(GamepadButton2D.RightTrigger, Keys.Q), MouseButtons.Right),
        new(Spell1, "Spell 1", new(GamepadButton2D.X, Keys.C)),
        new(Spell2, "Spell 2", new(GamepadButton2D.Y, Keys.V)),
        new(Spell3, "Spell 3", new(GamepadButton2D.B, Keys.R)),
        new(Spell4, "Spell 4", new(GamepadButton2D.RightShoulder, Keys.G)),
        new(Mount, "Mount / dismount", new(GamepadButton2D.DPadUp, Keys.E)),
        new(Left, "Move left", new(GamepadButton2D.DPadLeft, Keys.A, Keys.Left)),
        new(Right, "Move right", new(GamepadButton2D.DPadRight, Keys.D, Keys.Right)),
        new(Up, "Climb up", new(GamepadButton2D.None, Keys.W, Keys.Up)),
        new(Down, "Climb down / drop", new(GamepadButton2D.DPadDown, Keys.S, Keys.Down)),
        new(Gravity, "Lift rock (wilds)", new(GamepadButton2D.RightThumb, Keys.B)),
        new(Rally, "Call herd (wilds)", new(GamepadButton2D.LeftThumb, Keys.H)),
        new(Rockfall, "Rockfall (wilds)", new(GamepadButton2D.None, Keys.T))
    ];

    private readonly Dictionary<GameAction, string> _badges = [];
    private readonly Dictionary<(string Template, bool Xbox), string> _hints = [];
    public bool IsCrossing { get; }

    public GameControls(IReadOnlyDictionary<string, ButtonBinding>? saved = null, bool crossing = false)
        : base(crossing ? CrossingControls.Actions : Actions, key => CanBind(key, crossing), CanBind, saved)
    {
        IsCrossing = crossing;
        Changed += Refresh;
        foreach (var item in Definitions) Refresh(item.Action);
    }

    public string Badge(GameAction action) => _badges[action];
    public string SpellBadge(int slot) => Badge(Spell1 + slot);

    // Menu, View, Pause and tool shortcuts always work, even if every gameplay action is cleared.
    public static bool CanBind(GamepadButton2D button) =>
        button is not (GamepadButton2D.None or GamepadButton2D.Menu or GamepadButton2D.View) && Enum.IsDefined(button);

    public static bool CanBind(Keys key, bool crossing = false) =>
        crossing && key is Keys.F8 or Keys.F9 or Keys.F10 || key != Keys.P && key is
        >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.NumPad0 and <= Keys.Divide or
        >= Keys.Space and <= Keys.Down or >= Keys.OemSemicolon and <= Keys.Oemtilde or
        >= Keys.OemOpenBrackets and <= Keys.OemQuotes or Keys.OemBackslash or
        Keys.Back or Keys.Tab or Keys.Enter or Keys.ShiftKey or Keys.ControlKey or Keys.Insert or Keys.Delete;

    private void Refresh(GameAction action)
    {
        _badges[action] = $"{ButtonName(this[action].Xbox)}/{KeyboardHint(action)}";
        _hints.Clear();
    }

    public string KeyboardHint(GameAction action)
    {
        var binding = this[action];
        if (binding.Key != Keys.None) return KeyName(binding.Key);
        if (binding.Alternate != Keys.None) return KeyName(binding.Alternate);
        return action switch { LeftWeapon => "LMB", RightWeapon => "RMB", _ => "-" };
    }

    public string FormatHint(string template, bool xbox)
    {
        if (!template.Contains('{')) return template;
        if (_hints.TryGetValue((template, xbox), out var text)) return text;
        text = template;
        foreach (var (action, _, _, _) in Definitions)
        {
            var name = xbox ? ButtonName(this[action].Xbox) : KeyboardHint(action);
            text = text.Replace($"{{{action}}}", name, StringComparison.Ordinal);
        }
        _hints[(template, xbox)] = text;
        return text;
    }
}
