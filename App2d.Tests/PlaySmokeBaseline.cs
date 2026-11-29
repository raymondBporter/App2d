using App2d.Core;
using App2d.Core.Hosting;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Gameplay.Simulation;
using App2d.Persistence;
using App2d.Rendering;
using App2d.Tests.Rendering;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace App2d.Tests;

/// <summary>Temporary: records a scripted run of the campaign (positions and PNG frames) so a refactor can be compared against it. Runs only when APP2D_SMOKE_DIR is set.</summary>
[Collection("Graphics")]
public sealed class PlaySmokeBaseline
{
    [Fact]
    public void Record()
    {
        var directory = Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR");
        if (string.IsNullOrWhiteSpace(directory))
        {
            return;
        }

        Directory.CreateDirectory(directory);
        var savePath = Path.Combine(directory, "save.json");
        File.Delete(savePath);
        using var graphics = new GraphicsTestContext();
        var game = (SideScrollerGame)Activator.CreateInstance(typeof(SideScrollerGame), BindingFlags.Instance | BindingFlags.NonPublic, null, [null, true, false, new PlayerSaveStore2D(savePath)], CultureInfo.InvariantCulture)!;
        using var owned = game;
        foreach (var section in game.DebugPanel.Sections)
        {
            foreach (var control in section.Controls)
            {
                if (control is DebugSlider slider && slider.Label.Contains("volume", StringComparison.OrdinalIgnoreCase))
                {
                    slider.Set(0);
                }
            }
        }

        var simulation = (SideScrollerSimulation2D)typeof(SideScrollerGame).GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        var input = new InputState();
        var trace = new StringBuilder();
        const int width = 1280, height = 720;
        game.Camera.SetViewport(width, height);
        game.Initialize();
        var tick = 0L;
        var frames = 0L;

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
                    var player = simulation.Player;
                    var enemies = simulation.Level.EnemySystem.Combatants;
                    trace.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{tick,5} pos=({player.Position.X:0.00},{player.Position.Y:0.00}) vel=({player.Body.LinearVelocity.X:0.00},{player.Body.LinearVelocity.Y:0.00}) hp={player.Health.Current} grounded={player.IsGrounded} enemiesAlive={enemies.Count(e => e.IsAlive)} enemyHp={string.Join(',', enemies.Select(e => e.Health.Current))}"));
                }
            }
        }

        void Capture(string name) => RenderCapture2D.SavePng(graphics.Device, width, height, Path.Combine(directory, name + ".png"), Color4b.Black, () =>
        {
            renderer.BeginFrame(width, height, new FrameTime(1f / 60f, frames / 60.0, frames));
            game.RenderFrame(renderer, new FrameTime(1f / 60f, frames / 60.0, frames));
            renderer.EndFrame();
        });

        void Tap(Keys key, int holdTicks = 2)
        {
            input.SetKey(key, true);
            Step(holdTicks);
            input.SetKey(key, false);
        }

        Step(4);
        Capture("00-briefing");
        Tap(Keys.Enter);
        Step(60);
        Capture("01-start");
        input.SetKey(Keys.D, true);
        Step(240);
        Capture("02-run");
        for (var swing = 0; swing < 12; swing++)
        {
            Tap(Keys.F);
            Step(38);
        }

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
        Capture("06-shot");
        File.WriteAllText(Path.Combine(directory, "trace.txt"), trace.ToString());
    }
}
