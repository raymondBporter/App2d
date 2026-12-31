using App2d.Core.Input;
using App2d.Views.Hero;
using App2d.Views.Hud;
using System.Collections.Immutable;
using static App2d.GameAction;

namespace App2d;

// Names are persistent IDs. Equipment chooses what occupies each slot independently of the controls.
public enum GameAction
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
    Down
}

/// <summary>One tab of bindable controls shown in the pause menu.</summary>
public sealed record ControlTab(
    string Title,
    string DetailHeading,
    ImmutableArray<ActionDefinition<string>> Actions,
    Func<string, Wardrobe, string?>? DetailText = null,
    Func<string, string?>? FooterTip = null);

/// <summary>A game's complete set of bindable actions, menu tabs, and key rules.</summary>
public sealed record ControlProfile(
    string Name,
    ImmutableArray<ActionDefinition<string>> Actions,
    ImmutableArray<ControlTab> Tabs,
    Func<Keys, bool>? AllowKey = null,
    Func<GamepadButton2D, bool>? AllowButton = null)
{
    public const string DefaultName = "default";
}

public sealed class GameControls : InputBindings<string>
{
    public static readonly ImmutableArray<string> BaseActionKeys =
        [.. Enum.GetValues<GameAction>().Select(static a => a.ToString())];

    public static ImmutableArray<ActionDefinition<string>> Actions { get; } =
    [
        new(nameof(Jump), "Jump", new(GamepadButton2D.A, Keys.Space)),
        new(nameof(Dash), "Dash", new(GamepadButton2D.LeftShoulder, Keys.ShiftKey)),
        new(nameof(LeftWeapon), "Left hand", new(GamepadButton2D.LeftTrigger, Keys.F), MouseButtons.Left),
        new(nameof(RightWeapon), "Right hand", new(GamepadButton2D.RightTrigger, Keys.Q), MouseButtons.Right),
        new(nameof(Spell1), "Spell 1", new(GamepadButton2D.X, Keys.C)),
        new(nameof(Spell2), "Spell 2", new(GamepadButton2D.Y, Keys.V)),
        new(nameof(Spell3), "Spell 3", new(GamepadButton2D.B, Keys.R)),
        new(nameof(Spell4), "Spell 4", new(GamepadButton2D.RightShoulder, Keys.G)),
        new(nameof(Mount), "Mount / dismount", new(GamepadButton2D.DPadUp, Keys.E)),
        new(nameof(Left), "Move left", new(GamepadButton2D.DPadLeft, Keys.A, Keys.Left)),
        new(nameof(Right), "Move right", new(GamepadButton2D.DPadRight, Keys.D, Keys.Right)),
        new(nameof(Up), "Climb up", new(GamepadButton2D.None, Keys.W, Keys.Up)),
        new(nameof(Down), "Climb down / drop", new(GamepadButton2D.DPadDown, Keys.S, Keys.Down))
    ];

    public static ControlProfile DefaultProfile { get; } = new(
        ControlProfile.DefaultName,
        Actions,
        [new ControlTab("Controls", "EQUIPPED", Actions, EquippedDetail, DefaultFooterTip)]);

