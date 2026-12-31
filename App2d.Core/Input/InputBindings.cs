using System.Collections.Immutable;

namespace App2d.Core.Input;

/// <summary>One set of actions sharing a keyboard and gamepad. Saved bindings take priority over new defaults.</summary>
public class InputBindings<TAction> where TAction : notnull
{
    private readonly Dictionary<TAction, ButtonBinding> _bindings = [];
    private readonly Func<Keys, bool> _allowKey;
    private readonly Func<GamepadButton2D, bool> _allowButton;
    public ImmutableArray<ActionDefinition<TAction>> Definitions { get; }
    public ButtonBinding this[TAction action] => _bindings[action];
    public event Action<TAction>? Changed;

    public InputBindings(ImmutableArray<ActionDefinition<TAction>> definitions,
        Func<Keys, bool> allowKey, Func<GamepadButton2D, bool> allowButton,
        IReadOnlyDictionary<string, ButtonBinding>? saved = null)
    {
        Definitions = definitions;
        _allowKey = allowKey;
        _allowButton = allowButton;
        // Load existing actions first. A newly introduced default must never steal a player's button.
        var buttons = new HashSet<GamepadButton2D>();
        var keys = new HashSet<Keys>();
        foreach (var action in Definitions)
        {
            if (saved is not null && saved.TryGetValue(action.Action.ToString()!, out var binding))
                Set(action.Action, Available(binding));
        }
        foreach (var action in Definitions)
        {
            if (saved?.ContainsKey(action.Action.ToString()!) != true)
                Set(action.Action, Available(action.Default));
        }

        ButtonBinding Available(ButtonBinding binding) => new(
            CanBind(binding.Xbox) && buttons.Add(binding.Xbox) ? binding.Xbox : GamepadButton2D.None,
            AvailableKey(binding.Key), AvailableKey(binding.Alternate));
        Keys AvailableKey(Keys key) => CanBind(key) && keys.Add(key) ? key : Keys.None;
    }

    /// <summary>Swap an occupied input with the old one. Binding None clears just this cell.</summary>
    public bool TryBind(TAction action, GamepadButton2D button, out TAction? swapped)
    {
        if (button != GamepadButton2D.None && !CanBind(button)) throw new ArgumentOutOfRangeException(nameof(button));
        var previous = this[action].Xbox;
        swapped = default;
        if (previous == button) return false;
        var found = false;
        foreach (var other in Definitions)
        {
            if (button == GamepadButton2D.None || this[other.Action].Xbox != button) continue;
            Set(other.Action, this[other.Action] with { Xbox = previous });
            swapped = other.Action;
            found = true;
            break;
        }
        Set(action, this[action] with { Xbox = button });
        return found;
    }

    public bool TryBind(TAction action, Keys key, bool alternate, out TAction? swapped)
    {
        if (key != Keys.None && !CanBind(key)) throw new ArgumentOutOfRangeException(nameof(key));
        var previous = alternate ? this[action].Alternate : this[action].Key;
        swapped = default;
        if (previous == key) return false;
        var found = false;
        foreach (var other in Definitions)
        {
            var binding = this[other.Action];
            if (key == Keys.None || (binding.Key != key && binding.Alternate != key)) continue;
            Set(other.Action, binding.Key == key ? binding with { Key = previous } : binding with { Alternate = previous });
            swapped = other.Action;
            found = true;
            break;
        }
        Set(action, alternate ? this[action] with { Alternate = key } : this[action] with { Key = key });
        return found;
    }

    public TAction? Bind(TAction action, GamepadButton2D button) =>
        TryBind(action, button, out var swapped) ? swapped : default;

    public TAction? Bind(TAction action, Keys key, bool alternate = false) =>
        TryBind(action, key, alternate, out var swapped) ? swapped : default;

    public void RestoreDefaults(bool xbox)
    {
        foreach (var (action, _, defaults, _) in Definitions)
            Set(action, xbox ? this[action] with { Xbox = defaults.Xbox } : defaults with { Xbox = this[action].Xbox });
    }

    public Dictionary<string, ButtonBinding> Snapshot() =>
        Definitions.ToDictionary(item => item.Action.ToString()!, item => this[item.Action]);

    private bool CanBind(Keys key) => key != Keys.None && _allowKey(key);
    private bool CanBind(GamepadButton2D button) => button != GamepadButton2D.None && _allowButton(button);

    private void Set(TAction action, ButtonBinding binding)
    {
        _bindings[action] = binding;
        Changed?.Invoke(action);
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
        Keys.Back => "Backspace",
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
