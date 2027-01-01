using App2d.Core;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Simulation.Wilds;
using App2d.Views.Level;

namespace App2d;

/// <summary>Startup options for Stampede (or roaming wilds on a custom level).</summary>
public sealed record StampedeOptions : SideScrollerHostOptions
{
    /// <summary>Optional level folder or <c>world.json</c>. When null, plays the built-in <see cref="RescueTrail"/>.</summary>
    public string? Level { get; init; }
    public string LevelsFolder { get; init; } = LevelFiles.Root;
}

/// <summary>Stampede rescue run (or roaming wilds on an existing level).</summary>
public sealed class StampedeGame : SideScrollerHost
{
    private readonly string _levelsFolder;
    private readonly string? _customLevel;
    private readonly RescueTrail? _trail;
    private readonly WildsInput _wildsInput;
    private Frontier? _frontier;
    private FrontierView? _frontierView;

    public StampedeGame(StampedeOptions options)
        : base(options, WildsControls.Profile)
    {
        DrawFps = false;
        _levelsFolder = options.LevelsFolder;
        _customLevel = options.Level;
        _trail = options.Level is null ? new RescueTrail() : null;
        _wildsInput = new(Controls);
        RestartCurrentLevel(null);
    }

    public Frontier Frontier => _frontier!;
    protected override bool ShowZonePanel => _trail is null;
    protected override Action<Renderer2D>? TerrainDrawer => _trail is not null ? RescueTrailView.DrawTerrain : null;

    protected override void RestartCurrentLevel(SavedProgress? progress)
    {
        var path = _trail?.Manifest ?? _customLevel!;
        var level = LevelFiles.Load(path, _levelsFolder);
        LoadAndStart(level, isOpenedWorld: false, progress: null);
    }

    protected override void OnSessionCreated(LevelSession session, LevelData level, bool isOpenedWorld)
    {
        base.OnSessionCreated(session, level, isOpenedWorld);
        var layout = _trail is not null ? RescueTrail.Layout : FrontierLayout.Roaming;
        _frontier = new(session.World, layout);
        _frontierView = new(session.Scene, _frontier, level, Controls);
        session.CustomEvent += OnCustomEvent;
        session.Quieted += _wildsInput.Reset;
    }

    protected override void OnSessionDisposing(LevelSession session)
    {
        session.CustomEvent -= OnCustomEvent;
        session.Quieted -= _wildsInput.Reset;
        _frontierView?.Dispose();
        _frontierView = null;
        _frontier?.Dispose();
        _frontier = null;
    }

    protected override bool OnUpdateWhilePlaying(InputState input, FrameTime time)
    {
        if (!input.IsSuppressed && input.Keyboard.WasPressed(Keys.F4))
        {
            RestartCurrentLevel(null);
            input.CancelButtons();
            return true;
        }
        return false;
    }

    protected override void OnStepSession(LevelSession session, InputState input)
    {
        session.HandleDebugKeys(input);
        _frontier!.Input = _wildsInput.Capture(input);
        session.Step(session.Input.Capture(input));
    }

    protected override void OnDrawOverlayHud(Renderer2D renderer, LevelSession session) =>
        _frontierView?.DrawHud(renderer);

    private void OnCustomEvent(WorldEvent occurrence)
    {
        if (occurrence is WildImpact impact)
            FrontierView.PresentImpact(impact, Session.PlayerState.Position, Session.WorldSounds, Session.Camera);
    }

    protected override void OnDisposing() => _trail?.Dispose();
}
