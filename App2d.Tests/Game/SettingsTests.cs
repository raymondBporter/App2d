using App2d.Core.Input;
using App2d.Views.Hud;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d.Tests.Game;

public sealed class SettingsTests : IDisposable
{
    private readonly UserDataLocations _user = new(Path.Combine(Path.GetTempPath(), "app2d-settings-" + Guid.NewGuid().ToString("N")));

    [Fact]
    public void ACustomCampaignFilenameCannotBeOverwrittenByPreferences()
    {
        var campaign = new SaveStore(_user.Settings);
        var save = new PlayerSave("ember-crossing", 24, 5);
        Assert.True(campaign.TrySave(save));
        var store = SettingsStore.Alongside(campaign);
        Assert.True(store.TrySave(new() { Audio = new(Music: 0) }));
        Assert.Equal(0, store.Load().Audio.Music);
        Assert.Equal(save, campaign.TryLoad());
    }

    [Fact]
    public void SettingsRoundTripSeparatelyFromProgressAndKeepUnboundSlots()
    {
        var store = new SettingsStore(_user.Settings);
        var settings = store.Load();
        Assert.False(Directory.Exists(_user.Root));
        Assert.Equal(new AudioLevels(100, 100, 45), settings.Audio);
        settings.Audio = new(50, 40, 80);
        settings.Controls.Bind(GameAction.Dash, Pad.None);
        settings.Controls.Bind(GameAction.Spell4, Pad.LeftShoulder);
        settings.Controls.Bind(GameAction.Jump, Keys.Right, alternate: true);
        settings.Controls.Bind(GameAction.LeftWeapon, Keys.None);
        Assert.True(store.TrySave(settings));
        Assert.False(File.Exists(_user.PlayerSave));
        Assert.Contains("\"LeftShoulder\"", File.ReadAllText(_user.Settings), StringComparison.Ordinal);

        var loaded = store.Load();
        Assert.Equal(.2f, loaded.Audio.EffectsGain);
        Assert.Equal(.4f, loaded.Audio.MusicGain);
        foreach (var item in GameControls.Actions)
            Assert.Equal(settings.Controls[item.Action], loaded.Controls[item.Action]);
        Assert.Equal(Pad.None, loaded.Controls[GameAction.Dash].Xbox);
        Assert.Equal(Keys.None, loaded.Controls[GameAction.Right].Alternate);
        Assert.Equal(Keys.Right, loaded.Controls[GameAction.Jump].Alternate);
    }

    [Fact]
    public void CrossingHasItsOwnSavedKeysAndDPadEvenWhenCampaignSettingsChange()
    {
        var store = new SettingsStore(_user.Settings);
        var crossing = store.Load(CrossingControls.Profile);
        crossing.Controls.Bind(CrossingControls.Use, Pad.A);
        crossing.Controls.Bind(CrossingControls.Buy, Keys.F);
        crossing.Controls.Bind(CrossingControls.ListGoods, Keys.None);
        Assert.True(store.TrySave(crossing));

        var campaign = store.Load();
        Assert.Equal(Pad.A, campaign.Controls[GameAction.Jump].Xbox);
        Assert.Equal(Pad.DPadUp, campaign.Controls[GameAction.Mount].Xbox);
        Assert.Equal(Keys.F, campaign.Controls[GameAction.LeftWeapon].Key);
        campaign.Controls.Bind(GameAction.Jump, Keys.K);
        Assert.True(store.TrySave(campaign));

        var reloaded = store.Load(CrossingControls.Profile).Controls;
        Assert.Equal(Pad.A, reloaded[CrossingControls.Use].Xbox);
        Assert.Equal(Pad.DPadUp, reloaded[GameAction.Jump].Xbox);
        Assert.Equal(Keys.F, reloaded[CrossingControls.Buy].Key);
        Assert.Equal(Keys.K, reloaded[CrossingControls.Craft].Key);
        Assert.Equal(Keys.None, reloaded[CrossingControls.ListGoods].Key);
        Assert.Equal(Keys.F8, reloaded[CrossingControls.Save].Key);
        Assert.Equal(Keys.F9, reloaded[CrossingControls.Inspect].Key);
    }

    [Fact]
    public void InvalidFileAndUnwritableDestinationAreRecoverable()
    {
        Directory.CreateDirectory(_user.Root);
        File.WriteAllText(_user.Settings, "{invalid");
        var settings = new SettingsStore(_user.Settings).Load();
        Assert.Equal(Pad.A, settings.Controls[GameAction.Jump].Xbox);
        Assert.False(new SettingsStore(_user.Root).TrySave(settings));
    }

