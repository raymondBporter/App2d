using App2d.Core;
using App2d.Core.Assets;
using App2d.Core.Audio;
using App2d.Core.Collision;
using App2d.Core.Collision.BroadPhase;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Hosting;
using App2d.Core.Input;
using App2d.Core.Validation;
using App2d.Rendering;
using App2d.Simulation.Level;
using App2d.Views.Audio;
using App2d.Views.Hud;
using App2d.Views.Level;

namespace App2d;

/// <summary>How the game is started.</summary>
public sealed record GameOptions
{
    /// <summary>A single level to play without saving campaign progress: a folder name or the path of a <c>world.json</c>.</summary>
    public string? Level { get; init; }
    /// <summary>Where campaign progress is kept. Settings live alongside it in the same user directory.</summary>
    public SaveStore? SaveStore { get; init; }
    /// <summary>Starts with sound effects and music turned all the way down.</summary>
    public bool Silent { get; init; }
}

/// <summary>
/// The game: a campaign of levels played one after another. It owns what lasts for the whole run (sound, music, the save
/// file, the tool windows) and one <see cref="LevelSession"/> at a time, which it replaces to restart a level or go on to the
/// next. Around the level it shows a briefing, a pause screen and a cleared screen.
/// </summary>
public sealed class SideScrollerGame : Game2D
{
    private readonly SoundEffectBank2D<SoundEffect> _sounds;
    private readonly Soundtrack _soundtrack;
    private readonly MusicPlayer2D _music;
    private readonly MusicDirector _musicDirector;
    private readonly ToolUi _toolUi;
    private readonly SettingsStore _settingsStore;
    private readonly GameSettings _settings;
    private readonly PauseMenu _pauseMenu;
    private readonly bool _silent;
    private double _nextPreview;
    private readonly string[] _levels;
    /// <summary>Null when a single level is played outside the campaign.</summary>
    private readonly SaveStore? _saveStore;
    private LevelSession _session = null!;
    private TileEditor _editor = null!;
    private MapPicker _mapPicker = null!;
    private int _levelIndex;
    private LevelScreen _screen;
    private bool _hasCheckpoint, _progressSaved, _showZones, _isControllerConnected, _paperDollWasOpen;

    public SideScrollerGame(GameOptions options)
    {
        GameResources.Shared.ValidateAll(AssetPaths.Current.SoundEffects);
        _soundtrack = Soundtrack.Load(AssetPaths.Current.Music);
        _sounds = new(AssetPaths.Current.SoundEffects, SoundEffectCues.Cues);
        _music = new(_soundtrack.Cues);
        _musicDirector = new(_soundtrack, _music.Select);
        var campaign = options.SaveStore ?? SaveStore.CreateDefault();
        _settingsStore = SettingsStore.Alongside(campaign);
        _settings = _settingsStore.Load();
        _pauseMenu = new(_settings);
        _silent = options.Silent;
        ApplyAudio();

        Camera.ReferenceViewportHeight = 1080f;
        _toolUi = new(Textures, DebugPanel, _settings.Controls);
        RegisterDebugControls();

        PlayerSave? save = null;
        if (options.Level is { } single)
        {
            _levels = [single];
        }
        else
        {
            _levels = LevelFiles.Campaign();
            _saveStore = campaign;
            save = _saveStore.TryLoad();
            _levelIndex = Math.Max(0, Array.IndexOf(_levels, save?.Level));
        }

        // StartLevel loads the current map. Check the rest of the campaign's references before play.
        for (var i = 0; i < _levels.Length; i++)
        {
            if (i == _levelIndex) continue;
            using var level = LevelFiles.Load(_levels[i]);
            _ = LevelFiles.CreateSetup(level, null);
        }
        StartLevel(_levelIndex, save is { SavePointId: > 0 } ? new(save.SavePointId, save.HitPoints) : null);
        if (save is { Completed: true } && _hasCheckpoint)
        {
            _progressSaved = true;
            _screen = LevelScreen.Cleared;
        }
    }