    private readonly ButtonBinding[] _baseBindings = new ButtonBinding[Actions.Length];
    private readonly Dictionary<string, string> _badges = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Template, bool Xbox), string> _hints = [];
    private readonly Func<Keys, bool> _allowKey;
    private readonly Func<GamepadButton2D, bool> _allowButton;

    public ControlProfile Profile { get; }

    public GameControls(IReadOnlyDictionary<string, ButtonBinding>? saved = null, ControlProfile? profile = null)
        : base(
            (profile ?? DefaultProfile).Actions,
            (profile ?? DefaultProfile).AllowKey ?? CanBind,
            (profile ?? DefaultProfile).AllowButton ?? CanBind,
            saved)
    {
        Profile = profile ?? DefaultProfile;
        _allowKey = Profile.AllowKey ?? CanBind;
        _allowButton = Profile.AllowButton ?? CanBind;
        Changed += Refresh;
        foreach (var item in Definitions) Refresh(item.Action);
    }

    public ButtonBinding this[GameAction action] => _baseBindings[(int)action];

    public GameAction? Bind(GameAction action, GamepadButton2D button) =>
        TryParseBaseAction(base.Bind(BaseActionKeys[(int)action], button));

    public GameAction? Bind(GameAction action, Keys key, bool alternate = false) =>
        TryParseBaseAction(base.Bind(BaseActionKeys[(int)action], key, alternate));

    public bool CanBindKey(Keys key) => _allowKey(key);
    public bool CanBindButton(GamepadButton2D button) => _allowButton(button);

    public string Badge(GameAction action) => _badges[BaseActionKeys[(int)action]];
    public string Badge(string action) => _badges[action];
    public string SpellBadge(int slot) => Badge(Spell1 + slot);

    // Menu, View, Pause and tool shortcuts always work, even if every gameplay action is cleared.
    public static bool CanBind(GamepadButton2D button) =>
        button is not (GamepadButton2D.None or GamepadButton2D.Menu or GamepadButton2D.View) && Enum.IsDefined(button);

    public static bool CanBind(Keys key) =>
        key != Keys.P && key is
        >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.NumPad0 and <= Keys.Divide or
        >= Keys.Space and <= Keys.Down or >= Keys.OemSemicolon and <= Keys.Oemtilde or
        >= Keys.OemOpenBrackets and <= Keys.OemQuotes or Keys.OemBackslash or
        Keys.Back or Keys.Tab or Keys.Enter or Keys.ShiftKey or Keys.ControlKey or Keys.Insert or Keys.Delete;

    public static string? EquippedDetail(string action, Wardrobe wardrobe) => action switch
    {
        nameof(LeftWeapon) => WeaponCatalog.Get(wardrobe.Equipment.Weapons.Left).Name,
        nameof(RightWeapon) => WeaponCatalog.Get(wardrobe.Equipment.Weapons.Right).Name,
        nameof(Spell1) => SpellPresentation.Get(wardrobe.Equipment.Spells[0]).Name,
        nameof(Spell2) => SpellPresentation.Get(wardrobe.Equipment.Spells[1]).Name,
        nameof(Spell3) => SpellPresentation.Get(wardrobe.Equipment.Spells[2]).Name,
        nameof(Spell4) => SpellPresentation.Get(wardrobe.Equipment.Spells[3]).Name,
        _ => null
    };

    public static string? DefaultFooterTip(string action) => action switch
    {
        nameof(LeftWeapon) or nameof(RightWeapon) => "Left and right mouse buttons also use the corresponding hand.",
        nameof(Left) or nameof(Right) or nameof(Up) or nameof(Down) => "The left stick always moves and climbs.",
        _ => null
    };

    private static GameAction? TryParseBaseAction(string? key) =>
        key is not null && Enum.TryParse<GameAction>(key, out var parsed) ? parsed : null;

    private void Refresh(string action)
    {
        var binding = this[action];
        if (Enum.TryParse<GameAction>(action, out var baseAction))
            _baseBindings[(int)baseAction] = binding;
        _badges[action] = $"{ButtonName(binding.Xbox)}/{KeyboardHint(action)}";
        _hints.Clear();
    }

    public string KeyboardHint(GameAction action) => KeyboardHint(BaseActionKeys[(int)action]);

    public string KeyboardHint(string action)
    {
        var binding = this[action];
        if (binding.Key != Keys.None) return KeyName(binding.Key);
        if (binding.Alternate != Keys.None) return KeyName(binding.Alternate);
        return action switch { nameof(LeftWeapon) => "LMB", nameof(RightWeapon) => "RMB", _ => "-" };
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
