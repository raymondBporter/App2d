using App2d.Core;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Tests.Rendering;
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
                game.Update(new FrameTime(1f / 120f, tick / 120.0, tick), input);
                input.EndFrame();
                if (tick % 2 == 0)
                {
                    frames++;
                    game.AdvancePresentation(new FrameTime(1f / 60f, frames / 60.0, frames));
                }

                if (tick % 20 == 0)
                {
                    var player = world.Player;
                    var enemies = world.Level.EnemySystem.All;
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
                renderer.BeginFrame(Width, Height, time);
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
        Step(60);
        Capture("01-start");
        var start = world.Player.Position;
        input.SetKey(Keys.D, true);
        Step(240);
        Assert.True(world.Player.Position.X > start.X + 500, "Holding right should run the player along the trail.");
        Assert.NotNull(world.Respawn.CheckpointId);
        Assert.True(File.Exists(Path.Combine(_saves, "save.json")), "Passing the first lantern should save.");
        Capture("02-run");
        var caveman = world.Level.EnemySystem.All.First();
        for (var swing = 0; swing < 12; swing++)
        {
            Tap(Keys.F);
            Step(38);
        }

        Assert.True(caveman.Health.Current < caveman.Health.Maximum, "Swinging on the way past should hit the first enemy.");
        Capture("03-fight");
        Tap(Keys.Space, 30);
        Step(60);
        Capture("04-jump");
        for (var swing = 0; swing < 10; swing++)
        {
            Tap(Keys.F);
            Step(38);
            if (swing % 3 == 2)
            {
                Tap(Keys.Space, 40);
            }
        }

        Capture("05-later");
        input.SetKey(Keys.D, false);
        Tap(Keys.Q, 90);
        Step(30);
        Assert.True(Capture("06-shot", count: true) > 100);
        if (_output is not null)
        {
            File.WriteAllText(Path.Combine(_output, "trace.txt"), trace.ToString());
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_saves))
        {
            Directory.Delete(_saves, recursive: true);
        }
    }
}