    internal LevelSession Session => _session;
    internal LevelScreen Screen => _screen;
    private LevelInfo Info => _session.Asset.Info;
    private bool HasNextLevel => _levelIndex + 1 < _levels.Length;
    public override IGameToolUi2D? ToolUi => _toolUi;
    public override bool ExitOnEscape => false;
    // Leave the objective and its binding hints visible above the three-line diagnostics.
    protected override float FpsOverlayTop => _screen == LevelScreen.Playing && Camera.ViewportSize.X >= 720f
        ? MathF.Max(24f, Camera.ViewportSize.Y - 142f) : base.FpsOverlayTop;
    protected override Color4b BackgroundColor => new(103, 196, 235);

    public override string WindowTitle
    {
        get
        {
            var world = _session.World;
            return _saveStore is not null ? Info.Name :
                $"{Info.Name} | PAD: {(_isControllerConnected ? "XBOX" : "OFF")} | HP: {world.Player.Health.Current}/{world.Player.Health.Maximum} | enemies: {world.Combat.DefeatedEnemies}/{world.Level.Enemies.Count} | chunks: {world.Level.ActiveChunkCount}/{Level.MaximumActiveChunkCount} | colliders: {world.Level.LoadedColliderCount} | broad pairs: {world.Physics.LastCandidatePairCount}{(world.ReachedGoal ? " | Goal reached" : string.Empty)}";
        }
    }

    /// <summary>Loads a level of the campaign and puts it on screen behind its briefing, replacing the one being played.</summary>
    private void StartLevel(int index, SavedProgress? progress)
    {
        _editor?.Dispose();
        _session?.Dispose();
        _levelIndex = index;
        var level = LevelFiles.Load(_levels[index]);
        _session = new(level, progress, Scene, Camera, Textures, _sounds, _settings.Controls);
        PhysicsWorld = _session.World.Physics;
        _hasCheckpoint = _session.World.Respawn.CheckpointId is not null;
        _progressSaved = false;
        _screen = LevelScreen.Briefing;
        _toolUi.PauseMenuOpen = false;
        _session.Paused = true;

        foreach (var layer in Background.ToArray())
        {
            Background.Remove(layer);
        }

        if (level.Info.Backdrop == "dusk")
        {
            DuskBackdrop.AddTo(Background);
        }
        else
        {
            DayBackdrop.AddTo(Background);
        }

        // Only editor mode opens a writable database handle.
        _editor = new(level.Maps[0].TileMap, () => LevelDatabase.Open(level.Maps[0].DatabasePath), Camera);
        _editor.ConfigureMaps(level.Maps, level.Root);
        _editor.ObjectsChanged += objects =>
        {
            level.Maps[_editor.SelectedMapIndex].Objects = objects;
            _session.World.Level.ReloadObjects(level.Objects);
        };
        _mapPicker = new(level.Maps);
        _toolUi.Show(_editor, _session.Wardrobe);
        _musicDirector.Update(level.Zones.AsSpan(), _session.PlayerState.Position, 0f);
    }

    public override void Update(FrameTime time, InputState input)
    {
        _isControllerConnected = input.Gamepad.IsConnected;
        if (_screen == LevelScreen.Paused)
        {
            UpdatePauseMenu(input, time.TotalSeconds);
            return;
        }

        if (_paperDollWasOpen == _toolUi.IsPaperDollOpen && !input.IsSuppressed)
            _toolUi.UpdateEquipment(input.Gamepad, time.TotalSeconds);

        if (_paperDollWasOpen != _toolUi.IsPaperDollOpen)
        {
            _paperDollWasOpen = _toolUi.IsPaperDollOpen;
            input.CancelButtons();
        }

        if (_toolUi.IsPaperDollOpen)
        {
            _session.Paused = true;
            return;
        }

        if (!_editor.IsActive && (UpdateScreen(input) || UpdateMapPicker(input)))
        {
            return;
        }

        UpdateEditor(input);
        _session.Paused = _editor.IsActive;
        if (_editor.IsActive)
        {
            _session.SyncWithEditor(_editor.CameraFocus);
            return;
        }

        _session.Step(input);
        var events = _session.World.Events;
        for (var i = 0; i < events.Count; i++)
        {
            var occurrence = events[i];
            if (occurrence is CheckpointActivated checkpoint)
            {
                var saved = _saveStore?.TrySave(new(_levels[_levelIndex], checkpoint.CheckpointId, checkpoint.HitPoints)) ?? true;
                _session.ShowSaveResult(saved, checkpoint.Position);
            }
            else if (occurrence is GoalReached)
            {
                CompleteLevel();
                input.CancelButtons();
            }
        }
    }

