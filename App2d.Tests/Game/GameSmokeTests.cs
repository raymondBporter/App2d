using App2d.Core;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using App2d.Tests.Rendering;
using App2d.Views.Hero;
using App2d.Views.Hud;
using System.Globalization;
using System.Text;

namespace App2d.Tests.Game;

/// <summary>
/// Boots the real game without a window, plays the start of the campaign from scripted keys and draws it. The run is
/// deterministic, so two builds can be compared: set APP2D_SMOKE_DIR to a folder to get the frames as PNGs and a trace of
/// the player and enemies every twenty ticks.
/// </summary>
[Collection("Graphics")]
public sealed class GameSmokeTests : IDisposable
{
    private const int Width = 1280, Height = 720;
    private readonly string _saves = Path.Combine(Path.GetTempPath(), "app2d-smoke-" + Guid.NewGuid().ToString("N"));
    private readonly string? _output = Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory ? directory : null;

    [Fact]
    public void PauseMenuRemapsSavesAndResumesWithoutAdvancingTheWorld()
    {
        if (_output is not null) Directory.CreateDirectory(_output);
        using var graphics = new GraphicsTestContext();
        var paths = new UserDataLocations(_saves);
        var options = new GameOptions { SaveStore = new(paths.PlayerSave), Silent = true };
        using var game = new SideScrollerGame(options);
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        var input = new InputState();
        game.Camera.SetViewport(Width, Height);
        game.Initialize();
        var tick = 0L;

        void Step()
        {
            tick++;
            var time = new FrameTime(1f / 60, tick / 60d, tick);
            game.Update(time, input);
            game.AdvancePresentation(time);
            input.EndFrame();
        }

        void Pad(GamepadButton2D button)
        {
            input.SetGamepad(new(default, button, button, default) { IsConnected = true });
            Step();
            input.SetGamepad(new(default, default, default, button) { IsConnected = true });
            Step();
        }

        void Capture(string name)
        {
            using var target = RenderCapture2D.CreateTarget(graphics.Device, Width, Height);
            using (graphics.Device.UseRenderTarget(target, Color4b.Black))
            {
                renderer.BeginFrame(Width, Height);
                game.RenderFrame(renderer, new FrameTime(1f / 60, tick / 60d, tick));
                renderer.EndFrame();
            }
            if (_output is not null) target.SavePng(Path.Combine(_output, name + ".png"));
        }

        Pad(GamepadButton2D.A);
        for (var frame = 0; frame < 24; frame++) Step();
        var world = game.Session.World;
        var before = world.Tick;
        Pad(GamepadButton2D.Menu);
        Assert.Equal(LevelScreen.Paused, game.Screen);
        Assert.True(game.Session.Paused);
        Capture("pause");
        Pad(GamepadButton2D.DPadDown);
        Pad(GamepadButton2D.A);
        Capture("controls");
        Pad(GamepadButton2D.DPadDown); // Dash
        Pad(GamepadButton2D.A);
        Capture("binding");
        Pad(GamepadButton2D.X); // Swap dash with spell 1.
        Pad(GamepadButton2D.View);
        Assert.False(((ToolUi)game.ToolUi!).IsPaperDollOpen);
        Capture("controls-swapped");
        Pad(GamepadButton2D.RightShoulder);
        Pad(GamepadButton2D.DPadLeft);
        Pad(GamepadButton2D.DPadDown);
        Pad(GamepadButton2D.DPadLeft);
        Pad(GamepadButton2D.DPadDown);
        Pad(GamepadButton2D.DPadRight);
        Capture("audio");
        Pad(GamepadButton2D.B);
        Assert.Equal(before, world.Tick);
        Assert.False(File.Exists(paths.PlayerSave));
        Assert.True(File.Exists(paths.Settings));
        var saved = new SettingsStore(paths.Settings).Load();
        Assert.Equal(new AudioLevels(95, 95, 50), saved.Audio);
        Assert.Equal(GamepadButton2D.X, saved.Controls[GameAction.Dash].Xbox);
        Assert.Equal(GamepadButton2D.LeftShoulder, saved.Controls[GameAction.Spell1].Xbox);

        Pad(GamepadButton2D.Menu);
        Assert.Equal(LevelScreen.Playing, game.Screen);
        Assert.True(world.Tick > before);
        Assert.False(world.Player.CaptureState().Spells.IsCastingOffensive);
        Capture("hud-swapped");
        Pad(GamepadButton2D.LeftShoulder);
        Assert.True(world.Player.CaptureState().Spells.IsCastingOffensive);
        input.SetKey(Keys.Escape, true);
        Step();
        input.SetKey(Keys.Escape, false);
        Assert.Equal(LevelScreen.Paused, game.Screen);
        Pad(GamepadButton2D.DPadUp);
        Pad(GamepadButton2D.A);
        Capture("confirm-quit");
        Assert.False(game.ExitRequested);
        Pad(GamepadButton2D.B);
        Assert.False(game.ExitRequested);
        Pad(GamepadButton2D.A);
        Pad(GamepadButton2D.DPadDown);
        Pad(GamepadButton2D.A);
        Assert.True(game.ExitRequested);
    }

