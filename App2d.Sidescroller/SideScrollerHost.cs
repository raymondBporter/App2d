using App2d.Core;
using App2d.Core.Assets;
using App2d.Core.Audio;
using App2d.Core.Collision;
using App2d.Core.Collision.BroadPhase;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Hosting;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Simulation.Level;
using App2d.Views.Audio;
using App2d.Views.Hud;
using App2d.Views.Level;

namespace App2d;

/// <summary>Common startup options shared by sidescroller games.</summary>
public record SideScrollerHostOptions
{
    /// <summary>Where progress or settings live alongside each other in a user directory.</summary>
    public SaveStore? SaveStore { get; init; }
    /// <summary>Starts with sound effects and music turned all the way down.</summary>
    public bool Silent { get; init; }
}

/// <summary>
/// Shared shell for a sidescroller game: audio, soundtrack, settings, briefing/pause screens, equipment screen, debug
/// panel, and one <see cref="LevelSession"/> at a time. Specific games subclass this to choose levels, world tools,
/// persistence, and gameplay extensions.
/// </summary>
public abstract class SideScrollerHost : Game2D
{
    private readonly SoundEffectBank2D<SoundEffect> _sounds;
    private readonly Soundtrack _soundtrack;
    private readonly MusicPlayer2D _music;
    private readonly MusicDirector _musicDirector;
    private readonly SettingsStore _settingsStore;
    private readonly GameSettings _settings;
    private readonly PauseMenu _pauseMenu;
    private GameToolUi _toolUi;
    private readonly bool _silent;
    private double _nextPreview;
    private LevelSession _session = null!;
    private LevelScreen _screen;
    private bool _hasCheckpoint, _showZones, _isControllerConnected, _paperDollWasOpen;

    protected SideScrollerHost(SideScrollerHostOptions options, ControlProfile? controlProfile = null, Func<DebugPanel, GameControls, GameToolUi>? createToolUi = null)
    {
        GameResources.Shared.ValidateAll(AssetPaths.Current.SoundEffects);
        _soundtrack = Soundtrack.Load(AssetPaths.Current.Music);
        _sounds = new(AssetPaths.Current.SoundEffects, SoundEffectCues.Cues);
        _music = new(_soundtrack.Cues);
        _musicDirector = new(_soundtrack, _music.Select);
        SaveStore = options.SaveStore ?? SaveStore.CreateDefault();
        _settingsStore = SettingsStore.Alongside(SaveStore);
        _settings = _settingsStore.Load(controlProfile);
        _pauseMenu = new(_settings);
        _silent = options.Silent;
        ApplyAudio();

        Camera.ReferenceViewportHeight = 1080f;
        _toolUi = createToolUi is not null ? createToolUi(DebugPanel, _settings.Controls) : new GameToolUi(DebugPanel, _settings.Controls);
        RegisterDebugControls();
    }

    protected void UseToolUi(GameToolUi toolUi)
    {
        _toolUi.Dispose();
        _toolUi = toolUi;
    }

    protected SaveStore SaveStore { get; }
    protected GameSettings Settings => _settings;
    protected GameControls Controls => _settings.Controls;
    protected MusicDirector MusicDirector => _musicDirector;
    protected GameToolUi BaseToolUi => _toolUi;
    protected bool IsControllerConnected => _isControllerConnected;
    protected bool HasCheckpoint => _hasCheckpoint;
    protected virtual bool SavesProgress => false;
    /// <summary>When true, dying leaves the player roaming as a ghost until they reach a resurrect shrine.</summary>
    protected virtual bool GhostDeath => false;
    protected virtual bool IsEditorActive => false;
    protected virtual bool IsMapPickerOpen => false;
    protected virtual bool ShowZonePanel => false;
    protected virtual Action<Renderer2D>? TerrainDrawer => null;

    public LevelSession Session => _session;
    public LevelScreen Screen
    {
        get => _screen;
        protected set => _screen = value;
    }

