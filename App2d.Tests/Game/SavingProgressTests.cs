using App2d.Core;
using App2d.Core.Hosting;
using App2d.Core.Input;
using App2d.Core.IO;
using App2d.Views.Hud;

namespace App2d.Tests.Game;

/// <summary>Progress is written beside the game. With a slow or broken disk none of it is lost without a word.</summary>
[Collection("Graphics")]
public sealed class SavingProgressTests : IDisposable
{
    private const int TicksPerSecond = 60;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "app2d-saving-" + Guid.NewGuid().ToString("N"));
    private readonly InputState _input = new();
    private long _tick;

    private string SaveFile => Path.Combine(_folder, "save.json");

    [Fact]
    public void TheLastSaveStaysWhenTheOneBeforeItIsSlow()
    {
        var disk = new SlowDisk();
        using var game = PlaySmallLevelThatSaves(disk.Write);
        var first = WalkToTheNextSavePoint(game);
        Assert.True(game.IsSaving);
        var second = WalkToTheNextSavePoint(game);
        Assert.NotEqual(first, second);
        Assert.True(SpinWait.SpinUntil(() => disk.Written == 2, TimeSpan.FromSeconds(10)));
        Assert.Equal(second, SavedPoint());
    }

    [Fact]
    public void ASaveIsWrittenBeforeAnotherWorldOpens()
    {
        using var game = PlaySmallLevelThatSaves(new SlowDisk().Write);
        var reached = WalkToTheNextSavePoint(game);
        Assert.True(game.IsSaving);
        game.OpenWorld(LevelFiles.Load(SmokeLevel.Write(Path.Combine(_folder, "other"))), isOpenedWorld: false, standAt: null);
        Assert.Equal(reached, SavedPoint());
    }

    [Fact]
    public void ASaveIsWrittenBeforeTheGameEnds()
    {
        long reached;
        using (var game = PlaySmallLevelThatSaves(new SlowDisk().Write))
        {
            reached = WalkToTheNextSavePoint(game);
            Assert.True(game.IsSaving);
        }

        Assert.Equal(reached, SavedPoint());
    }

    [Fact]
    public void AnErrorThatIsNoFileErrorSurfacesAfterTheGameHasPutEverythingAway()
    {
        var game = PlaySmallLevelThatSaves(static (_, _) => throw new InvalidOperationException("A mistake in the game."));
        WalkToTheNextSavePoint(game);
        Assert.Equal("A mistake in the game.", Assert.Throws<InvalidOperationException>(game.Dispose).Message);
        // The pictures are the last that the game lets go of.
        Assert.Throws<ObjectDisposedException>(() => game.Textures.Load("any.png"));
    }

    /// <summary>The message waits until the player can see it. It is the opened world, because no other that saves can be started again.</summary>
    [Fact]
    public void AFailedSaveIsShownAfterARestartAndNotBehindAMenu()
    {
        var disk = new SlowDisk { Error = new IOException("The disk is full.") };
        using var game = new SideScrollerGame(new GameOptions { SaveStore = new(SaveFile, disk.Write), Silent = true });
        Step(game, 1);
        Tap(game, Keys.Enter);
        WalkToTheNextSavePoint(game);
        Assert.True(game.IsSaving);

        game.DebugPanel.Sections.SelectMany(section => section.Controls).OfType<DebugButton>().Single(button => button.Label == "Restart level").Run();
        Assert.Equal(LevelScreen.Briefing, game.Screen);
        Step(game, 2 * TicksPerSecond);
        Assert.True(game.Session.ShowsFailedSave, "It ran out behind the briefing.");

        Tap(game, Keys.Enter);
        Tap(game, Keys.P);
        Assert.Equal(LevelScreen.Paused, game.Screen);
        Step(game, 2 * TicksPerSecond);
        Assert.True(game.Session.ShowsFailedSave, "It ran out behind the pause menu.");

        // Also when the old level had the message already and the player has not seen all of it.
        game.OpenWorld(LevelFiles.Load(SmokeLevel.Write(Path.Combine(_folder, "other"))), isOpenedWorld: false, standAt: null);
        Assert.True(game.Session.ShowsFailedSave, "It went with the old level.");
        Step(game, 2 * TicksPerSecond);
        Assert.False(game.Session.ShowsSaveResult);
    }

    public void Dispose() => SmokeLevel.Delete(_folder);

    /// <summary>Boots a small level and opens a copy of it with two save points, as the world whose progress is saved.</summary>
    private SideScrollerGame PlaySmallLevelThatSaves(Action<string, string> write)
    {
        var game = new SideScrollerGame(new GameOptions { Level = SmokeLevel.Write(Path.Combine(_folder, "first")), SaveStore = new(SaveFile, write), Silent = true });
        var level = SmokeLevel.Write(Path.Combine(_folder, "saved"));
        using (var database = LevelDatabase.Open(Path.Combine(_folder, "saved", "level.db")))
        {
            // Past the first one, and before the enemies.
            database.CreatePositionThing(new(database.CreateThingDefinition("save-point", "Second save point").DefinitionId, null, true, 500f, 34f));
        }

        game.OpenWorld(LevelFiles.Load(level), isOpenedWorld: true, standAt: null);
        return game;
    }

    private long? SavedPoint() => new SaveStore(SaveFile).TryLoad()?.SavePointId;

    private long WalkToTheNextSavePoint(SideScrollerGame game)
    {
        Assert.Equal(LevelScreen.Playing, game.Screen);
        var world = game.Session.World;
        var last = world.Respawn.CheckpointId;
        _input.SetKey(Keys.D, true);
        for (var tick = 0; tick < 600 && world.Respawn.CheckpointId == last; tick++)
        {
            Step(game, 1);
        }

        _input.SetKey(Keys.D, false);
        Assert.NotEqual(last, world.Respawn.CheckpointId);
        return world.Respawn.CheckpointId!.Value;
    }

    private void Tap(SideScrollerGame game, Keys key)
    {
        _input.SetKey(key, true);
        Step(game, 1);
        _input.SetKey(key, false);
        Step(game, 1);
    }

    private void Step(SideScrollerGame game, int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            _tick++;
            var time = new FrameTime(World.TickSeconds, _tick * (double)World.TickSeconds, _tick);
            game.Update(time, _input);
            _input.EndFrame();
            game.AdvancePresentation(time);
        }
    }

    /// <summary>A disk that is busy for half a second when it is first written to. A write that does not wait for its turn is through before that one.</summary>
    private sealed class SlowDisk
    {
        private readonly ManualResetEventSlim _overtaken = new();
        private int _started, _written;

        public Exception? Error { get; init; }
        public int Written => Volatile.Read(ref _written);

        public void Write(string path, string text)
        {
            var isFirst = Interlocked.Increment(ref _started) == 1;
            if (isFirst)
            {
                _overtaken.Wait(TimeSpan.FromSeconds(.5));
            }

            if (Error is not null)
            {
                throw Error;
            }

            AtomicFile.WriteAllText(path, text);
            Interlocked.Increment(ref _written);
            if (!isFirst)
            {
                _overtaken.Set();
            }
        }
    }
}