    [Fact]
    public void TheCampaignBootsPlaysAndDraws()
    {
        if (_output is not null)
        {
            Directory.CreateDirectory(_output);
        }

        using var graphics = new GraphicsTestContext();
        using var game = new SideScrollerGame(new GameOptions { SaveStore = new(Path.Combine(_saves, "save.json")), Silent = true });
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        var input = new InputState();
        var trace = new StringBuilder();
        game.Camera.SetViewport(Width, Height);
        game.Initialize();
        var tick = 0L;
        var frames = 0L;
        var world = game.Session.World;

        void Step(int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                tick++;
                game.Update(new FrameTime(World.TickSeconds, tick * (double)World.TickSeconds, tick), input);
                input.EndFrame();
                if (tick % 2 == 0)
                {
                    frames++;
                    game.AdvancePresentation(new FrameTime(1f / 60f, frames / 60.0, frames));
                }

                if (tick % 20 == 0)
                {
                    var player = world.Player;
                    var enemies = world.Level.Enemies.All;
                    trace.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{tick,5} pos=({player.Position.X:0.00},{player.Position.Y:0.00}) vel=({player.Body.LinearVelocity.X:0.00},{player.Body.LinearVelocity.Y:0.00}) hp={player.Health.Current} grounded={player.IsGrounded} enemiesAlive={enemies.Count(e => e.IsAlive)} enemyHp={string.Join(',', enemies.Select(e => e.Health.Current))}"));
                }
            }
        }

        // Draws the frame; with an output folder it is also kept as a PNG. Returns how many distinct colours it has when asked to count.
        int Capture(string name, bool count = false)
        {
            var time = new FrameTime(1f / 60f, frames / 60.0, frames);
            using var target = RenderCapture2D.CreateTarget(graphics.Device, Width, Height);
            using (graphics.Device.UseRenderTarget(target, Color4b.Black))
            {
                renderer.BeginFrame(Width, Height);
                game.RenderFrame(renderer, time);
                renderer.EndFrame();
            }

            if (_output is not null)
            {
                target.SavePng(Path.Combine(_output, name + ".png"));
            }

            if (!count)
            {
                return 0;
            }

            graphics.Device.SetRenderTarget(null);
            var pixels = new Color4b[Width * Height];
            target.GetData(pixels);
            return pixels.Distinct().Count();
        }

        void Tap(Keys key, int holdTicks = 2)
        {
            input.SetKey(key, true);
            Step(holdTicks);
            input.SetKey(key, false);
        }

