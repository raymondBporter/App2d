using App2d.Core;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Input;
using App2d.Core.Tiles;
using App2d.Views.Hud;
using App2d.Views.Level;

namespace App2d.Tests.Game;

/// <summary>A tick and a presented frame of the real game allocate nothing while nothing in particular happens.</summary>
[Collection("Graphics")]
public sealed class GameTickAllocationTests : IDisposable
{
    private readonly string _saves = Path.Combine(Path.GetTempPath(), "app2d-ticks-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void AQuietTickAndFrameAllocateNothing()
    {
        using var game = new SideScrollerGame(new GameOptions { Level = SmokeLevel.Write(Path.Combine(_saves, "level")), SaveStore = new(Path.Combine(_saves, "save.json")), Silent = true });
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

    [Fact]
    public void LettingGoOfChunksAllocatesNothing()
    {
        var map = new EditableTileMap2D(640, 96, 32f, 32);
        using var terrain = new TerrainSource(map);
        using var vegetation = new VegetationView(terrain);

        // Walking to the right and jumping back, so that chunks are dropped on the way; the first round only warms up. A collection
        // in the middle counts what is left of this thread's buffer as allocated, so the least of the other rounds.
        var least = long.MaxValue;
        for (var round = 0; round < 6; round++)
        {
            var allocated = 0L;
            for (var x = 0; x < 640 * 32; x += 1024)
            {
                terrain.GetChunk(new(x / 1024, 0));
                vegetation.GetTrees(new(x / 1024, 0));
                var visible = Rect2f.Create(new(x, 0), new(x + 1000, 700));
                var before = GC.GetAllocatedBytesForCurrentThread();
                terrain.KeepNear(visible);
                terrain.KeepNear(visible);
                allocated += GC.GetAllocatedBytesForCurrentThread() - before;
            }

            least = round == 0 ? least : Math.Min(least, allocated);
        }

        Assert.Equal(0, least);
        Assert.InRange(terrain.CachedChunkCount, 1, 5);
        Assert.InRange(vegetation.CachedChunkCount, 1, 5);
    }

    public void Dispose() => SmokeLevel.Delete(_saves);
}