    [Fact]
    public void NewDefaultsCannotStealAssignedButtonsAndReservedInputsAreRejected()
    {
        Directory.CreateDirectory(_user.Root);
        File.WriteAllText(_user.Settings, """
            {
              "audio": { "master": 142, "music": -1 },
              "bindings": {
                "Jump": { "xbox": "X", "key": "G" },
                "Dash": { "xbox": "Menu", "key": "P", "alternate": "F7" },
                "Mount": { "xbox": "View", "key": "Escape" }
              }
            }
            """);
        var settings = new SettingsStore(_user.Settings).Load();
        Assert.Equal(new AudioLevels(100, 100, 0), settings.Audio);
        Assert.Equal(new ButtonBinding(Pad.X, Keys.G), settings.Controls[GameAction.Jump]);
        Assert.Equal(default, settings.Controls[GameAction.Dash]);
        Assert.Equal(default, settings.Controls[GameAction.Mount]);
        Assert.Equal(Pad.None, settings.Controls[GameAction.Spell1].Xbox);
        Assert.Equal(Keys.None, settings.Controls[GameAction.Spell4].Key);
        Assert.Equal(Pad.Y, settings.Controls[GameAction.Spell2].Xbox);
    }

    [Fact]
    public void HintAndBadgeTrackChangesWithoutCrossingDevices()
    {
        var controls = new GameControls();
        const string hint = "{Jump} / {Spell1}";
        Assert.Equal("Space / C", controls.FormatHint(hint, false));
        Assert.Equal("A / X", controls.FormatHint(hint, true));
        controls.Bind(GameAction.Jump, Pad.X);
        controls.Bind(GameAction.Spell1, Keys.K);
        Assert.Equal("X / A", controls.FormatHint(hint, true));
        Assert.Equal("A/K", controls.SpellBadge(0));
        controls.RestoreDefaults(xbox: true);
        Assert.Equal("X/K", controls.SpellBadge(0));
        Assert.Equal("Space / K", controls.FormatHint(hint, false));
    }

    [Fact]
    public void RidingReplacesOnlyTheClimbAndDashTipAndRespectsBindings()
    {
        var zones = ZonesFile.Load(Path.Combine(TestAssetPath.StaticRoot, "levels", "world-1", "zones.json"));
        var controls = new GameControls();
        string Tip(bool gamepad, bool mounted = true, bool holdingRock = false) =>
            LevelHud.ZoneHint(zones[1], gamepad, controls, holdingRock, mounted);

        Assert.Equal("E dismount to climb or dash", Tip(false));
        Assert.Equal("D-Up dismount to climb or dash", Tip(true));
        controls.Bind(GameAction.Mount, Keys.K);
        controls.Bind(GameAction.Mount, Pad.X);
        Assert.Equal("K dismount to climb or dash", Tip(false));
        Assert.Equal("X dismount to climb or dash", Tip(true));
        Assert.Equal("Right stick to aim  /  Release to throw", Tip(true, holdingRock: true));
        Assert.Equal("W climb  /  Shift dash", Tip(false, mounted: false));
        Assert.Equal("Left stick up to climb  /  LB dash", Tip(true, mounted: false));
        Assert.Equal(controls.FormatHint(zones[0].Hint, false),
            LevelHud.ZoneHint(zones[0], false, controls, holdingRock: false, mounted: true));
    }

    [Fact]
    public void ReassignedTriggersAndKeyboardAlternatesFeedOnlyTheirOwnSlot()
    {
        var controls = new GameControls();
        var mapper = new PlayerInput(controls);
        var input = new InputState();
        Assert.Equal(GameAction.LeftWeapon, controls.Bind(GameAction.Spell4, Pad.LeftTrigger));
        Assert.Equal(GameAction.Up, controls.Bind(GameAction.Spell4, Keys.Up, alternate: true));
        input.SetGamepad(new(default, Pad.LeftTrigger, Pad.LeftTrigger, default));
        var cast = mapper.Capture(input);
        Assert.True(cast.Spell4Held);
        Assert.False(cast.LeftWeaponHeld);
        input.EndFrame();
        input.SetGamepad(default);
        input.SetKey(Keys.Up, true);
        Assert.Equal(cast, mapper.Capture(input));
        input.EndFrame();
        input.SetKey(Keys.Up, false);
        input.SetMouseButton(MouseButtons.Left, true);
        var attack = mapper.Capture(input);
        Assert.True(attack.LeftWeaponHeld);
        Assert.False(attack.Spell4Held);
    }

    public void Dispose()
    {
        if (Directory.Exists(_user.Root)) Directory.Delete(_user.Root, recursive: true);
    }
}