        Step(4);
        Assert.Equal(LevelScreen.Briefing, game.Screen);
        Assert.Equal(0, world.Tick);
        Assert.True(Capture("00-briefing", count: true) > 100);
        Tap(Keys.Enter);
        Assert.Equal(LevelScreen.Playing, game.Screen);
        Step(30);
        Capture("01-start");
        world.Player.Face(-1);
        Tap(Keys.C);
        Step(12);
        Assert.True(world.Player.CaptureState().Spells.IsCastingOffensive);
        Capture("01-blast-cast");
        Step((int)MathF.Round(world.Setup.Spells.EnergyBoltSeconds / World.TickSeconds) - 14);
        Assert.Single(world.Player.CaptureState().Spells.EnergyBolts);
        Capture("01-blast-release");
        var start = world.Player.Position;
        input.SetKey(Keys.D, true);
        Step(120);
        Assert.True(world.Player.Position.X > start.X + 500, "Holding right should run the player along the trail.");
        Assert.NotNull(world.Respawn.CheckpointId);
        Assert.True(File.Exists(Path.Combine(_saves, "save.json")), "Passing the first lantern should save.");
        Capture("02-run");
        for (var swing = 0; swing < 12; swing++)
        {
            Tap(Keys.F);
            Step(19);
        }

        Assert.Contains(world.Level.Enemies.All, enemy => enemy.Health.Current < enemy.Health.Maximum); // Swinging on the way past hits someone.
        Capture("03-fight");
        Tap(Keys.Space, 15);
        Step(30);
        Capture("04-jump");
        for (var swing = 0; swing < 10; swing++)
        {
            Tap(Keys.F);
            Step(19);
            if (swing % 3 == 2)
            {
                Tap(Keys.Space, 20);
            }
        }

