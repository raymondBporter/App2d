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
    private const float TestAutosaveSeconds = 0.5f;
    private const int AutosaveTicks = 30;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "app2d-saving-" + Guid.NewGuid().ToString("N"));
    private readonly InputState _input = new();
    private long _tick;

    private string SaveFile => Path.Combine(_folder, "save.json");

    [Fact]
    public void TheLastSaveStaysWhenTheOneBeforeItIsSlowWithoutBlockingTheGame()
    {
        using var disk = new HeldDisk();
        using var game = PlaySmallWorldThatSaves(disk.Write);
        var firstX = WalkAndTriggerAutosave(game);
        Assert.True(disk.WaitUntilStarted());
        Assert.True(game.IsSaving);

        // Keep moving and trigger another autosave while the disk is still stuck on the first write:
        // the game thread must not block, and the newer snapshot must be written once the disk frees up.
        var secondX = WalkAndTriggerAutosave(game);
        Assert.True(secondX > firstX + 50f);
        Assert.Equal(0, disk.Written);

        disk.Release();
        Assert.True(SpinWait.SpinUntil(() => disk.Written == 2, HeldDisk.Patience));
        Assert.InRange(SavedPositionX()!.Value, secondX - 20f, secondX + 20f);
    }

    [Fact]
    public void ASaveIsWrittenBeforeAnotherWorldOpens()
    {
        using var disk = new HeldDisk();
        using var game = PlaySmallWorldThatSaves(disk.Write);
        var reachedX = WalkAndTriggerAutosave(game);
        disk.LetGoWhenAwaitedBy(game);
        game.OpenWorld(LevelFiles.Load(SmokeLevel.Write(Path.Combine(_folder, "other"))), isOpenedWorld: false, standAt: null);
        Assert.InRange(SavedPositionX()!.Value, reachedX - 20f, reachedX + 20f);
        Assert.True(disk.WasAwaited);
    }

    [Fact]
    public void ASaveIsWrittenBeforeTheGameEnds()
    {
        using var disk = new HeldDisk();
        float reachedX;
        using (var game = PlaySmallWorldThatSaves(disk.Write))
        {
            reachedX = WalkAndTriggerAutosave(game);
            disk.LetGoWhenAwaitedBy(game);
        }

        Assert.InRange(SavedPositionX()!.Value, reachedX - 20f, reachedX + 20f);
        Assert.True(disk.WasAwaited);
    }

    [Fact]
    public void AnErrorThatIsNoFileErrorSurfacesAfterTheGameHasPutEverythingAway()
    {
        var game = PlaySmallWorldThatSaves(static (_, _) => throw new InvalidOperationException("A mistake in the game."));
        WalkAndTriggerAutosave(game);
        Assert.Equal("A mistake in the game.", Assert.Throws<InvalidOperationException>(game.Dispose).Message);
        // The pictures are the last that the game lets go of.
        Assert.Throws<ObjectDisposedException>(() => game.Textures.Load("any.png"));
    }

    /// <summary>The message waits until the player can see it.</summary>
    [Fact]
    public void AFailedSaveIsShownAfterARestartAndNotBehindAMenu()
    {
        using var disk = new HeldDisk { Error = new IOException("The disk is full.") };
        using var game = PlaySmallWorldThatSaves(disk.Write);
        WalkAndTriggerAutosave(game);
        disk.LetGoWhenAwaitedBy(game);
        game.DebugPanel.Sections.SelectMany(section => section.Controls).OfType<DebugButton>().Single(button => button.Label == "Restart level").Run();
        Assert.True(disk.WasAwaited);
        Assert.Equal(LevelScreen.Briefing, game.Screen);
        Step(game, 2 * TicksPerSecond);
        Assert.True(game.Session.ShowsFailedSave, "It ran out behind the briefing.");

        Tap(game, Keys.Enter);
        TapViewButton(game);
        Assert.True(((ToolUi)game.ToolUi!).IsPaperDollOpen);
        Step(game, 2 * TicksPerSecond);
        Assert.True(game.Session.ShowsFailedSave, "It ran out behind the equipment screen.");
        TapViewButton(game);
        Assert.False(((ToolUi)game.ToolUi!).IsPaperDollOpen);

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

    [Fact]
    public void TheWayBackToTheOpenedWorldGoesOnFromTheAutosavedPosition()
    {
        using var game = PlaySmallWorldThatSaves(AtomicFile.WriteAllText);
        var savedX = WalkAndTriggerAutosave(game);
        Assert.True(SpinWait.SpinUntil(() => !game.IsSaving, HeldDisk.Patience));

        TryAnotherWorldAndGoBack(game);

        Assert.True(game.Session.World.ResumedFromSave);
        Assert.InRange(game.Session.PlayerState.Position.X, savedX - 20f, savedX + 20f);
        Tap(game, Keys.F1);
        Step(game, TicksPerSecond / 2);
        Assert.InRange(game.Session.PlayerState.Position.X, savedX - 20f, savedX + 20f);
        Assert.True(game.Session.World.Player.IsGrounded);
        Assert.False(game.IsSaving);
    }

    [Fact]
    public void QuittingAndReloadingWhileDeadResumesAsAGhostAtDeathPosition()
    {
        var levels = Path.Combine(_folder, "levels");
        SmokeLevel.WriteOpened(levels);
        var options = new GameOptions
        {
            LevelsFolder = levels,
            SaveStore = new(SaveFile, AtomicFile.WriteAllText),
            Silent = true,
            AutosaveIntervalSeconds = TestAutosaveSeconds
        };

        float deathX;
        using (var game = new SideScrollerGame(options))
        {
            Step(game, 1);
            Tap(game, Keys.Enter);
            _input.SetKey(Keys.D, true);
            Step(game, 45);
            _input.SetKey(Keys.D, false);
            Assert.True(game.Session.World.Player.TakeDamage(game.Session.World.Player.Health.Maximum, Vector2f.Zero));
            Step(game, 2);
            Assert.True(game.Session.PlayerState.IsGhost);
            deathX = game.Session.PlayerState.Position.X;
        }

        var loaded = new SaveStore(SaveFile).TryLoad();
        Assert.NotNull(loaded);
        Assert.True(loaded.IsGhost);
        Assert.Equal(0, loaded.HitPoints);

        using (var resumed = new SideScrollerGame(options))
        {
            Assert.True(resumed.Session.World.ResumedFromSave);
            Assert.True(resumed.Session.PlayerState.IsGhost);
            Assert.False(resumed.Session.PlayerState.IsAlive);
            Assert.InRange(resumed.Session.PlayerState.Position.X, deathX - 10f, deathX + 10f);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheWayBackWithoutASaveLeadsToTheStart(bool isAnotherWorldSaved)
    {
        using var game = PlaySmallWorldThatSaves(AtomicFile.WriteAllText);
        if (isAnotherWorldSaved)
        {
            var point = game.Session.World.Level.SavePoints[^1].Spec.ThingId;
            Assert.True(new SaveStore(SaveFile).TrySave(new("ember-crossing", point, 1)));
        }

        TryAnotherWorldAndGoBack(game);

        Assert.Null(game.Session.World.Respawn.CheckpointId);
        Assert.InRange(game.Session.PlayerState.Position.X, 190f, 230f);
        Assert.True(game.Session.World.Player.IsGrounded);
    }

    public void Dispose() => SmokeLevel.Delete(_folder);

    /// <summary>What the player does in the World tab: opens a world that was made, and presses "Back to your world".</summary>
    private void TryAnotherWorldAndGoBack(SideScrollerGame game)
    {
        Tap(game, Keys.F1);
        Assert.True(game.Editor.IsActive);
        game.OpenWorld(LevelFiles.Load(SmokeLevel.Write(Path.Combine(_folder, "other"))), isOpenedWorld: false, standAt: null);
        Assert.Null(game.Session.World.Respawn.CheckpointId);
        game.WorldTools.BackToYourWorld();
        Assert.True(SpinWait.SpinUntil(() =>
        {
            Step(game, 1);
            return game.WorldTools.Busy is null;
        }, HeldDisk.Patience));
        Assert.StartsWith("This is smoke,", game.WorldTools.Message, StringComparison.Ordinal);
        Assert.True(game.Editor.IsActive);
    }

    /// <summary>Plays a small level with two save points as the opened world, which is the only one whose progress is saved.</summary>
    private SideScrollerGame PlaySmallWorldThatSaves(Action<string, string> write)
    {
        var levels = Path.Combine(_folder, "levels");
        using (var database = LevelDatabase.Open(Path.Combine(levels, SmokeLevel.WriteOpened(levels), "level.db")))
        {
            // Past the first one, and before the enemies.
            database.CreatePositionThing(new(database.CreateThingDefinition("save-point", "Second save point").DefinitionId, null, true, 500f, 34f));
        }

        var game = new SideScrollerGame(new GameOptions
        {
            LevelsFolder = levels,
            SaveStore = new(SaveFile, write),
            Silent = true,
            AutosaveIntervalSeconds = TestAutosaveSeconds
        });
        Step(game, 1);
        Tap(game, Keys.Enter);
        return game;
    }

    private float? SavedPositionX() => new SaveStore(SaveFile).TryLoad()?.PositionX;

    private float WalkAndTriggerAutosave(SideScrollerGame game)
    {
        Assert.Equal(LevelScreen.Playing, game.Screen);
        _input.SetKey(Keys.D, true);
        Step(game, AutosaveTicks);
        _input.SetKey(Keys.D, false);
        return game.Session.PlayerState.Position.X;
    }

    private void Tap(SideScrollerGame game, Keys key)
    {
        _input.SetKey(key, true);
        Step(game, 1);
        _input.SetKey(key, false);
        Step(game, 1);
    }

    private void TapViewButton(SideScrollerGame game)
    {
        _input.SetGamepad(new(default, GamepadButton2D.View, GamepadButton2D.View, default));
        Step(game, 1);
        _input.SetGamepad(default);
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

    /// <summary>A disk that is stuck in its first write until the test lets it go. Later writes go straight through.</summary>
    private sealed class HeldDisk : IDisposable
    {
        public static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
        private readonly ManualResetEventSlim _begun = new(), _letGo = new();
        private Thread? _watch;
        private int _started, _written;

        public Exception? Error { get; init; }
        public int Written => Volatile.Read(ref _written);
        /// <summary>Whether the game stood still for the first write while that was still running.</summary>
        public bool WasAwaited { get; private set; }

        public void Write(string path, string text)
        {
            if (Interlocked.Increment(ref _started) == 1)
            {
                _begun.Set();
                Assert.True(_letGo.Wait(Patience), "Nobody let go of the disk: the game stands still for it where it should not, or the test failed before.");
            }

            if (Error is not null)
            {
                throw Error;
            }

            AtomicFile.WriteAllText(path, text);
            Interlocked.Increment(ref _written);
        }

        public bool WaitUntilStarted() => _begun.Wait(Patience);
        public void Release() => _letGo.Set();

        /// <summary>
        /// Lets go of the first write as soon as the game waits for it, and not before. The game no longer counts a save as
        /// running from the moment it waits for it, and nothing else can end that while the write is held.
        /// </summary>
        public void LetGoWhenAwaitedBy(SideScrollerGame game)
        {
            Assert.True(_begun.Wait(Patience), "Nothing is written.");
            Assert.True(game.IsSaving);
            _watch = new(() =>
            {
                WasAwaited = SpinWait.SpinUntil(() => !game.IsSaving || _letGo.IsSet, Patience) && Written == 0 && !_letGo.IsSet;
                _letGo.Set();
            });
            _watch.Start();
        }

        public void Dispose()
        {
            _letGo.Set();
            _watch?.Join();
        }
    }
}
