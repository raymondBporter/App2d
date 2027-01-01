using App2d.Core;
using App2d.Core.Input;
using App2d.Core.IO;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using App2d.Core.Tiles;
using App2d.Rendering;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using App2d.Tests.Rendering;
using App2d.Views.Hero;
using App2d.Views.Hud;
using App2d.WorldGeneration;
using System.Globalization;
using System.Text;
using Pad = App2d.Core.Input.GamepadButton2D;

namespace App2d.Tests.Game;

/// <summary>
/// Boots the real game without a window, plays a small level and the opened world from scripted keys and draws them. The runs
/// are deterministic, so two builds can be compared: set APP2D_SMOKE_DIR to a folder to get the frames as PNGs and a trace of
/// the player and enemies every twenty ticks. The opened world belongs to whoever plays the game, so only one test looks at it,
/// and asks no more of it than any world gives.
/// </summary>
[Collection("Graphics")]
public sealed class GameSmokeTests : IDisposable
{
    private const int Width = 1280, Height = 720;
    /// <summary>Two tabs of the map editor. Its panel is wider on the World tab.</summary>
    private static readonly Point WorldTabButton = new(1062, 94), TilesTabButton = new(735, 94);
    private readonly string _saves = Path.Combine(Path.GetTempPath(), "app2d-smoke-" + Guid.NewGuid().ToString("N"));
    private readonly string? _output = Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory ? directory : null;
    private readonly SaveStore _store;

    public GameSmokeTests() => _store = new(Path.Combine(_saves, "save.json"));

    [Fact]
    public void TelekinesisUsesBumperAndRightStickInPlay()
    {
        using var run = new SmokeRun(new GameOptions { Level = SmokeLevel.Write(Path.Combine(_saves, "level")), SaveStore = _store }, _output);
        run.Step(4);
        run.Tap(Keys.Enter);
        run.Step(20);
        var session = run.Game.Session;
        Assert.Equal(SpellId.Telekinesis, session.Equipment.Spells[3]);
        Assert.NotEmpty(session.PlayerState.Spells.LooseRocks);
        run.Input.SetGamepad(new(default, Pad.RightShoulder, Pad.RightShoulder, default)
            { IsConnected = true, RightStick = new(.8f, .6f) });
        run.Step(18);
        Assert.Equal(LevelScreen.Playing, run.Game.Screen);
        var held = session.PlayerState.Spells.HeldRock;
        Assert.True(held.HasValue);
        Assert.True(held.Value.Position.Y > session.PlayerState.Position.Y + 30);
        run.Capture("telekinesis-aim");

        run.Input.SetGamepad(new(default, default, default, Pad.RightShoulder) { IsConnected = true });
        run.Step(4);
        var shot = Assert.Single(session.PlayerState.Spells.ThrownRocks);
        Assert.True(shot.Velocity.X > 0 && shot.Velocity.Y > 0);
        run.Capture("telekinesis-throw");
    }

    [Fact]
    public void CrossingBuysTwoHerbsAndBrewsTonicWithTheXboxWheel()
    {
        using var road = new RiverRoad();
        using var crossing = new CrossingGame(new CrossingOptions
        {
            Level = road.Manifest, SaveStore = _store, Silent = true
        });
        using var run = new SmokeRun(crossing, _output);

        void Tick(Vector2f stick, Pad press = Pad.None, int ticks = 1)
        {
            run.Input.SetGamepad(new(default, press, press, default) { IsConnected = true, RightStick = stick });
            run.Step(ticks);
        }

        Tick(default, Pad.A);
        Tick(default, ticks: 24);
        var session = crossing.Crossing;
        var pack = session.Village.Pack(0);
        run.Capture("crossing-hud");
        Tick(Vector2f.UnitY);
        Assert.True(run.Capture("crossing-trade", count: true) > 50);
        Tick(Vector2f.UnitY, Pad.RightTrigger, 15);
        Assert.Equal(1, pack.Count("leaf"));
        Tick(Vector2f.UnitY);
        Tick(Vector2f.UnitY, Pad.RightTrigger);
        Assert.Equal(2, pack.Count("leaf"));
        var brew = new Vector2f(-.7f, .7f);
        Tick(brew);
        Tick(brew, Pad.RightTrigger);
        Assert.Equal(1, pack.Count("tonic"));
        Tick(Vector2f.UnitY, Pad.RightShoulder);
        Tick(Vector2f.UnitY);
        Tick(Vector2f.UnitX, Pad.RightShoulder);
        run.Capture("crossing-powers");
        Tick(default);
        Tick(default, Pad.DPadLeft);
        run.Capture("crossing-pack");
        Tick(default, Pad.Menu);
        Tick(default, Pad.DPadDown);
        Tick(default);
        Tick(default, Pad.A);
        Tick(default, Pad.RightShoulder);
        run.Capture("crossing-bindings");
        Assert.Equal(LevelScreen.Paused, crossing.Screen);
    }

