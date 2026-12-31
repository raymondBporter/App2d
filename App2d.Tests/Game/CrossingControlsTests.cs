using App2d.Core.Input;
using App2d.Simulation.Player;
using App2d.Simulation.Wilds;
using App2d.Views.Hud;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d.Tests.Game;

public sealed class CrossingControlsTests
{
    private readonly GameControls _controls = new(profile: CrossingControls.Profile);
    private readonly InputState _input = new();
    private readonly CrossingPlayerInput _crossing;
    private readonly PlayerInput _player;
    private readonly WildsInput _wilds;

    public CrossingControlsTests()
    {
        _crossing = new(_controls);
        _player = new(_controls);
        _wilds = new(_controls);
    }

    private (PlayerCommand Player, WildsCommand Wilds, int Action) Capture(
        Vector2f stick = default, Pad pressed = Pad.None, Pad held = Pad.None)
    {
        _input.SetGamepad(new(default, pressed | held, pressed, default) { RightStick = stick, IsConnected = true });
        var result = _crossing.Capture(_input, _player, _wilds);
        _input.EndFrame();
        return result;
    }

    [Fact]
    public void AllOriginalKeyboardCommandsKeepTheirWireIdsAndDoNotRepeat()
    {
        Keys[] keys = [Keys.Z, Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9,
            Keys.I, Keys.K, Keys.Y, Keys.U, Keys.J, Keys.N, Keys.L, Keys.D0, Keys.O, Keys.X, Keys.Back, Keys.F10, Keys.Insert];
        for (int i = 0; i < keys.Length; ++i)
        {
            _input.SetKey(keys[i], true);
            var (player, wilds, action) = Capture();
            Assert.Equal(i + 1, action);
            Assert.Equal(default, player);
            Assert.Equal(default, wilds);
            Assert.Equal(0, Capture().Action);
            _input.SetKey(keys[i], false);
        }
        _input.SetKey(Keys.F8, true);
        _input.SetKey(Keys.F9, true);
        _input.SetKey(Keys.Tab, true);
        Assert.Equal(0, Capture().Action);
        Assert.True(_crossing.Inspecting && _crossing.SaveRequested && _crossing.BagOpen);
        _input.SetKey(Keys.M, true);
        Assert.Equal(0, Capture().Action);
        Assert.True(_crossing.ShowMap);
        Assert.False(_crossing.SaveRequested || _crossing.BagOpen);
    }

    [Fact]
    public void WheelReachesEveryExtraActionAndRockfall()
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        foreach (var page in CrossingWheel.Pages)
        {
            Assert.Same(page, _crossing.Wheel.Current);
            for (int i = 0; i < page.Actions.Length; i++)
            {
                float angle = MathF.Tau * i / page.Actions.Length;
                var stick = new Vector2f(MathF.Sin(angle), MathF.Cos(angle));
                var item = page.Actions[i];
                Assert.True(visited.Add(item));
                Assert.Equal(0, Capture(stick).Action);
                Assert.Equal(i, _crossing.Wheel.Selected);
                var (player, wilds, action) = Capture(stick, Pad.RightTrigger);
                Assert.False(player.RightWeaponHeld || player.DashHeld || player.Spell4Held);
                Assert.Equal(item == WildsControls.Rockfall, wilds.RockfallHeld);
                if (item is CrossingControls.Pack or CrossingControls.Map or CrossingControls.Inspect or CrossingControls.Save or WildsControls.Rockfall)
                    Assert.Equal(0, action);
                else Assert.Equal(CrossingControls.Command(item), action);
                Assert.Equal(0, Capture(stick, held: Pad.RightTrigger).Action);
            }
            Assert.Equal(default, Capture(Vector2f.UnitY, Pad.RightShoulder).Player);
        }
        Assert.Equal(CrossingControls.FieldActions.Length + CrossingControls.Powers.Length + 1, visited.Count);
        Assert.Same(CrossingWheel.Pages[0], _crossing.Wheel.Current);
    }

    [Fact]
    public void WheelConsumesBumpersAndTriggerUntilReleasedAndIgnoresDrift()
    {
        Assert.Equal(0, Capture(new(0, .4f)).Action);
        Assert.False(_crossing.Wheel.Open);
        Capture(Vector2f.UnitY);
        Capture(new(0, .4f));
        Assert.True(_crossing.Wheel.Open);
        const Pad buttons = Pad.LeftShoulder | Pad.RightTrigger;
        Assert.Equal(default, Capture(Vector2f.UnitY, buttons));
        Assert.Same(CrossingWheel.Pages[^1], _crossing.Wheel.Current);
        Assert.Equal(default, Capture(held: buttons));
        Assert.False(_crossing.Wheel.Open);
        Capture();
        var player = Capture(pressed: buttons).Player;
        Assert.True(player.DashHeld && player.RightWeaponHeld);
        _input.SetSuppressed(true);
        Assert.Equal(default, Capture(Vector2f.UnitY, Pad.RightTrigger));
        Assert.False(_crossing.Wheel.Open);
    }

    [Fact]
    public void DPadShortcutsNeverMoveOrMountAndUseTheCurrentBindings()
    {
        Assert.Equal((default(PlayerCommand), default(WildsCommand), 11), Capture(pressed: Pad.DPadUp));
        Assert.Equal(default, Capture(pressed: Pad.DPadLeft));
        Assert.True(_crossing.BagOpen);
        Assert.Equal(default, Capture(pressed: Pad.DPadRight));
        Assert.True(_crossing.ShowMap);
        Assert.False(_crossing.BagOpen);
        Assert.Equal(nameof(GameAction.Jump), _controls.Bind(CrossingControls.Use, Pad.A));
        Assert.Equal(11, Capture(pressed: Pad.A).Action);
        Assert.Equal("A", _crossing.Format("{Use}"));
        Assert.True(Capture(pressed: Pad.DPadUp).Player.JumpHeld);
        _controls.Bind(CrossingControls.Buy, Keys.F);
        _input.SetKey(Keys.F, true);
        Assert.Equal((default(PlayerCommand), default(WildsCommand), 13), Capture());
        Assert.Equal("F", _crossing.Format("{Buy}"));
        Assert.Equal("Y", _crossing.Format("{LeftWeapon}"));
    }

    [Fact]
    public void FieldTabCanSwapAButtonAcrossTabsWithoutTouchingTheCampaign()
    {
        var campaign = new GameSettings();
        var settings = new GameSettings(profile: CrossingControls.Profile);
        var menu = new PauseMenu(settings);
        double clock = 0;
        menu.Open(_input);
        void Press(Pad button)
        {
            _input.SetGamepad(new(default, button, button, default) { IsConnected = true });
            menu.Update(_input, new(1280, 720), clock += .02);
            _input.SetGamepad(default);
            menu.Update(_input, new(1280, 720), clock += .02);
        }
        Press(Pad.DPadDown);
        Press(Pad.A);
        Press(Pad.RightShoulder);
        Press(Pad.A);
        Press(Pad.X);
        Assert.Equal(Pad.X, settings.Controls[CrossingControls.Use].Xbox);
        Assert.Equal(Pad.DPadUp, settings.Controls[GameAction.Spell1].Xbox);
        Assert.Equal(Pad.X, campaign.Controls[GameAction.Spell1].Xbox);
        Assert.Equal(Pad.DPadUp, campaign.Controls[GameAction.Mount].Xbox);
    }
}
