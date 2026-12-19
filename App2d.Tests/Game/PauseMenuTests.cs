using App2d.Core.Input;
using App2d.Views.Hud;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d.Tests.Game;

public sealed class PauseMenuTests
{
    private readonly GameSettings _settings = new();
    private readonly PauseMenu _menu;
    private readonly InputState _input = new();
    private double _now;

    public PauseMenuTests()
    {
        _menu = new(_settings);
        _menu.Open(_input);
    }

    private PauseResult Step()
    {
        var result = _menu.Update(_input, new(1280, 720), _now += 1d / 60);
        _input.EndFrame();
        return result;
    }

    private PauseResult Tap(Keys key)
    {
        _input.SetKey(key, true);
        var result = Step();
        _input.SetKey(key, false);
        Step();
        return result;
    }

    private PauseResult Press(Pad button)
    {
        _input.SetGamepad(new(default, button, button, default) { IsConnected = true });
        var result = Step();
        _input.SetGamepad(new(default, default, default, button) { IsConnected = true });
        Step();
        return result;
    }

    [Fact]
    public void KeyboardCanChangeBothBindingsAndCancelWithoutFiringAShortcut()
    {
        Tap(Keys.Down);
        Tap(Keys.Enter);
        Tap(Keys.Enter);
        Tap(Keys.F7);
        Tap(Keys.P);
        Tap(Keys.Escape);
        Assert.False(_menu.Dirty);
        Tap(Keys.Enter);
        Tap(Keys.F);
        Assert.Equal(Keys.F, _settings.Controls[GameAction.Jump].Key);
        Assert.Equal(Keys.Space, _settings.Controls[GameAction.LeftWeapon].Key);
        Tap(Keys.Right);
        Tap(Keys.Enter);
        Tap(Keys.Down);
        Assert.Equal(Keys.Down, _settings.Controls[GameAction.Jump].Alternate);
        Assert.Equal(Keys.None, _settings.Controls[GameAction.Down].Alternate);
        Tap(Keys.Delete);
        Assert.Equal(Keys.None, _settings.Controls[GameAction.Jump].Alternate);
        Assert.Equal(PauseResult.SaveSettings, Tap(Keys.Escape));
        _menu.SaveCompleted(false);
        Assert.True(_menu.Dirty);
        Tap(Keys.Enter);
        Assert.Equal(PauseResult.SaveSettings, Tap(Keys.Escape));
        _menu.SaveCompleted(true);
        Assert.False(_menu.Dirty);
        Assert.Equal(PauseResult.Resume, Tap(Keys.Escape));
    }

    [Fact]
    public void CaptureUsesTheNextButtonEvenWhenItNormallyNavigatesOrGoesBack()
    {
        Press(Pad.DPadDown);
        Press(Pad.A);
        Press(Pad.A);
        Press(Pad.Menu); // Cancel without leaving the controls grid.
        Assert.False(_menu.Dirty);
        Press(Pad.A);
        Press(Pad.B);
        Assert.Equal(Pad.B, _settings.Controls[GameAction.Jump].Xbox);
        Assert.Equal(Pad.A, _settings.Controls[GameAction.Spell3].Xbox);
        Press(Pad.A);
        Press(Pad.DPadDown);
        Assert.Equal(Pad.DPadDown, _settings.Controls[GameAction.Jump].Xbox);
        Assert.Equal(Pad.B, _settings.Controls[GameAction.Down].Xbox);
        Press(Pad.X);
        Assert.Equal(Pad.None, _settings.Controls[GameAction.Jump].Xbox);
        Press(Pad.DPadUp);
        Press(Pad.A);
        Press(Pad.A); // Cancel is selected by default.
        Assert.Equal(Pad.None, _settings.Controls[GameAction.Jump].Xbox);
        Press(Pad.A);
        Press(Pad.DPadDown);
        Press(Pad.A);
        Assert.Equal(Pad.A, _settings.Controls[GameAction.Jump].Xbox);
        Assert.Equal(Pad.DPadDown, _settings.Controls[GameAction.Down].Xbox);
        Assert.Equal(PauseResult.SaveSettings, Press(Pad.B));
    }

    [Fact]
    public void ScaledMouseTargetsAllowRebindingAndDraggingTheVolumeToBothLimits()
    {
        PauseResult Click(float x, float y, MouseButtons button = MouseButtons.Left)
        {
            _input.Mouse.SetClientPosition(new(x, y));
            _input.SetMouseButton(button, true);
            var result = Step();
            _input.SetMouseButton(button, false);
            Step();
            return result;
        }

        Click(460, 398); // Settings
        Click(690, 145); // Jump on Xbox
        Press(Pad.RightThumb);
        Assert.Equal(Pad.RightThumb, _settings.Controls[GameAction.Jump].Xbox);
        Click(828, 145, MouseButtons.Right);
        Assert.Equal(Keys.None, _settings.Controls[GameAction.Jump].Key);
        Click(861, 54); // Audio tab
        _input.Mouse.SetClientPosition(new(640, 222));
        _input.SetMouseButton(MouseButtons.Left, true);
        Step();
        Assert.Equal(50, _settings.Audio.Master);
        _input.Mouse.SetClientPosition(new(110, 232));
        Step();
        Assert.Equal(0, _settings.Audio.Master);
        _input.Mouse.SetClientPosition(new(1240, 244));
        _input.SetMouseButton(MouseButtons.Left, false);
        Step();
        Assert.Equal(100, _settings.Audio.Master);
        Assert.Equal(PauseResult.SaveSettings, Click(940, 665));
    }

    [Fact]
    public void KeyboardChangesAudioLiveAndCanRestoreItIndependently()
    {
        Tap(Keys.Down);
        Tap(Keys.Enter);
        Tap(Keys.Delete);
        Tap(Keys.Tab);
        Tap(Keys.Down);
        Tap(Keys.Left);
        Assert.Equal(new AudioLevels(100, 95, 45), _settings.Audio);
        Tap(Keys.Down);
        for (var i = 0; i < 12; i++) Tap(Keys.Left);
        Assert.Equal(0, _settings.Audio.MusicGain);
        Tap(Keys.Down);
        Tap(Keys.Enter);
        Tap(Keys.Down);
        Tap(Keys.Enter);
        Assert.Equal(new AudioLevels(), _settings.Audio);
        Assert.Equal(Keys.None, _settings.Controls[GameAction.Jump].Key);
    }
}
