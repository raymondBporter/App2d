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
    Rockfall
}

internal readonly record struct ActionDefinition(GameAction Action, string Name, ButtonBinding Default, MouseButtons Mouse = MouseButtons.None);

internal sealed class GameControls
{
    public static ImmutableArray<ActionDefinition> Actions { get; } =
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

    private readonly ButtonBinding[] _bindings = new ButtonBinding[Actions.Length];
    private readonly string[] _badges = new string[Actions.Length];
    private readonly Dictionary<(string Template, bool Xbox), string> _hints = [];

    public GameControls(IReadOnlyDictionary<string, ButtonBinding>? saved = null)
    {
        // Load existing actions first. A newly introduced default must never steal a player's button.
        var buttons = new HashSet<GamepadButton2D>();
        var keys = new HashSet<Keys>();
        foreach (var action in Actions)
        {
            if (saved is not null && saved.TryGetValue(action.Action.ToString(), out var binding))
                Set(action.Action, Available(binding));
        }
        foreach (var action in Actions)
        {
            if (saved?.ContainsKey(action.Action.ToString()) != true)
                Set(action.Action, Available(action.Default));
        }

        ButtonBinding Available(ButtonBinding binding) => new(
            CanBind(binding.Xbox) && buttons.Add(binding.Xbox) ? binding.Xbox : GamepadButton2D.None,
            AvailableKey(binding.Key), AvailableKey(binding.Alternate));
        Keys AvailableKey(Keys key) => CanBind(key) && keys.Add(key) ? key : Keys.None;
    }

    public ButtonBinding this[GameAction action] => _bindings[(int)action];
    public string Badge(GameAction action) => _badges[(int)action];
    public string SpellBadge(int slot) => Badge(Spell1 + slot);

    // Menu, View, Pause and tool shortcuts always work, even if every gameplay action is cleared.
    public static bool CanBind(GamepadButton2D button) =>
        button is not (GamepadButton2D.None or GamepadButton2D.Menu or GamepadButton2D.View) && Enum.IsDefined(button);

    public static bool CanBind(Keys key) => key != Keys.P && key is
        >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.NumPad0 and <= Keys.Divide or
        >= Keys.Space and <= Keys.Down or >= Keys.OemSemicolon and <= Keys.Oemtilde or
        >= Keys.OemOpenBrackets and <= Keys.OemQuotes or Keys.OemBackslash or
        Keys.Back or Keys.Tab or Keys.Enter or Keys.ShiftKey or Keys.ControlKey or Keys.Insert or Keys.Delete;

    /// <summary>Swap an occupied input with the old one. Binding None clears just this cell.</summary>
    public GameAction? Bind(GameAction action, GamepadButton2D button)
    {
        if (button != GamepadButton2D.None && !CanBind(button)) throw new ArgumentOutOfRangeException(nameof(button));
        var previous = this[action].Xbox;
        if (previous == button) return null;
        GameAction? swapped = null;
        foreach (var other in Actions)
        {
            if (button == GamepadButton2D.None || this[other.Action].Xbox != button) continue;
            Set(other.Action, this[other.Action] with { Xbox = previous });
            swapped = other.Action;
            break;
        }
        Set(action, this[action] with { Xbox = button });
        return swapped;
    }

    public GameAction? Bind(GameAction action, Keys key, bool alternate = false)
    {
        if (key != Keys.None && !CanBind(key)) throw new ArgumentOutOfRangeException(nameof(key));
        var previous = alternate ? this[action].Alternate : this[action].Key;
        if (previous == key) return null;
        GameAction? swapped = null;
        foreach (var other in Actions)
        {
            var binding = this[other.Action];
            if (key == Keys.None || (binding.Key != key && binding.Alternate != key)) continue;
            Set(other.Action, binding.Key == key ? binding with { Key = previous } : binding with { Alternate = previous });
            swapped = other.Action;
            break;
        }
        Set(action, alternate ? this[action] with { Alternate = key } : this[action] with { Key = key });
        return swapped;
    }

    public void RestoreDefaults(bool xbox)
    {
        foreach (var (action, _, defaults, _) in Actions)
            Set(action, xbox ? this[action] with { Xbox = defaults.Xbox } : defaults with { Xbox = this[action].Xbox });
    }

    private void Set(GameAction action, ButtonBinding binding)
    {
        _bindings[(int)action] = binding;
        _badges[(int)action] = $"{ButtonName(binding.Xbox)}/{KeyboardHint(action)}";
        _hints.Clear();
    }

    private string KeyboardHint(GameAction action)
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
        foreach (var (action, _, _, _) in Actions)
        {
            var name = xbox ? ButtonName(this[action].Xbox) : KeyboardHint(action);
            text = text.Replace($"{{{action}}}", name, StringComparison.Ordinal);
        }
        _hints[(template, xbox)] = text;
        return text;
    }

    public static string ButtonName(GamepadButton2D button, bool full = false) => button switch
    {
        GamepadButton2D.None => "-",
        GamepadButton2D.LeftShoulder => "LB",
        GamepadButton2D.RightShoulder => "RB",
        GamepadButton2D.LeftTrigger => "LT",
        GamepadButton2D.RightTrigger => "RT",
        GamepadButton2D.LeftThumb => full ? "LS click" : "LS",
        GamepadButton2D.RightThumb => full ? "RS click" : "RS",
        GamepadButton2D.DPadUp => full ? "D-pad up" : "D-Up",
        GamepadButton2D.DPadDown => full ? "D-pad down" : "D-Dn",
        GamepadButton2D.DPadLeft => full ? "D-pad left" : "D-L",
        GamepadButton2D.DPadRight => full ? "D-pad right" : "D-R",
        _ => button.ToString()
    };

    public static string KeyName(Keys key) => key switch
    {
        Keys.None => "—",
        Keys.ShiftKey => "Shift",
        Keys.ControlKey => "Ctrl",
        Keys.Enter => "Enter",
        Keys.Prior => "PgUp",
        Keys.Next => "PgDn",
        Keys.Delete => "Del",
        Keys.Insert => "Ins",
        >= Keys.D0 and <= Keys.D9 => ((char)('0' + (key - Keys.D0))).ToString(),
        >= Keys.NumPad0 and <= Keys.NumPad9 => $"Num{key - Keys.NumPad0}",
        Keys.Multiply => "Num*",
        Keys.Divide => "Num/",
        Keys.Add => "Num+",
        Keys.Subtract => "Num-",
        Keys.Decimal => "Num.",
        Keys.Separator => "Num,",
        Keys.OemSemicolon => ";",
        Keys.Oemplus => "=",
        Keys.Oemcomma => ",",
        Keys.OemMinus => "-",
        Keys.OemPeriod => ".",
        Keys.OemQuestion => "/",
        Keys.Oemtilde => "`",
        Keys.OemOpenBrackets => "[",
        Keys.OemCloseBrackets => "]",
        Keys.OemPipe or Keys.OemBackslash => "\\",
        Keys.OemQuotes => "'",
        _ => key.ToString()
    };
}