        Capture("05-later");
        input.SetKey(Keys.D, false);
        Tap(Keys.Q, 45);
        Step(15);
        Assert.True(Capture("06-shot", count: true) > 100);
        if (_output is not null)
        {
            File.WriteAllText(Path.Combine(_output, "trace.txt"), trace.ToString());
        }
    }

    /// <summary>
    /// Walks to the horse by the trailhead, gets on, rides, jumps, swings from the saddle and gets off. With APP2D_SMOKE_DIR
    /// set, the frames are kept as PNGs named ride-*.
    /// </summary>
    [Fact]
    public void TheHeroRidesTheHorseByTheTrailhead()
    {
        if (_output is not null)
        {
            Directory.CreateDirectory(_output);
        }

        using var graphics = new GraphicsTestContext();
        using var game = new SideScrollerGame(new GameOptions { SaveStore = new(Path.Combine(_saves, "save.json")), Silent = true });
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        var input = new InputState();
        game.Camera.SetViewport(Width, Height);
        game.Initialize();
        var tick = 0L;
        var frames = 0L;
        var world = game.Session.World;

        void Step(int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                tick++;
                game.Update(new FrameTime(World.TickSeconds, tick * (double)World.TickSeconds, tick), input);
                input.EndFrame();
                if (tick % 2 == 0)
                {
                    frames++;
                    game.AdvancePresentation(new FrameTime(1f / 60f, frames / 60.0, frames));
                }
            }
        }

        void Capture(string name)
        {
            if (_output is null) return;
            using var target = RenderCapture2D.CreateTarget(graphics.Device, Width, Height);
            using (graphics.Device.UseRenderTarget(target, Color4b.Black))
            {
                renderer.BeginFrame(Width, Height);
                game.RenderFrame(renderer, new FrameTime(1f / 60f, frames / 60.0, frames));
                renderer.EndFrame();
            }

            target.SavePng(Path.Combine(_output, name + ".png"));
        }

        void Tap(Keys key, int holdTicks = 2)
        {
            input.SetKey(key, true);
            Step(holdTicks);
            input.SetKey(key, false);
        }

        Step(4);
        Tap(Keys.Enter);
        Step(40);
        var horse = Assert.Single(world.Level.Mounts);
        Assert.Null(horse.Rider);
        Capture("ride-0-horse-waiting");
        Tap(Keys.E);
        Assert.Null(world.Player.Mount); // Too far away.
        input.SetKey(Keys.D, true);
        while (world.Player.Position.X < horse.Body.Position.X - 30 && tick < 400)
        {
            Step(1);
        }

        input.SetKey(Keys.D, false);
        Step(20);
        Tap(Keys.E);
        Assert.Same(horse, world.Player.Mount);
        Assert.Same(world.Player, horse.Rider);
        Step(30);
        Capture("ride-1-mounted");
        var start = world.Player.Position.X;
        input.SetKey(Keys.D, true);
        Step(12);
        Capture("ride-2-setting-off");
        Step(33);
        Capture("ride-3-gallop");
        Assert.True(world.Player.Position.X - start > world.Setup.Traversal.RunSpeed * .75f * 1.1f, "A rider covers more ground than a runner.");
        Assert.Equal(world.Player.Feet.X, horse.Feet.X, 1f);
        input.SetKey(Keys.D, false);
        Step(20);
        Tap(Keys.Space, 14);
        Capture("ride-4-jump");
        Step(50);
        Assert.True(world.Player.IsGrounded);
        Tap(Keys.F);
        Step(10);
        Capture("ride-5-swing");
        Step(30);
        // A thrown spear leaves the rider's hand, not where the hand would be on foot.
        world.Arsenal.EquipWeapons(new(WeaponId.ThrowingSpears, WeaponId.Sword));
        var lift = horse.Seat.Y - world.Player.Feet.Y - world.Arsenal.Director.Moves.Skeleton.Joints[(int)App2d.Cast.Skeletons.PersonSkeleton.Hips].Rest.Translation.Y * world.Arsenal.Director.Scale;
        Assert.True(lift > 10, "The saddle is well above where the hips are on foot.");
        WeaponThrown? thrown = null;
        input.SetKey(Keys.F, true);
        for (var i = 0; i < 120 && thrown is null; i++)
        {
            Step(1);
            thrown = world.Events.OfType<WeaponThrown>().FirstOrDefault();
        }

        input.SetKey(Keys.F, false);
        Assert.NotNull(thrown);
        // On foot the hand lets go a little above the middle of the body.
        var onFoot = world.Setup.Traversal.PlayerColliderSize.Y / 2;
        Assert.True(thrown.Position.Y - world.Player.Feet.Y > onFoot + lift, $"Thrown from {thrown.Position.Y - world.Player.Feet.Y} above the ground with a lift of {lift}.");
        Step(40);
        input.SetKey(Keys.A, true);
        Step(25);
        Capture("ride-6-turned-back");
        input.SetKey(Keys.A, false);
        Step(40);
        Tap(Keys.E);
        Assert.Null(world.Player.Mount);
        Assert.Null(horse.Rider);
        var left = horse.Body.Position;
        Step(60);
        Capture("ride-7-dismounted");
        Assert.Equal(left.X, horse.Body.Position.X, 1f);
        Assert.True(MathF.Abs(horse.Body.Position.Y - left.Y) < 8, "A horse left on the ground stays on it.");
    }

    /// <summary>
    /// Runs frames the way the window does, with the tool windows drawn over the game: the debug panel, the level editor
    /// toggled on and off, and a level restarted from the debug panel. Restarting must leave nothing of the old level behind.
    /// </summary>
    [Fact]
    public void TheEditorToolWindowsAndRestartRunOverTheLevel()
    {
        using var graphics = new GraphicsTestContext(width: Width, height: Height);
        var user = new UserDataLocations(_saves);
        var settings = new GameSettings();
        settings.Controls.Bind(GameAction.LeftWeapon, Keys.K);
        settings.Controls.Bind(GameAction.Spell1, GamepadButton2D.DPadDown);
        Assert.True(new SettingsStore(user.Settings).TrySave(settings));
        using var game = new SideScrollerGame(new GameOptions { SaveStore = new(user.PlayerSave), Silent = true });
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        using var surface = new FocusedSurface { Size = new(Width, Height) };
        using var target = RenderCapture2D.CreateTarget(graphics.Device, Width, Height);
        var tools = (ToolUi)game.ToolUi!;
        tools.Attach(surface);
        surface.GainFocus();
        var input = new InputState();
        game.Camera.SetViewport(Width, Height);
        game.Initialize();
        var tick = 0L;
        var frames = 0L;

        void Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                frames++;
                var time = new FrameTime(1f / 60f, frames / 60.0, frames);
                tools.BeginFrame(graphics.Device, time);
                input.SetToolCapture(tools.CaptureKeyboard, tools.CaptureMouse);
                for (var step = 0; step < 2; step++)
                {
                    tick++;
                    game.Update(new FrameTime(World.TickSeconds, tick * (double)World.TickSeconds, tick), input);
                    input.EndFrame();
                }

                game.AdvancePresentation(time);
                using (graphics.Device.UseRenderTarget(target, Color4b.Black))
                {
                    renderer.BeginFrame(Width, Height);
                    game.RenderFrame(renderer, time);
                    renderer.EndFrame();
                    tools.Render();
                }
            }
        }

        // A key reaches both the game's input and the tool windows, as it does from the real window.
        void Tap(Keys key)
        {
            surface.Press(key);
            input.SetKey(key, true);
            Frames(1);
            surface.Release(key);
            input.SetKey(key, false);
            Frames(1);
        }

        void SetPad(GamepadButton2D down = default, Vector2f stick = default, int count = 1)
        {
            var before = input.Gamepad.Down;
            input.SetGamepad(new(stick, down, down & ~before, before & ~down) { IsConnected = true });
            Frames(count);
        }

        void Pad(GamepadButton2D button, GamepadButton2D held = default)
        {
            SetPad(held | button);
            SetPad(held);
        }

        void CloseEquipmentAndAttack(bool withGamepad = false)
        {
            if (withGamepad) Pad(GamepadButton2D.B);
            else Tap(Keys.F7);
            Frames(3);
            Assert.False(tools.IsPaperDollOpen);
            Assert.False(input.IsKeyboardCapturedByUi);
            Tap(Keys.K); // Saved binding stays attached to the hand across gear changes.
        }

        // Dear ImGui holds the keyboard for its first couple of frames, until its empty fallback window goes away.
        Frames(6);
        var sceneAtStart = game.Scene.Count;
        var firstSession = game.Session;
        Assert.False(tools.CaptureKeyboard, "With no tool window in use the keyboard belongs to the game.");
        Tap(Keys.Enter);
        Assert.Equal(LevelScreen.Playing, game.Screen);
        Tap(Keys.Escape);
        Assert.Equal(LevelScreen.Paused, game.Screen);
        Tap(Keys.F7);
        Assert.False(tools.IsPaperDollOpen);
        Tap(Keys.Down);
        Tap(Keys.Enter);
        Tap(Keys.Enter);
        Tap(Keys.F7); // Reserved while assigning a key.
        Assert.False(tools.IsPaperDollOpen);
        Tap(Keys.Escape);
        Tap(Keys.Escape);
        Assert.Equal(LevelScreen.Paused, game.Screen);
        Tap(Keys.Escape);
        Assert.Equal(LevelScreen.Playing, game.Screen);
        Tap(Keys.F7);
        Assert.True(tools.IsPaperDollOpen);
        var pausedTick = game.Session.World.Tick;
        Frames(3);
        Assert.Equal(pausedTick, game.Session.World.Tick);
        input.SetGamepad(new(default, GamepadButton2D.View, GamepadButton2D.View, default));
        Frames(3);
        Assert.False(tools.IsPaperDollOpen);
        input.SetGamepad(new(default, GamepadButton2D.View, GamepadButton2D.View, default));
        Frames(3);
        Assert.True(tools.IsPaperDollOpen);
        if (_output is not null)
        {
            Directory.CreateDirectory(_output);
            target.SavePng(Path.Combine(_output, "07-equipment.png"));
        }
        Pad(GamepadButton2D.RightShoulder);
        if (_output is not null) target.SavePng(Path.Combine(_output, "07-spell-bindings.png"));
        Pad(GamepadButton2D.LeftShoulder);
        var wardrobe = game.Session.Wardrobe;
        var spearCell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Weapon?.Kind == WeaponId.Spear);
        var tickWhileEquipping = game.Session.World.Tick;
        var helmet = wardrobe.Inventory[0];
        const GamepadButton2D drag = GamepadButton2D.A;
        Color4b[] FirstIconPixels()
        {
            var pixels = new Color4b[44 * 44];
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(680, 159, 44, 44), pixels, 0, pixels.Length);
            return pixels;
        }

        // Grabbing the helmet off-center must leave it at exactly the same size and position.
        SetPad(stick: new(.5f, .4f));
        SetPad();
        var beforePickup = FirstIconPixels();
        SetPad(drag, count: 7);
        Assert.Equal(beforePickup, FirstIconPixels());
        SetPad(drag, Vector2f.UnitX, 3);
        SetPad(drag | GamepadButton2D.B);
        SetPad();
        Assert.True(tools.IsPaperDollOpen);
        Assert.Same(helmet, wardrobe.Inventory[0]);
        SetPad(drag);
        SetPad(drag, -Vector2f.UnitX, 3);
        SetPad();
        Assert.Same(helmet, wardrobe.Inventory[1]);

        void FromFirstCellToSpear()
        {
            for (var row = 0; row < spearCell / EquipmentState.Columns; row++)
                Pad(GamepadButton2D.DPadDown);
            for (var col = 0; col < spearCell % EquipmentState.Columns; col++)
                Pad(GamepadButton2D.DPadRight);
        }

        void DragSpearToArmor()
        {
            SetPad(drag);
            for (var col = 0; col <= spearCell % EquipmentState.Columns; col++) Pad(GamepadButton2D.DPadLeft, drag);
        }

        FromFirstCellToSpear();
        DragSpearToArmor();
        SetPad(); // An armor slot rejects the spear. Releasing leaves it in the inventory.
        Assert.Equal(WeaponId.Spear, wardrobe.Inventory[spearCell]?.Weapon?.Kind);
        for (var col = 0; col <= spearCell % EquipmentState.Columns; col++) Pad(GamepadButton2D.DPadRight);
        DragSpearToArmor();
        for (var row = 0; row < EquipmentState.Rows; row++) Pad(GamepadButton2D.DPadDown, drag);
        Pad(GamepadButton2D.DPadLeft, drag);
        if (_output is not null) target.SavePng(Path.Combine(_output, "07-equipment-drag.png"));
        SetPad();
        Assert.Equal(WeaponId.Sword, wardrobe.Inventory[spearCell]?.Weapon?.Kind);
        SetPad(drag);
        Pad(GamepadButton2D.DPadRight, drag);
        SetPad();
        Assert.Equal(new WeaponLoadout(WeaponId.ScavengedShell, WeaponId.Spear), wardrobe.Equipment.Weapons);
        SetPad(drag);
        Pad(GamepadButton2D.DPadLeft, drag);
        SetPad();
        Assert.Equal(tickWhileEquipping, game.Session.World.Tick);
        CloseEquipmentAndAttack(withGamepad: true);
        Assert.Equal(HeroCombat.SpearThrust, game.Session.PlayerState.Action.Swing);
        Frames(13);
        Assert.Single(game.Session.World.Arsenal.GetActiveAttackHitboxes());
        Tap(Keys.F7);
        FromFirstCellToSpear();
        Pad(GamepadButton2D.A);
        Pad(GamepadButton2D.A);
        Assert.Equal(WeaponId.Spear, wardrobe.Inventory[spearCell]?.Weapon?.Kind);
        CloseEquipmentAndAttack();
        Assert.Equal("attack", game.Session.PlayerState.Action.Swing);
        Tap(Keys.F7);
        Pad(GamepadButton2D.DPadLeft);
        Pad(GamepadButton2D.DPadLeft);
        for (var row = 0; row < EquipmentState.Rows; row++) Pad(GamepadButton2D.DPadDown);
        Pad(GamepadButton2D.X);
        Assert.Null(wardrobe.Equipped(EquipmentSlot.LeftWeapon));
        CloseEquipmentAndAttack();
        Assert.Equal(HeroCombat.LeftPunch, game.Session.PlayerState.Action.Swing);

        // Go straight from View to the physical mouse. Positions are on the scaled 1280 x 720 panel.
        Pad(GamepadButton2D.View);
        var firstCell = new Point(702, 181);
        var secondCell = new Point(775, 181);
        void MouseClick(Point start, Point end, MouseButtons button = MouseButtons.Left)
        {
            surface.PressMouse(start, button);
            Frames(1);
            surface.ReleaseMouse(end, button);
            Frames(2);
        }
        MouseClick(secondCell, firstCell);
        Assert.Same(helmet, wardrobe.Inventory[0]);
        MouseClick(firstCell, firstCell);
        MouseClick(firstCell, firstCell);
        Assert.Same(helmet, wardrobe.Equipped(EquipmentSlot.Head));
        var head = new Point(181, 172);
        MouseClick(head, head, MouseButtons.Right);
        Assert.Null(wardrobe.Equipped(EquipmentSlot.Head));
        var close = new Point(1085, 58);
        MouseClick(close, close);
        Assert.False(tools.IsPaperDollOpen);

        tools.DebugPanel.IsOpen = true;
        Frames(20);

        Tap(Keys.F1);
        Assert.True(game.Session.Paused, "The level waits while the editor is open.");
        var ticksWhileEditing = game.Session.World.Tick;
        Frames(10);
        Assert.Equal(ticksWhileEditing, game.Session.World.Tick);
        if (_output is not null)
        {
            Directory.CreateDirectory(_output);
            target.SavePng(Path.Combine(_output, "07-editor.png"));
        }

        Tap(Keys.F1);
        Assert.False(game.Session.Paused);
        Frames(10);
        Assert.True(game.Session.World.Tick > ticksWhileEditing);

        var restart = game.DebugPanel.Sections.SelectMany(section => section.Controls).OfType<App2d.Core.Hosting.DebugButton>().Single(button => button.Label == "Restart level");
        restart.Run();
        Assert.NotSame(firstSession, game.Session);
        Assert.Equal(LevelScreen.Briefing, game.Screen);
        Assert.Equal(0, game.Session.World.Tick);
        Frames(2);
        Assert.Equal(sceneAtStart, game.Scene.Count);
        Tap(Keys.Enter);
        Frames(30);
        Assert.True(game.Session.World.Tick > 0);
        tools.ReleaseDevice();
    }

    /// <summary>A control that can be told it has the keyboard, as the game's window does.</summary>
    private sealed class FocusedSurface : Control
    {
        public void GainFocus() => OnGotFocus(EventArgs.Empty);
        public void Press(Keys key) => OnKeyDown(new(key));
        public void Release(Keys key) => OnKeyUp(new(key));
        public void PressMouse(Point at, MouseButtons button) => OnMouseDown(new(button, 1, at.X, at.Y, 0));
        public void ReleaseMouse(Point at, MouseButtons button) => OnMouseUp(new(button, 1, at.X, at.Y, 0));
    }

    public void Dispose()
    {
        if (Directory.Exists(_saves))
        {
            Directory.Delete(_saves, recursive: true);
        }
    }
}