    [Fact]
    public void PauseMenuRemapsSavesAndResumesWithoutAdvancingTheWorld()
    {
        if (_output is not null) Directory.CreateDirectory(_output);
        using var graphics = new GraphicsTestContext();
        var paths = new UserDataLocations(_saves);
        var options = new GameOptions { Level = SmokeLevel.Write(Path.Combine(_saves, "level")), SaveStore = new(paths.PlayerSave), Silent = true };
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
    public void ALevelBootsPlaysAndDraws()
    {
        using var run = new SmokeRun(new GameOptions { Level = SmokeLevel.Write(Path.Combine(_saves, "level")), SaveStore = _store }, _output);
        var (game, world, input) = (run.Game, run.Game.Session.World, run.Input);

        run.Step(4);
        Assert.Equal(LevelScreen.Briefing, game.Screen);
        Assert.Equal(0, world.Tick);
        Assert.True(run.Capture("00-briefing", count: true) > 100);
        run.Tap(Keys.Enter);
        Assert.Equal(LevelScreen.Playing, game.Screen);
        run.Step(30);
        run.Capture("01-start");
        world.Player.Face(-1);
        run.Tap(Keys.C);
        run.Step(12);
        Assert.True(world.Player.CaptureState().Spells.IsCastingOffensive);
        run.Capture("01-blast-cast");
        run.Step((int)MathF.Round(world.Setup.Spells.EnergyBoltSeconds / World.TickSeconds) - 14);
        Assert.Single(world.Player.CaptureState().Spells.EnergyBolts.ToArray());
        run.Capture("01-blast-release");
        var start = world.Player.Position;
        input.SetKey(Keys.D, true);
        run.Step(120);
        Assert.True(world.Player.Position.X > start.X + 500, "Holding right should run the player along the trail.");
        Assert.NotNull(world.Respawn.CheckpointId);
        Assert.False(File.Exists(_store.Path), "A single level leaves the saved game alone.");
        run.Capture("02-run");
        for (var swing = 0; swing < 12; swing++)
        {
            run.Tap(Keys.F);
            run.Step(19);
        }

        Assert.Contains(world.Level.Enemies.All, enemy => enemy.Health.Current < enemy.Health.Maximum); // Swinging on the way past hits someone.
        run.Capture("03-fight");
        run.Tap(Keys.Space, 15);
        run.Step(30);
        run.Capture("04-jump");
        for (var swing = 0; swing < 10; swing++)
        {
            run.Tap(Keys.F);
            run.Step(19);
            if (swing % 3 == 2)
            {
                run.Tap(Keys.Space, 20);
            }
        }

        run.Capture("05-later");
        input.SetKey(Keys.D, false);
        run.Tap(Keys.Q, 45);
        run.Step(15);
        Assert.True(run.Capture("06-shot", count: true) > 100);
        run.WriteTrace("trace.txt");
    }

    /// <summary>
    /// The game as a player starts it: from the start of the opened world to its first save point, then down in a cave and up
    /// high. Where somebody has changed the world by hand there may be no floor and no save point, and then it only has to play.
    /// </summary>
    [Fact]
    public void OverworldDrawsEveryHabitatAtItsLandmark()
    {
        using var run = new SmokeRun(new GameOptions { Level = Path.Combine(LevelFiles.Root, "world-1", "world.json"), SaveStore = _store }, _output);
        run.Step(4);
        run.Tap(Keys.Enter);
        var session = run.Game.Session;
        foreach (var area in session.Asset.Plan!.Zones.DistinctBy(z => z.Recipe))
        {
            var save = Assert.Single(session.World.Level.SavePoints, p =>
                p.Spec.Position.X >= area.Left * WorldPlan.TileSize && p.Spec.Position.X < (area.Left + area.Width) * WorldPlan.TileSize);
            session.World.Travel(save.Spec.Position + new Vector2f(8 * WorldPlan.TileSize, 0));
            run.Step(40);
            Assert.True(session.World.Player.IsGrounded);
            Assert.True(run.Capture("area-" + area.Recipe, count: true) > 100);
        }
    }

    [Fact]
    public void TheOpenedWorldBootsPlaysAndDraws()
    {
        using var run = new SmokeRun(new GameOptions { SaveStore = _store }, _output);
        var world = run.Game.Session.World;
        using var database = LevelDatabase.OpenRead(run.Game.Session.Asset.Maps[0].DatabasePath);
        var asGenerated = database.LoadGeneratedZones().Where(zone => !zone.ChangedByHand).ToArray();
        run.Step(4);
        Assert.Equal(LevelScreen.Briefing, run.Game.Screen);
        Assert.True(run.Capture("opened-0-briefing", count: true) > 100);
        run.Tap(Keys.Enter);
        run.Step(30);
        Assert.True(world.Player.IsGrounded || !IsAsGenerated(world.Level.SpawnPoint));
        run.Capture("opened-1-start");
        run.Input.SetKey(Keys.D, true);
        while (world.Respawn.CheckpointId is null && run.Tick < 600)
        {
            run.Step(1);
        }

        run.Input.SetKey(Keys.D, false);
        WaitForSave(run);
        run.Step(30);
        PlayerSave? reached = world.Respawn.CheckpointId is { } point ? new(LevelFiles.OpenedWorld(LevelFiles.Root), point, world.Respawn.HitPoints) : null;
        Assert.Equal(reached, _store.TryLoad());
        Assert.True(reached is not null || !IsAsGenerated(world.Level.SpawnPoint));
        run.Capture("opened-2-save-point");

        // Every long cave and every long stretch up high has a save point.
        var saves = world.Level.SavePoints.Select(save => save.Spec.Position).OrderBy(save => save.Y).ToArray();
        foreach (var (name, save) in saves.Take(1).Select(save => ("cave", save)).Concat(saves.TakeLast(1).Select(save => ("high", save))))
        {
            world.Travel(save);
            run.Step(30);
            Assert.True((world.Player.IsGrounded && (world.Player.Position - save).Length() <= 4f) || !IsAsGenerated(save));
            Assert.True(run.Capture($"opened-3-{name}", count: true) > 100);
        }

        bool IsAsGenerated(Vector2f place) => Array.Exists(asGenerated, zone => (int)MathF.Floor(place.X / WorldPlan.TileSize) is var column && column >= zone.FirstColumn && column <= zone.LastColumn);
    }

    [Fact]
    public void ASaveFromAnotherWorldStartsAtTheStart()
    {
        var levels = Path.Combine(_saves, "levels");
        var opened = SmokeLevel.WriteOpened(levels);
        var options = new GameOptions { LevelsFolder = levels, SaveStore = _store, Silent = true };
        Assert.True(_store.TrySave(new("ember-crossing", 27, 1)));
        var file = File.ReadAllBytes(_store.Path);
        const int maximum = Roster.HeroHealth;
        long savePoint;
        using (var game = new SideScrollerGame(options))
        {
            Assert.Null(game.Session.World.Respawn.CheckpointId);
            Assert.Equal(maximum, game.Session.World.Player.Health.Current);
            savePoint = game.Session.World.Level.SavePoints[^1].Spec.ThingId;
        }

        Assert.Equal(file, File.ReadAllBytes(_store.Path));

        // It is the name that counts: a save point with that number does not help, and the same save of this world is used.
        foreach (var (level, expected) in new (string, long?)[] { ("ember-crossing", null), (opened, savePoint) })
        {
            Assert.True(_store.TrySave(new(level, savePoint, 1)));
            using var game = new SideScrollerGame(options);
            Assert.Equal(expected, game.Session.World.Respawn.CheckpointId);
            Assert.Equal(expected is null ? maximum : 1, game.Session.World.Player.Health.Current);
        }
    }

    /// <summary>
    /// Walks to the horse by the trailhead, gets on, rides, jumps, swings from the saddle and gets off. With APP2D_SMOKE_DIR
    /// set, the frames are kept as PNGs named ride-*.
    /// </summary>
    [Fact]
    public void TheHeroRidesTheHorseByTheTrailhead()
    {
        using var run = new SmokeRun(new GameOptions { Level = SmokeLevel.Write(Path.Combine(_saves, "level")), SaveStore = _store }, _output);
        var (world, input) = (run.Game.Session.World, run.Input);

        run.Step(4);
        run.Tap(Keys.Enter);
        run.Step(40);
        var horse = Assert.Single(world.Level.Mounts);
        Assert.Null(horse.Rider);
        run.Capture("ride-0-horse-waiting");
        run.Tap(Keys.E);
        Assert.Null(world.Player.Mount); // Too far away.
        input.SetKey(Keys.D, true);
        while (world.Player.Position.X < horse.Body.Position.X - 30 && run.Tick < 400)
        {
            run.Step(1);
        }

        input.SetKey(Keys.D, false);
        run.Step(20);
        run.Tap(Keys.E);
        Assert.Same(horse, world.Player.Mount);
        Assert.Same(world.Player, horse.Rider);
        run.Step(30);
        run.Capture("ride-1-mounted");
        var start = world.Player.Position.X;
        input.SetKey(Keys.D, true);
        run.Step(12);
        run.Capture("ride-2-setting-off");
        run.Step(33);
        run.Capture("ride-3-gallop");
        Assert.True(world.Player.Position.X - start > world.Setup.Traversal.RunSpeed * .75f * 1.1f, "A rider covers more ground than a runner.");
        Assert.Equal(world.Player.Feet.X, horse.Feet.X, 1f);
        input.SetKey(Keys.D, false);
        run.Step(20);
        run.Tap(Keys.Space, 14);
        run.Capture("ride-4-jump");
        run.Step(50);
        Assert.True(world.Player.IsGrounded);
        run.Tap(Keys.F);
        run.Step(10);
        run.Capture("ride-5-swing");
        run.Step(30);
        // A thrown spear leaves the rider's hand, not where the hand would be on foot.
        world.Arsenal.EquipWeapons(new(WeaponId.ThrowingSpears, WeaponId.Sword));
        var lift = horse.Seat.Y - world.Player.Feet.Y - world.Arsenal.Director.Moves.Skeleton.Joints[(int)PersonSkeleton.Hips].Rest.Translation.Y * world.Arsenal.Director.Scale;
        Assert.True(lift > 10, "The saddle is well above where the hips are on foot.");
        WeaponThrown? thrown = null;
        input.SetKey(Keys.F, true);
        for (var i = 0; i < 120 && thrown is null; i++)
        {
            run.Step(1);
            thrown = world.Events.OfType<WeaponThrown>().FirstOrDefault();
        }

        input.SetKey(Keys.F, false);
        Assert.NotNull(thrown);
        // On foot the hand lets go a little above the middle of the body.
        var onFoot = world.Setup.Traversal.PlayerColliderSize.Y / 2;
        Assert.True(thrown.Position.Y - world.Player.Feet.Y > onFoot + lift, $"Thrown from {thrown.Position.Y - world.Player.Feet.Y} above the ground with a lift of {lift}.");
        run.Step(40);
        input.SetKey(Keys.A, true);
        run.Step(25);
        run.Capture("ride-6-turned-back");
        input.SetKey(Keys.A, false);
        run.Step(40);
        run.Tap(Keys.E);
        Assert.Null(world.Player.Mount);
        Assert.Null(horse.Rider);
        var left = horse.Body.Position;
        run.Step(60);
        run.Capture("ride-7-dismounted");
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
        var user = new UserDataLocations(_saves);
        var settings = new GameSettings();
        settings.Controls.Bind(GameAction.LeftWeapon, Keys.K);
        settings.Controls.Bind(GameAction.Spell1, GamepadButton2D.DPadDown);
        Assert.True(new SettingsStore(user.Settings).TrySave(settings));
        using var run = new WindowRun(new GameOptions { Level = SmokeLevel.Write(Path.Combine(_saves, "level")), SaveStore = new(user.PlayerSave), Silent = true }, Width, Height);
        var (game, tools, input, surface, target) = (run.Game, run.Tools, run.Input, run.Surface, run.Target);

        void Frames(int count) => run.Frames(count);

        void Tap(Keys key) => run.Tap(key);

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
        Assert.Equal(new WeaponLoadout(WeaponId.RoundShield, WeaponId.Spear), wardrobe.Equipment.Weapons);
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
    }

    /// <summary>The World tab over a small generated world: a click on its picture leads there, and a zone is made again under the open editor.</summary>
    [Fact]
    public void TheWorldTabDrawsTravelsAndRerolls()
    {
        using var run = new WindowRun(new GameOptions { Level = WriteSmallWorld(), SaveStore = _store, Silent = true }, Width, Height);
        var (game, tab, tools) = (run.Game, run.Tools.WorldTab, run.Game.WorldTools);
        run.Tap(Keys.Enter);
        run.Tap(Keys.F1);
        Assert.True(game.Editor.IsActive);

        // A tile in the sky of the first zone. The key takes it back, and then there is another one that could be taken back.
        var (x, y) = PaintATile(run);
        run.Tap(Keys.Control | Keys.Z);
        Assert.False(Map().IsSolid(x, y));
        PaintATile(run);

        run.Click(WorldTabButton);
        Assert.Equal(EditorMode.World, game.Editor.Mode);
        var area = tab.PictureArea;
        Assert.Equal(800f / 3f / 900f, area.Width / area.Height, 0.01f);
        Save("world-tab-0-idle");

        // Into the rock of the first zone, far from the start.
        var spot = new Point((int)(area.Left + (area.Width * 0.8f)), (int)(area.Top + (area.Height * 0.2f)));
        var wanted = WorldPicture.TileAt((spot.X - area.Left) / area.Width, (spot.Y - area.Top) / area.Height, Map().Width, Map().Height);
        run.Click(spot);
        Assert.Equal((true, EditorMode.World), (game.Editor.IsActive, game.Editor.Mode));
        AssertStandsNear(wanted);
        Assert.Equal(0, tools.Zone);
        Save("world-tab-1-travelled");

        // The tile is lost, so the tab asks first.
        run.Click(new(762, (int)area.Bottom + 72));
        Assert.Null(tools.Busy);
        Save("world-tab-2-warning");
        var (session, before) = (game.Session, Cells());
        var stood = game.Session.World.Player.Position / WorldPlan.TileSize;
        run.Click(new(762, (int)area.Bottom + 107));
        Assert.NotNull(tools.Busy);
        WaitForWork(run);
        Assert.Equal("Zone 1 is new.", tools.Message);
        run.Frames(2);
        Assert.NotSame(session, game.Session);
        Assert.Equal((true, EditorMode.World), (game.Editor.IsActive, game.Editor.Mode));
        AssertStandsNear(new((int)stood.X, (int)stood.Y));
        Assert.False(Map().IsSolid(x, y));
        var after = Cells();
        Assert.NotEqual(before, after);
        Save("world-tab-3-rerolled");

        // The old tiles do not come back, neither here nor where tiles are undone.
        run.Tap(Keys.Control | Keys.Z);
        run.Click(TilesTabButton);
        Assert.Equal(EditorMode.Tiles, game.Editor.Mode);
        run.Tap(Keys.Control | Keys.Z);
        Assert.Equal(after, Cells());
        using (var database = LevelDatabase.OpenRead(game.Session.Asset.Maps[0].DatabasePath))
        {
            Assert.Equal(after, Cells(database.Load()));
        }

        run.Tap(Keys.F1);
        run.Frames(30);
        Assert.True(game.Session.World.Player.IsGrounded);
        Assert.False(File.Exists(_store.Path));

        EditableTileMap2D Map() => game.Session.Asset.Maps[0].TileMap;

        TileCell2D[] Cells(EditableTileMap2D? map = null) => [.. from column in Enumerable.Range(0, Map().Width) from row in Enumerable.Range(0, Map().Height) select (map ?? Map()).GetTile(column, row)];

        void AssertStandsNear(Vector2i tile)
        {
            var player = game.Session.World.Player;
            Assert.True(player.IsGrounded);
            Assert.InRange(((player.Position / WorldPlan.TileSize) - new Vector2f(tile.X + 0.5f, tile.Y + 0.5f)).Length(), 0f, 40f);
        }

        void Save(string name)
        {
            if (_output is not null)
            {
                Directory.CreateDirectory(_output);
                run.Target.SavePng(Path.Combine(_output, name + ".png"));
            }
        }
    }

    /// <summary>New enemies cannot be taken back, so a zone that was changed by hand is named first, wherever the player is.</summary>
    [Fact]
    public void ReplacingAllEnemiesAsksWhenAnotherZoneIsChanged()
    {
        const string AboutAll = "You changed zone 1 by hand. Enemies you placed stay. Ones you deleted may come back nearby.", AboutGround = "Your changes in this zone will be lost.";
        using var run = new WindowRun(new GameOptions { Level = WriteSmallWorld(), SaveStore = _store, Silent = true }, Width, Height);
        var (tab, tools) = (run.Tools.WorldTab, run.Game.WorldTools);
        run.Tap(Keys.Enter);
        run.Tap(Keys.F1);
        var (x, y) = PaintATile(run);
        run.Click(WorldTabButton);
        var area = tab.PictureArea;
        Point rerollGround = new(762, (int)area.Bottom + 72), rerollAll = new(772, (int)area.Bottom + 142), rerollAllAnyway = new(772, (int)area.Bottom + 202), cancel = new(858, (int)area.Bottom + 202);
        GoTo(0.5f, 0.86f);
        Assert.Equal((1, true, false), (tools.Zone, tools.IsChangedByHand(0), tools.IsChangedByHand(1)));

        run.Click(rerollAll);
        Assert.Equal((AboutAll, null), (tab.QuestionText, tools.Busy));
        run.Click(cancel);
        Assert.Equal((null, null), (tab.QuestionText, tools.Busy));

        // In the zone itself the ground has a question too. There is one at a time.
        GoTo(0.8f, 0.2f);
        Assert.Equal(0, tools.Zone);
        foreach (var (button, question) in new[] { (rerollGround, AboutGround), (rerollAll, AboutAll), (rerollGround, AboutGround), (rerollAll, AboutAll) })
        {
            run.Click(button);
            Assert.Equal((question, null), (tab.QuestionText, tools.Busy));
        }

        run.Click(rerollAllAnyway);
        Assert.NotNull(tools.Busy);
        Assert.Null(tab.QuestionText);
        WaitForWork(run);
        Assert.Equal("Every zone has new enemies.", tools.Message);
        Assert.True(run.Game.Session.Asset.Maps[0].TileMap.IsSolid(x, y));

        void GoTo(float u, float v) => run.Click(new((int)(area.Left + (area.Width * u)), (int)(area.Top + (area.Height * v))));
    }

    /// <summary>The tab opens all the same, without a picture, and looks at the map again the next time.</summary>
    [Fact]
    public void TheWorldTabOpensWhenTheMapCannotBeRead()
    {
        var level = WriteSmallWorld();
        using var run = new WindowRun(new GameOptions { Level = level, SaveStore = _store, Silent = true }, Width, Height);
        var (tab, tools) = (run.Tools.WorldTab, run.Game.WorldTools);
        run.Tap(Keys.Enter);
        run.Tap(Keys.F1);
        // SQLite takes this for a change that was not finished, and another program holds it, so that it cannot be taken back.
        var journal = Path.Combine(Path.GetDirectoryName(level)!, "level.db-journal");
        File.WriteAllText(journal, "Not finished.");
        using (new FileStream(journal, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            run.Click(WorldTabButton);
            Assert.StartsWith("SQLite Error ", tools.Message, StringComparison.Ordinal);
            Assert.True(tools.IsProblem);
            Assert.Equal(default, tab.PictureArea);
        }

        File.Delete(journal);
        run.Click(TilesTabButton);
        run.Click(WorldTabButton);
        Assert.Equal((false, ""), (tools.IsProblem, tools.Message));
        Assert.True(tab.PictureArea.Width > 0f);
    }

    /// <summary>Paints a tile in the sky near the start of the world, and tells which one.</summary>
    private static (int X, int Y) PaintATile(WindowRun run)
    {
        run.Input.Mouse.SetClientPosition(new(500, 100));
        run.Input.SetMouseButton(MouseButtons.Left, true);
        run.Frames(1);
        Assert.True(run.Game.Editor.TryGetHoveredTile(out var x, out var y));
        run.Input.SetMouseButton(MouseButtons.Left, false);
        run.Frames(1);
        Assert.True(run.Game.Session.Asset.Maps[0].TileMap.IsSolid(x, y));
        return (x, y);
    }

    private static void WaitForWork(WindowRun run)
    {
        for (var frame = 0; frame < 10_000 && run.Game.WorldTools.Busy is not null; frame++)
        {
            run.Frames(1);
        }

        Assert.Null(run.Game.WorldTools.Busy);
    }

    /// <summary>
    /// A world that was only tried must not take the place of the progress in the one that the game opens. And the disk may take
    /// longer than a frame: the player runs on meanwhile.
    /// </summary>
    [Fact]
    public void OnlyTheOpenedWorldSavesProgressAndNobodyWaitsForTheDisk()
    {
        var levels = Path.Combine(_saves, "levels");
        var opened = SmokeLevel.WriteOpened(levels);
        using var disk = new ManualResetEventSlim();
        var store = new SaveStore(_store.Path, (path, text) =>
        {
            Assert.True(disk.Wait(TimeSpan.FromSeconds(10)), "The game waited for the disk.");
            AtomicFile.WriteAllText(path, text);
        });
        using var run = new SmokeRun(new GameOptions { LevelsFolder = levels, SaveStore = store }, _output);
        run.Step(4);
        run.Tap(Keys.Enter);

        run.Game.OpenWorld(LevelFiles.Load(WriteSmallWorld()), isOpenedWorld: false, standAt: null);
        WalkToTheFirstSavePoint();
        Assert.False(run.Game.IsSaving);
        Assert.False(run.Game.Session.ShowsSaveResult, "Nothing was saved, so nothing may say so.");

        // As after "Keep this world", which opens the copy among the levels.
        run.Game.OpenWorld(LevelFiles.Load(opened, levels), isOpenedWorld: true, standAt: null);
        WalkToTheFirstSavePoint();
        run.Step(10);
        Assert.True(run.Game.IsSaving);
        Assert.False(run.Game.Session.ShowsSaveResult, "It is not saved yet.");
        disk.Set();
        WaitForSave(run);
        run.Step(1);
        Assert.Equal(opened, _store.TryLoad()?.Level);
        Assert.True(run.Game.Session.ShowsSaveResult);

        void WalkToTheFirstSavePoint()
        {
            Assert.Equal(LevelScreen.Playing, run.Game.Screen);
            var world = run.Game.Session.World;
            Assert.Null(world.Respawn.CheckpointId);
            run.Input.SetKey(Keys.D, true);
            for (var tick = 0; tick < 600 && world.Respawn.CheckpointId is null; tick++)
            {
                run.Step(1);
            }

            run.Input.SetKey(Keys.D, false);
            Assert.NotNull(world.Respawn.CheckpointId);
        }
    }

    /// <summary>The game stands still meanwhile, so that every run has the same ticks. It says that it has saved in the next one.</summary>
    private static void WaitForSave(SmokeRun run) => Assert.True(SpinWait.SpinUntil(() => !run.Game.IsSaving, TimeSpan.FromSeconds(10)));

    /// <summary>A generated world of two zones in a folder of its own.</summary>
    private string WriteSmallWorld()
    {
        var folder = Path.Combine(_saves, "world");
        WorldFolder.Write(folder, WorldGenerator.Create(7, LevelFiles.HeroTraversal(), zoneCount: 2));
        return Path.Combine(folder, "world.json");
    }

    /// <summary>The real game without a window, played tick by tick from scripted keys. Every second tick is followed by a presented frame.</summary>
    private sealed class SmokeRun : IDisposable
    {
        private readonly GraphicsTestContext _graphics = new();
        private readonly Renderer2D _renderer;
        private readonly StringBuilder _trace = new();
        private readonly string? _output;
        private readonly bool _ownsGame;
        private long _frames;

        /// <param name="output">Where to keep drawn frames as PNGs, or null to keep none.</param>
        public SmokeRun(GameOptions options, string? output)
            : this(new SideScrollerGame(options with { Silent = true }), output, ownsGame: true) { }

        public SmokeRun(SideScrollerHost game, string? output, bool ownsGame = false)
        {
            _output = output;
            _ownsGame = ownsGame;
            if (output is not null)
            {
                Directory.CreateDirectory(output);
            }

            Host = game;
            _renderer = new(Host.Camera, _graphics.Device);
            Host.Camera.SetViewport(Width, Height);
            Host.Initialize();
        }

        public SideScrollerHost Host { get; }
        public SideScrollerGame Game => (SideScrollerGame)Host;
        public InputState Input { get; } = new();
        public long Tick { get; private set; }

        public void Step(int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                Tick++;
                Host.Update(new FrameTime(World.TickSeconds, Tick * (double)World.TickSeconds, Tick), Input);
                Input.EndFrame();
                if (Tick % 2 == 0)
                {
                    _frames++;
                    Host.AdvancePresentation(Frame);
                }

                if (Tick % 20 == 0)
                {
                    var player = Host.Session.World.Player;
                    var enemies = Host.Session.World.Level.Enemies.All;
                    _trace.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{Tick,5} pos=({player.Position.X:0.00},{player.Position.Y:0.00}) vel=({player.Body.LinearVelocity.X:0.00},{player.Body.LinearVelocity.Y:0.00}) hp={player.Health.Current} grounded={player.IsGrounded} enemiesAlive={enemies.Count(e => e.IsAlive)} enemyHp={string.Join(',', enemies.Select(e => e.Health.Current))}"));
                }
            }
        }

        public void Tap(Keys key, int holdTicks = 2)
        {
            Input.SetKey(key, true);
            Step(holdTicks);
            Input.SetKey(key, false);
        }

        /// <summary>Draws the frame. Returns how many distinct colours it has when asked to count.</summary>
        public int Capture(string name, bool count = false)
        {
            using var target = RenderCapture2D.CreateTarget(_graphics.Device, Width, Height);
            using (_graphics.Device.UseRenderTarget(target, Color4b.Black))
            {
                _renderer.BeginFrame(Width, Height);
                Host.RenderFrame(_renderer, Frame);
                _renderer.EndFrame();
            }

            if (_output is not null)
            {
                target.SavePng(Path.Combine(_output, name + ".png"));
            }

            if (!count)
            {
                return 0;
            }

            _graphics.Device.SetRenderTarget(null);
            var pixels = new Color4b[Width * Height];
            target.GetData(pixels);
            return pixels.Distinct().Count();
        }

        public void WriteTrace(string name)
        {
            if (_output is not null)
            {
                File.WriteAllText(Path.Combine(_output, name), _trace.ToString());
            }
        }

        private FrameTime Frame => new(1f / 60f, _frames / 60.0, _frames);

        public void Dispose()
        {
            _renderer.Dispose();
            if (_ownsGame) Host.Dispose();
            _graphics.Dispose();
        }
    }

    public void Dispose() => SmokeLevel.Delete(_saves);
}
