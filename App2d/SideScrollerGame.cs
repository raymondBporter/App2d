using App2d.Simulation.Crossing;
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
using App2d.WorldGeneration;

namespace App2d;

/// <summary>How the game is started.</summary>
public sealed record GameOptions
{
    /// <summary>A level to play instead of the opened world, without saving progress: a folder name or the path of a <c>world.json</c>.</summary>
    public string? Level { get; init; }
    /// <summary>Where the opened world and the worlds that are kept are. Tests have a folder of their own, because the game's belongs to whoever plays it.</summary>
    public string LevelsFolder { get; init; } = LevelFiles.Root;
    /// <summary>Where progress in the opened world is kept. Settings live alongside it in the same user directory.</summary>
    public SaveStore? SaveStore { get; init; }
    /// <summary>Starts with sound effects and music turned all the way down.</summary>
    public bool Silent { get; init; }
    public bool Wilds { get; init; }
    public bool Rescue { get; init; }
    public bool Crossing { get; init; }
    public CrossingLink? Link { get; init; }
    public string? CrossingSave { get; init; }
}

/// <summary>
/// The game: one world, or a single level on its own. It owns what lasts for the whole run (sound, music, the save file, the
/// tool windows) and one <see cref="LevelSession"/> at a time, which it replaces to restart the level. Around the level it
/// shows a briefing and a pause screen.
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
    private readonly GameOptions _options;
    private readonly bool _silent, _wilds, _rescue;
    private double _nextPreview;
    private readonly string _levelsFolder;
    /// <summary>What is played, as <see cref="LevelFiles.Load(string, string)"/> takes it.</summary>
    private string _level;
    private readonly SaveStore _saveStore;
    /// <summary>Whether progress in what is played is saved. It is in the opened world, but not in a single level that is played instead.</summary>
    private bool _savesProgress;
    /// <summary>The write of the last save. The disk may take longer than a frame, so the game goes on meanwhile.</summary>
    private Task<bool>? _saving;
    private Vector2f _savedAt;
    private LevelSession _session = null!;
    private TileEditor _editor = null!;
    private MapPicker _mapPicker = null!;
    private LevelScreen _screen;
    private bool _hasCheckpoint, _showZones, _isControllerConnected, _paperDollWasOpen;

    public SideScrollerGame(GameOptions options)
    {
        GameResources.Shared.ValidateAll(AssetPaths.Current.SoundEffects);
        _soundtrack = Soundtrack.Load(AssetPaths.Current.Music);
        _sounds = new(AssetPaths.Current.SoundEffects, SoundEffectCues.Cues);
        _music = new(_soundtrack.Cues);
        _musicDirector = new(_soundtrack, _music.Select);
        _saveStore = options.SaveStore ?? SaveStore.CreateDefault();
        _settingsStore = SettingsStore.Alongside(_saveStore);
        _settings = _settingsStore.Load(options.Crossing);
        _pauseMenu = new(_settings, options.Wilds);
        _options = options;
        _silent = options.Silent;
        _wilds = options.Wilds;
        _rescue = options.Rescue;
        if (_wilds) DrawFps = false;
        ApplyAudio();

        Camera.ReferenceViewportHeight = 1080f;
        _levelsFolder = options.LevelsFolder;
        WorldTools = new(LevelFiles.GeneratedWorlds, _levelsFolder, LevelFiles.HeroTraversal(), OpenWorld);
        _toolUi = new(Textures, DebugPanel, _settings.Controls, new(WorldTools, TravelTo));
        RegisterDebugControls();

        _level = options.Level ?? LevelFiles.OpenedWorld(_levelsFolder);
        _savesProgress = options.Level is null;
        StartLevel(LoadProgress());
    }

    internal LevelSession Session => _session;
    internal LevelScreen Screen => _screen;
    internal TileEditor Editor => _editor;
    internal WorldTools WorldTools { get; }
    /// <summary>Whether progress is still being written.</summary>
    internal bool IsSaving => _saving is { IsCompleted: false };
    private LevelInfo Info => _session.Asset.Info;
    public override IGameToolUi2D? ToolUi => _toolUi;
    public override bool ExitOnEscape => false;
    // Leave the zone panel visible above the three-line diagnostics.
    protected override float FpsOverlayTop => _screen == LevelScreen.Playing && Camera.ViewportSize.X >= 720f
        ? MathF.Max(24f, Camera.ViewportSize.Y - 142f) : base.FpsOverlayTop;
    protected override Color4b BackgroundColor => new(103, 196, 235);

    public override string WindowTitle
    {
        get
        {
            var world = _session.World;
            return _savesProgress ? Info.Name :
                $"{Info.Name} | PAD: {(_isControllerConnected ? "XBOX" : "OFF")} | HP: {world.Player.Health.Current}/{world.Player.Health.Maximum} | enemies: {world.Combat.DefeatedEnemies}/{world.Level.Enemies.Count} | chunks: {world.Level.ActiveChunkCount}/{Level.MaximumActiveChunkCount} | colliders: {world.Level.LoadedColliderCount} | broad pairs: {world.Physics.LastCandidatePairCount}";
        }
    }

    /// <summary>The progress saved in what is played, or null. A save of another world says nothing about this one. It stays in its file until the player saves again.</summary>
    private SavedProgress? LoadProgress() => _savesProgress && _saveStore.TryLoad() is { SavePointId: > 0 } save && save.Level == _level ? new(save.SavePointId, save.HitPoints) : null;

    /// <summary>Loads the level and puts it on screen behind its briefing, replacing the session that was being played.</summary>
    private void StartLevel(SavedProgress? progress)
    {
        // It saves what it still has before the files are read.
        _editor?.Dispose();
        var level = LevelFiles.Load(_level, _levelsFolder);
        Play(level, LevelFiles.IsOpenedWorld(level.Root, _levelsFolder), progress);
        _screen = LevelScreen.Briefing;
        _session.Paused = true;
    }

    /// <summary>
    /// Plays a world that the World tab opened, made, changed or kept: with the player near a place, or as at a start of the game,
    /// which goes on from the save if there is one. The editor stays as it was left, because the next click is often on the same
    /// button. Only the opened world saves progress.
    /// </summary>
    internal void OpenWorld(LevelData level, bool isOpenedWorld, Vector2f? standAt)
    {
        if (level.Root != _session.Asset.Root)
        {
            _savesProgress = isOpenedWorld;
            _level = isOpenedWorld ? Path.GetFileName(level.Root) : Path.Combine(level.Root, WorldFolder.ManifestFile);
        }

        var (editor, focusFromPlayer, zoom) = (_editor, _editor.CameraFocus - _session.PlayerState.Position, Camera.Zoom);
        Play(level, isOpenedWorld, standAt is null ? LoadProgress() : null);
        _screen = LevelScreen.Playing;
        // Whoever goes on from a save point stands there already, and traveling would forget which one it was.
        if (!_hasCheckpoint)
        {
            StandNear(standAt ?? _session.PlayerState.Position);
        }

        if (editor.IsActive)
        {
            _editor.TakeOverFrom(editor, standAt is null ? null : (_session.PlayerState.Position + focusFromPlayer, zoom));
        }
    }

    /// <summary>Puts the player on the floor nearest to a place, and shows it in the part of the screen beside the editor's panel.</summary>
    private void TravelTo(Vector2f wanted)
    {
        StandNear(wanted);
        // The session has framed the player as in play, in the middle of the screen.
        _editor.LookAt(Camera.Position + new Vector2f(Camera.PixelsToWorldUnits(_toolUi.SidebarWidth / 2f), 0f));
    }

    private void StandNear(Vector2f wanted) => _session.Travel(StandingPlace.Nearest(_session.Asset.TileMap, _session.Asset.GiantTrees, _session.World.Setup.Traversal, wanted));

    /// <summary>Replaces the session that was being played, and points everything that lasts longer at the new one.</summary>
    private void Play(LevelData level, bool isOpenedWorld, SavedProgress? progress)
    {
        FinishSaving();
        // The player has to be told of a failed save, also when the level is replaced before the message was seen.
        var saveFailed = _session?.ShowsFailedSave == true;
        _editor?.Dispose();
        _session?.Dispose();
        _session = new(level, progress, Scene, Camera, Textures, _sounds, _settings.Controls, _wilds, _rescue, _options);
        if (saveFailed)
        {
            _session.ShowSaveResult(false, _session.PlayerState.Position);
        }

        PhysicsWorld = _session.World.Physics;
        _hasCheckpoint = _session.World.Respawn.CheckpointId is not null;
        _toolUi.PauseMenuOpen = false;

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
        _editor.PlacementsChanged += (objects, trees) =>
        {
            var map = level.Maps[_editor.SelectedMapIndex];
            map.Objects = objects;
            map.GiantTrees = trees;
            _session.World.Level.ReloadObjects(level.Objects);
            _session.World.Level.ReloadGiantTrees(level.GiantTrees);
        };
        _mapPicker = new(level.Maps);
        _toolUi.Show(_editor, _session.Wardrobe);
        WorldTools.Show(level, isOpenedWorld, () => _session.PlayerState.Position);
        _musicDirector.Update(level.Zones.AsSpan(), _session.PlayerState.Position, 0f);
    }

    public override void Update(FrameTime time, InputState input)
    {
        _isControllerConnected = input.Gamepad.IsConnected;
        if (_saving is { IsCompleted: true })
        {
            FinishSaving();
        }

        WorldTools.Update();
        _editor.IsLocked = WorldTools.Busy is not null;
        if (_screen == LevelScreen.Paused)
        {
            _session.StepOnlineMenu();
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
            if (_screen == LevelScreen.Playing) _session.StepOnlineMenu();
            _session.Paused = true;
            return;
        }

        if (!_editor.IsActive && (UpdateScreen(input) || UpdateMapPicker(input)))
        {
            return;
        }

        if (_wilds && !_options.Crossing && !input.IsSuppressed && !_editor.IsActive && input.Keyboard.WasPressed(Keys.F4))
        {
            StartLevel(null);
            input.CancelButtons();
            return;
        }
        if (!_rescue && !_options.Crossing) UpdateEditor(input);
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
            if (_savesProgress && occurrence is CheckpointActivated checkpoint)
            {
                StartSaving(new(_level, checkpoint.CheckpointId, checkpoint.HitPoints), checkpoint.Position);
            }
        }
    }

    private void StartSaving(PlayerSave save, Vector2f position)
    {
        // One after the other, so that the last one stays.
        FinishSaving();
        _savedAt = position;
        _saving = Task.Run(() => _saveStore.TrySave(save));
    }

    /// <summary>Shows how the last save went, and waits for it if it is still being written.</summary>
    private void FinishSaving()
    {
        if (_saving is { } saving)
        {
            _saving = null;
            _session.ShowSaveResult(saving.GetAwaiter().GetResult(), _savedAt);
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

    /// <summary>Handles the briefing, and opens the pause menu during play.</summary>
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

    public override void AdvancePresentation(FrameTime time)
    {
        _musicDirector.Update(_session.Asset.Zones.AsSpan(), _session.PlayerState.Position, time.DeltaSeconds);
        _session.AdvanceFeedback(_screen == LevelScreen.Playing && !_toolUi.IsPaperDollOpen ? time.DeltaSeconds : 0f);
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
            _pauseMenu.Draw(renderer, Info.Name, _session.Wardrobe, _savesProgress);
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
                if (!_rescue && !_options.Crossing) LevelHud.DrawZonePanel(renderer, Info, _musicDirector.CurrentZone, _isControllerConnected, _settings.Controls);
                if (_session.Asset.Maps.Count > 1)
                {
                    _mapPicker.Draw(renderer);
                }
            }
            else
            {
                LevelHud.DrawBriefing(renderer, Info, _hasCheckpoint, _isControllerConnected);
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
                if (WorldTools.Busy is { } work)
                {
                    return $"{work}. The level can be restarted after that.";
                }

                StartLevel(null);
                return $"Restarted {Info.Name}.";
            }, "Reload the level from its files and start it from the beginning.");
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
        try
        {
            FinishSaving();
        }
        finally
        {
            if (_pauseMenu.Dirty) _settingsStore.TrySave(_settings);
            WorldTools.Dispose();
            _editor.Dispose();
            _session.Dispose();
            _toolUi.Dispose();
            _music.Dispose();
            _sounds.Dispose();
            base.Dispose();
        }
    }
}