    private void ApplyAudio()
    {
        _sounds.Volume = _silent ? 0 : _settings.Audio.EffectsGain;
        _music.Volume = _silent ? 0 : _settings.Audio.MusicGain;
    }

    private void UpdatePauseMenu(InputState input, double now)
    {
        var previous = _settings.Audio;
        var result = _pauseMenu.Update(input, Camera.ViewportSize, now);
        if (previous != _settings.Audio)
        {
            ApplyAudio();
            if (!_silent && previous.SoundEffects != _settings.Audio.SoundEffects && now >= _nextPreview)
            {
                _sounds.Play(SoundEffect.PlayerLandSoft);
                _nextPreview = now + .25;
            }
        }

        switch (result)
        {
            case PauseResult.SaveSettings:
                _pauseMenu.SaveCompleted(_settingsStore.TrySave(_settings));
                break;
            case PauseResult.Resume:
                _screen = LevelScreen.Playing;
                _toolUi.PauseMenuOpen = false;
                _session.Paused = false;
                input.CancelButtons();
                break;
            case PauseResult.Quit:
                ExitRequested = true;
                break;
        }
    }

    /// <summary>Handles briefing and cleared screens, and opens the pause menu during play.</summary>
    private bool UpdateScreen(InputState input)
    {
        var pause = !input.IsSuppressed && (input.Keyboard.WasPressed(Keys.P) || input.Keyboard.WasPressed(Keys.Escape) || input.Gamepad.WasPressed(GamepadButton2D.Menu));
        if (_screen == LevelScreen.Playing)
        {
            if (!pause)
            {
                return false;
            }

            _screen = LevelScreen.Paused;
            _session.Paused = true;
            _toolUi.PauseMenuOpen = true;
            _pauseMenu.Open(input);
            input.CancelButtons();
            return true;
        }

        var accept = !input.IsSuppressed && (input.Keyboard.WasPressed(Keys.Enter) || input.Gamepad.WasPressed(GamepadButton2D.A) ||
            (input.Mouse.WasPressed(MouseButtons.Left) && LevelHud.HitsAction(Camera.ViewportSize, input.Mouse.PositionDevice)));
        if (_screen == LevelScreen.Cleared)
        {
            if (accept)
            {
                // On to the next level, or back to the first once the campaign is done.
                StartLevel(HasNextLevel ? _levelIndex + 1 : 0, null);
                input.CancelButtons();
            }

            return true;
        }

        if (accept)
        {
            _screen = LevelScreen.Playing;
            _session.Paused = false;
            input.CancelButtons();
        }

        return true;
    }

    /// <summary>F2 lists a level's maps and jumps the player to the one chosen. True while the list is open.</summary>
    private bool UpdateMapPicker(InputState input)
    {
        if (_session.Asset.Maps.Count < 2)
        {
            return false;
        }

        var wasOpen = _mapPicker.IsOpen;
        if (_mapPicker.Update(input) is { } destination)
        {
            var traversal = _session.World.Setup.Traversal;
            _session.World.Travel(_session.Asset.Maps[destination].Arrival(traversal.PlayerColliderSize.Y, traversal.GroundProbeDistance));
        }

        if (wasOpen != _mapPicker.IsOpen)
        {
            input.CancelButtons();
        }

        if (_mapPicker.IsOpen)
        {
            _session.Paused = true;
        }

        return _mapPicker.IsOpen;
    }

    private void UpdateEditor(InputState input)
    {
        var wasEditing = _editor.IsActive;
        _editor.Update(input);
        if (wasEditing == _editor.IsActive)
        {
            return;
        }

        input.CancelButtons();
        if (_editor.IsActive)
        {
            // Open the editor on the map the player is standing in.
            var position = _session.PlayerState.Position;
            var maps = _session.Asset.Maps;
            for (var index = 0; index < maps.Count; index++)
            {
                var bounds = maps[index].TileMap.WorldBounds;
                if (NumericValidation.IsInRange(position, bounds.Min, bounds.Max, RangeBounds.ClosedOpen))
                {
                    if (index != _editor.SelectedMapIndex)
                    {
                        _editor.CycleMap(index - _editor.SelectedMapIndex);
                    }

                    break;
                }
            }
        }
    }

