using App2d.Core;
using App2d.Core.Input;
using App2d.Views.Hud;

namespace App2d.Tests.Game;

/// <summary>A tick and a presented frame of the real game allocate nothing while nothing in particular happens.</summary>
[Collection("Graphics")]
public sealed class GameTickAllocationTests : IDisposable
{
    private readonly string _saves = Path.Combine(Path.GetTempPath(), "app2d-ticks-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void AQuietTickAndFrameAllocateNothing()
    {
        using var game = new SideScrollerGame(new GameOptions { SaveStore = new(Path.Combine(_saves, "save.json")), Silent = true });
        var input = new InputState();
        game.Camera.SetViewport(1280, 720);
        game.Initialize();
        var tick = 0L;
        var frame = 0L;
        var counting = false;
        int ticks = 0, quietTicks = 0, frames = 0, quietFrames = 0;

        void Step(int count)
        {
            for (var i = 0; i < count; i++)
            {
                tick++;
                var before = GC.GetAllocatedBytesForCurrentThread();
                game.Update(new FrameTime(1f / 120f, tick / 120.0, tick), input);
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                input.EndFrame();
                if (counting)
                {
                    ticks++;
                    if (allocated == 0) quietTicks++;
                }

                if (tick % 2 != 0) continue;
                frame++;
                before = GC.GetAllocatedBytesForCurrentThread();
                game.AdvancePresentation(new FrameTime(1f / 60f, frame / 60.0, frame));
                allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                if (counting)
                {
                    frames++;
                    if (allocated == 0) quietFrames++;
                }
            }
        }

        // Past the briefing, then the hero stands at the start of the level with its enemies awake around it.
        Step(4);
        input.SetKey(Keys.Enter, true);
        Step(2);
        input.SetKey(Keys.Enter, false);
        Assert.Equal(LevelScreen.Playing, game.Screen);
        Step(480);
        counting = true;
        Step(2400);

        // Now and then something does happen (the hero blinks, an enemy swings, a sound starts) and that tick may allocate.
        // The rest must not: code that allocated as a matter of course would do it in every one.
        Assert.True(quietTicks >= ticks * .85, $"Only {quietTicks} of {ticks} ticks allocated nothing.");
        Assert.True(quietFrames >= frames * .85, $"Only {quietFrames} of {frames} presented frames allocated nothing.");
    }

    public void Dispose()
    {
        if (Directory.Exists(_saves))
        {
            Directory.Delete(_saves, recursive: true);
        }
    }
}