    protected LevelInfo Info => _session.Asset.Info;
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
            return SavesProgress ? Info.Name :
                $"{Info.Name} | PAD: {(_isControllerConnected ? "XBOX" : "OFF")} | HP: {world.Player.Health.Current}/{world.Player.Health.Maximum} | enemies: {world.Combat.DefeatedEnemies}/{world.Level.Enemies.Count} | chunks: {world.Level.ActiveChunkCount}/{Level.MaximumActiveChunkCount} | colliders: {world.Level.LoadedColliderCount} | broad pairs: {world.Physics.LastCandidatePairCount}";
        }
    }

    protected abstract void RestartCurrentLevel(SavedProgress? progress);
    protected virtual string? BusyReasonForRestart() => null;
    protected virtual void OnBeforeReplaceSession() { }
    protected virtual void OnSessionCreated(LevelSession session, LevelData level, bool isOpenedWorld) => _toolUi.ShowWardrobe(session.Wardrobe);
    protected virtual void OnSessionDisposing(LevelSession session) { }
    protected virtual void OnBeforeUpdate(FrameTime time, InputState input) { }
    protected virtual bool OnUpdateWhilePlaying(InputState input, FrameTime time) => false;
    protected virtual void OnPausedOrMenuTick(LevelSession session) { }
    protected virtual void OnStepSession(LevelSession session, InputState input) => session.Step(input);
    protected virtual void OnAfterSessionStep(LevelSession session) { }
    protected virtual void OnRenderWorldDebug(Renderer2D renderer) { }
    protected virtual void OnDrawOverlayHud(Renderer2D renderer, LevelSession session) { }
    protected virtual void OnDrawUiOverPlaying(Renderer2D renderer) { }
    protected virtual void OnDisposing() { }

    protected void LoadAndStart(LevelData level, bool isOpenedWorld, SavedProgress? progress)
    {
        PlaySession(level, isOpenedWorld, progress);
        _screen = LevelScreen.Briefing;
        _session.Paused = true;
    }

    /// <summary>Replaces the session that was being played, and points everything that lasts longer at the new one.</summary>
    protected void PlaySession(LevelData level, bool isOpenedWorld, SavedProgress? progress)
    {
        OnBeforeReplaceSession();
        // The player has to be told of a failed save, also when the level is replaced before the message was seen.
        var saveFailed = _session?.ShowsFailedSave == true;
        if (_session is not null)
        {
            OnSessionDisposing(_session);
            _session.Dispose();
        }
        _session = new(level, progress, Scene, Camera, Textures, _sounds, _settings.Controls, TerrainDrawer, GhostDeath);
        if (saveFailed)
        {
            _session.ShowSaveResult(false, _session.PlayerState.Position);
        }

        PhysicsWorld = _session.World.Physics;
        _hasCheckpoint = _session.World.ResumedFromSave;
        _toolUi.PauseMenuOpen = false;

        foreach (var layer in Background.ToArray())
        {
            Background.Remove(layer);
        }

        if (level.Plan is { } plan && plan.Zones[0].Plateau.HasValue)
        {
            AreaBackdrop.AddTo(Background, plan);
        }
        else if (level.Info.Backdrop == "dusk")
        {
            DuskBackdrop.AddTo(Background);
        }
        else
        {
            DayBackdrop.AddTo(Background);
        }

        OnSessionCreated(_session, level, isOpenedWorld);
        _musicDirector.Update(level.Zones.AsSpan(), _session.PlayerState.Position, 0f);
    }

    public override void Update(FrameTime time, InputState input)
    {
        _isControllerConnected = input.Gamepad.IsConnected;
        OnBeforeUpdate(time, input);

        if (_screen == LevelScreen.Paused)
        {
            OnPausedOrMenuTick(_session);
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
            if (_screen == LevelScreen.Playing) OnPausedOrMenuTick(_session);
            _session.Paused = true;
            return;
        }

        if (!IsEditorActive && UpdateScreen(input))
        {
            return;
        }

        if (OnUpdateWhilePlaying(input, time))
        {
            return;
        }

        OnStepSession(_session, input);
        OnAfterSessionStep(_session);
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

    public override void AdvancePresentation(FrameTime time)
    {
        _musicDirector.Update(_session.Asset.Zones.AsSpan(), _session.PlayerState.Position, time.DeltaSeconds);
        _session.AdvanceFeedback(_screen == LevelScreen.Playing && !_toolUi.IsPaperDollOpen ? time.DeltaSeconds : 0f);
        if (!IsEditorActive && !IsMapPickerOpen && !_toolUi.IsPaperDollOpen && _screen != LevelScreen.Paused)
        {
            _session.Advance(time.DeltaSeconds);
        }
    }

    protected override void RenderWorldOverlay(Renderer2D renderer) => _session.DrawWorldOverlay(renderer);

    public override void RenderWorldDebug(Renderer2D renderer)
    {
        base.RenderWorldDebug(renderer);
        _session.DrawDebug(renderer);
        OnRenderWorldDebug(renderer);
        if (_showZones)
        {
            var view = renderer.View;
            Span<Vector2f> outline = stackalloc Vector2f[4];
            foreach (var zone in _session.Asset.Zones)
            {
                if (zone.Bounds.Intersects(Camera.VisibleWorldBounds))
                {
                    VertexGenerator2D.WriteRectangle(outline, zone.Bounds.Min, zone.Bounds.Max);
                    for (var i = 0; i < outline.Length; i++) outline[i] = view.WorldToDevice(outline[i]);
                    renderer.DrawScreenPolyline(outline, zone.Id == _musicDirector.CurrentZone?.Id ? GameUiTheme.ActiveZone : GameUiTheme.ZoneOutline, 2f);
                }
            }
        }
    }

    public override void RenderUI(Renderer2D renderer, FrameTime time)
    {
        if (_screen == LevelScreen.Paused)
        {
            _pauseMenu.Draw(renderer, Info.Name, _session.Wardrobe, SavesProgress);
            return;
        }

        if (_screen == LevelScreen.Playing)
        {
            _session.DrawHud(renderer);
            OnDrawOverlayHud(renderer, _session);
        }

        if (!IsEditorActive)
        {
            if (_screen == LevelScreen.Playing)
            {
                if (ShowZonePanel) LevelHud.DrawZonePanel(renderer, Info, _musicDirector.CurrentZone, _isControllerConnected,
                    _settings.Controls, _session.PlayerState.Spells.HeldRock.HasValue, _session.PlayerState.IsMounted);
                OnDrawUiOverPlaying(renderer);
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
                if (BusyReasonForRestart() is { } work)
                {
                    return $"{work}. The level can be restarted after that.";
                }

                RestartCurrentLevel(null);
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
            OnBeforeReplaceSession();
        }
        finally
        {
            if (_pauseMenu.Dirty) _settingsStore.TrySave(_settings);
            OnDisposing();
            if (_session is not null)
            {
                OnSessionDisposing(_session);
                _session.Dispose();
            }
            _toolUi.Dispose();
            _music.Dispose();
            _sounds.Dispose();
            base.Dispose();
        }
    }
}