    private void CompleteLevel()
    {
        var world = _session.World;
        _progressSaved = true;
        if (_saveStore is not null)
        {
            var checkpoint = world.Respawn.CheckpointId ?? world.Level.SavePoints.Select(point => (long?)point.Spec.ThingId).FirstOrDefault() ?? 0;
            _progressSaved = HasNextLevel
                ? _saveStore.TrySave(new(_levels[_levelIndex + 1], 0, world.Player.Health.Maximum))
                : _saveStore.TrySave(new(_levels[_levelIndex], checkpoint, world.Player.Health.Current) { Completed = true });
        }

        _screen = LevelScreen.Cleared;
        _session.Paused = true;
    }

    public override void AdvancePresentation(FrameTime time)
    {
        _musicDirector.Update(_session.Asset.Zones.AsSpan(), _session.PlayerState.Position, time.DeltaSeconds);
        _session.AdvanceFeedback(time.DeltaSeconds);
        if (!_editor.IsActive && !_mapPicker.IsOpen && !_toolUi.IsPaperDollOpen && _screen != LevelScreen.Paused)
        {
            _session.Advance(time.DeltaSeconds);
        }
    }

    public override void RenderWorldDebug(Renderer2D renderer)
    {
        base.RenderWorldDebug(renderer);
        _session.DrawDebug(renderer);
        TileEditorView.DrawWorldDebug(renderer, _editor);
        if (_showZones)
        {
            Span<Vector2f> outline = stackalloc Vector2f[4];
            foreach (var zone in _session.Asset.Zones)
            {
                if (zone.Bounds.Intersects(Camera.VisibleWorldBounds))
                {
                    VertexGenerator2D.WriteRectangle(outline, zone.Bounds.Min, zone.Bounds.Max);
                    renderer.DrawWorldPolyline(outline, zone.Id == _musicDirector.CurrentZone?.Id ? GameUiTheme.ActiveZone : GameUiTheme.ZoneOutline, 2f);
                }
            }
        }
    }

    public override void RenderUI(Renderer2D renderer, FrameTime time)
    {
        if (_screen == LevelScreen.Paused)
        {
            _pauseMenu.Draw(renderer, Info.Name, _session.Wardrobe, _saveStore is not null);
            return;
        }

        if (_screen == LevelScreen.Playing)
        {
            _session.DrawHud(renderer);
        }

        if (!_editor.IsActive)
        {
            if (_screen == LevelScreen.Playing)
            {
                LevelHud.DrawObjective(renderer, Info, _musicDirector.CurrentZone, _session.World.Level.NearestLivingGuardian(_session.PlayerState.Position), _isControllerConnected, _session.PlayerState.Position, _settings.Controls);
                if (_session.Asset.Maps.Count > 1)
                {
                    _mapPicker.Draw(renderer);
                }
            }
            else
            {
                LevelHud.DrawScreen(renderer, _screen, Info, _hasCheckpoint, _progressSaved, HasNextLevel, _isControllerConnected);
            }
        }

        base.RenderUI(renderer, time);
    }

