using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Simulation.Crossing;
using App2d.Simulation.Player;
using App2d.Simulation.Wilds;
using App2d.Views.Level;

namespace App2d;

/// <summary>Startup options for The Crossing.</summary>
public sealed record CrossingOptions : SideScrollerHostOptions
{
    public string? Level { get; init; }
    public string LevelsFolder { get; init; } = LevelFiles.Root;
    public CrossingLink? Link { get; init; }
    public string? CrossingSave { get; init; }
}

/// <summary>The Crossing: living river road, material physics, settlement trade, and LAN co-op.</summary>
public sealed class CrossingGame : SideScrollerHost
{
    private readonly CrossingOptions _options;
    private readonly RiverRoad? _valley;
    private readonly WildsInput _wildsInput;
    private readonly CrossingPlayerInput _crossingInput;
    private Frontier? _frontier;
    private FrontierView? _frontierView;
    private CrossingSession? _crossing;
    private CrossingView? _crossingView;

    public CrossingGame(CrossingOptions options)
        : base(options, CrossingControls.Profile)
    {
        DrawFps = false;
        _options = options;
        _valley = options.Level is null ? new RiverRoad() : null;
        _wildsInput = new(Controls);
        _crossingInput = new(Controls);
        RestartCurrentLevel(null);
    }

    public CrossingSession Crossing => _crossing!;
    protected override Action<Renderer2D>? TerrainDrawer => CrossingView.DrawTerrain;

    protected override void RestartCurrentLevel(SavedProgress? progress)
    {
        var path = _valley?.Manifest ?? _options.Level!;
        var level = LevelFiles.Load(path, _options.LevelsFolder);
        LoadAndStart(level, isOpenedWorld: false, progress: null);
    }

    protected override void OnSessionCreated(LevelSession session, LevelData level, bool isOpenedWorld)
    {
        base.OnSessionCreated(session, level, isOpenedWorld);
        _frontier = new(session.World, RiverRoad.Layout);
        _frontierView = new(session.Scene, _frontier, level, Controls);
        _crossing = new(session.World, _frontier, _options.Link, _options.CrossingSave);
        _crossingView = new(session.Scene, _crossing, _crossingInput);
        _crossing.Sound += OnCrossingSound;
        session.CustomEvent += OnCustomEvent;
        session.Quieted += OnQuieted;
    }

    protected override void OnSessionDisposing(LevelSession session)
    {
        session.CustomEvent -= OnCustomEvent;
        session.Quieted -= OnQuieted;
        if (_crossing is not null) _crossing.Sound -= OnCrossingSound;
        _crossingView?.Dispose();
        _crossingView = null;
        _crossing?.Dispose();
        _crossing = null;
        _frontierView?.Dispose();
        _frontierView = null;
        _frontier?.Dispose();
        _frontier = null;
    }

    // A player's equipment and pause menus suppress only that player's controls on LAN.
    protected override void OnPausedOrMenuTick(LevelSession session)
    {
        if (_crossing is { IsOnline: true })
            StepCrossing(session, default, default, 0);
    }

    protected override void OnStepSession(LevelSession session, InputState input)
    {
        session.HandleDebugKeys(input);
        var (command, wilds, action) = _crossingInput.Capture(input, session.Input, _wildsInput);
        session.SuppressPlayerHud = _crossingInput.OverlayOpen;
        if (_crossingInput.SaveRequested) _crossing!.SaveNow();
        StepCrossing(session, command, wilds, action);
    }

    private void StepCrossing(LevelSession session, PlayerCommand command, WildsCommand wilds, int action)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        _crossing!.Step(command, wilds, action);
        session.Hero.Hidden = _crossing.Morphed;
        session.CompleteStep(started);
    }

    protected override void OnDrawOverlayHud(Renderer2D renderer, LevelSession session)
    {
        _frontierView?.DrawHud(renderer);
        _crossingView?.DrawHud(renderer);
    }

    private void OnQuieted()
    {
        _wildsInput.Reset();
        _crossingInput.Wheel.Reset();
        Session.SuppressPlayerHud = _crossingInput.OverlayOpen;
    }

    private void OnCrossingSound(Vector2f point, WildCue cue, float shake) =>
        FrontierView.PresentImpact(new WildImpact(point, cue, shake), Session.PlayerState.Position, Session.WorldSounds, Session.Camera);

    private void OnCustomEvent(WorldEvent occurrence)
    {
        if (occurrence is WildImpact impact)
            FrontierView.PresentImpact(impact, Session.PlayerState.Position, Session.WorldSounds, Session.Camera);
    }

    protected override void OnDisposing() => _valley?.Dispose();
}