    private void RegisterDebugControls()
    {
        var moods = _soundtrack.Cues.Values.SelectMany(cue => cue.Moods.Keys).Distinct().Where(mood => _soundtrack.Cues.Values.All(cue => cue.Moods.ContainsKey(mood))).Order();
        DebugPanel.Section("Audio")
            .Slider("SFX volume", () => _sounds.Volume, value => _sounds.Volume = value, 0f, 1f, "Master sound-effect level from 0 (muted) to 1 (full volume).")
            .Slider("Music volume", () => _music.Volume, value => _music.Volume = value, 0f, 1f, "Music level from 0 to 1; default 0.45. Independent of sound effects.")
            .Choice("Music mood", () => _musicDirector.MoodOverride, value => _musicDirector.MoodOverride = value, ["auto", .. moods], "auto follows the zone; any other mood auditions it.")
            .Choice("Music piece", () => _musicDirector.PieceOverride, value => _musicDirector.PieceOverride = value, ["auto", .. _soundtrack.Cues.Keys.Order()], "auto follows zones; a cue ID auditions that piece.")
            .Readout("Now playing", () => $"Zone: {_musicDirector.CurrentZone?.Name ?? "outside zones"} ({_musicDirector.CurrentZone?.Id ?? "default"})\nMusic: {_musicDirector.CurrentSelection?.Piece} / {_musicDirector.CurrentSelection?.Mood}");
        DebugPanel.Section("Camera").Slider("Zoom", () => Camera.Zoom, value => Camera.Zoom = value, 0.05f, 20f, "Camera zoom. Larger values zoom in.", logarithmic: true);
        DebugPanel.Section("Draw")
            .Toggle("Zones", () => _showZones, value => _showZones = value, "Draw the level's zone boundaries; the player's zone is gold.")
            .Toggle("Traversal metrics", () => _session.ShowTraversalDebug, value => _session.ShowTraversalDebug = value, "Draw jump arcs and tile-relative movement metrics (also F3).");
        DebugPanel.Section("Collision")
            .Choice("Static broad phase", () => BroadPhaseName(Collision.StaticBroadPhase), value => { if (value != BroadPhaseName(Collision.StaticBroadPhase)) Collision.StaticBroadPhase = CreateBroadPhase(value); }, BroadPhaseNames, "How terrain and everything else that stays put is searched. Goes back to grid when the level restarts.")
            .Choice("Dynamic broad phase", () => BroadPhaseName(Collision.DynamicBroadPhase), value => { if (value != BroadPhaseName(Collision.DynamicBroadPhase)) Collision.DynamicBroadPhase = CreateBroadPhase(value); }, BroadPhaseNames, "How everything that moves is searched. Goes back to grid when the level restarts.")
            .Readout("Now", () => $"Tick: {_session.TickMilliseconds:F3} ms\nIn play: {Collision.StaticBroadPhase.Count} static, {Collision.DynamicBroadPhase.Count} dynamic\nPairs: {Collision.LastCandidatePairCount} from the broad phases, {Collision.LastNarrowPhaseTestCount} tested exactly");
        DebugPanel.Section("Level")
            .Button("Restart level", () =>
            {
                StartLevel(_levelIndex, null);
                return $"Restarted {Info.Name}.";
            }, "Reload the level from its files and start it from the beginning.")
            .Button("Reload giant trees", () =>
            {
                var trees = _session.Asset.LoadGiantTrees();
                _session.World.Level.ReloadGiantTrees(trees);
                return $"Loaded {trees.Length} giant trees with {trees.Sum(tree => tree.Branches.Length)} branch platforms.";
            }, "Reload giant-trees.json: positions and dimensions are in tiles; ranges are [min, max].");
    }

    /// <summary>The collision overlay by what a collider is for: what hits in red, a guard in blue, where something can be hurt in amber, bodies and terrain in green.</summary>
    protected override (Color4b Fill, Color4b Outline) DebugColors(Collider2D collider)
    {
        var layer = collider.CollisionLayer;
        if (layer == Layers.PlayerAttack || layer == Layers.EnemyAttack)
            return (GameUiTheme.AttackFill, GameUiTheme.AttackOutline);
        if (layer == Layers.EnemyGuard || layer == Layers.PlayerGuard)
            return (GameUiTheme.GuardFill, GameUiTheme.GuardOutline);
        return base.DebugColors(collider);
    }

    private static readonly string[] BroadPhaseNames = ["grid", "sweep", "brute force"];
    private CollisionSystem2D Collision => _session.World.Physics.CollisionSystem;

    private static string BroadPhaseName(IBroadPhase2D<Collider2D> broadPhase) => broadPhase switch
    {
        GridBroadPhase2D<Collider2D> => "grid",
        SweepAndPruneBroadPhase2D<Collider2D> => "sweep",
        _ => "brute force"
    };

    private static IBroadPhase2D<Collider2D> CreateBroadPhase(string name) => name switch
    {
        "grid" => new GridBroadPhase2D<Collider2D>(),
        "sweep" => new SweepAndPruneBroadPhase2D<Collider2D>(),
        _ => new BruteForceBroadPhase2D<Collider2D>()
    };

    public override void Dispose()
    {
        if (_pauseMenu.Dirty) _settingsStore.TrySave(_settings);
        _editor.Dispose();
        _session.Dispose();
        _toolUi.Dispose();
        _music.Dispose();
        _sounds.Dispose();
        base.Dispose();
    }
}
