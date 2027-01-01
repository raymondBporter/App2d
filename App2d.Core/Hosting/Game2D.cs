using App2d.Core.Assets;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Input;
using App2d.Core.Physics;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Core.Rendering.Textures;
using App2d.Core.Validation;
using App2d.Rendering;
using System.Diagnostics;

namespace App2d.Core.Hosting;

public abstract class Game2D : IDisposable
{
    private readonly record struct FrameMetrics(
        float FrameDeltaMs,
        float WorkMs,
        float UpdateMs,
        float RenderMs,
        float PresentMs,
        int Ticks,
        int Gen0,
        int Gen1,
        int Gen2,
        int CacheBakes,
        int BroadPairs,
        int NarrowTests,
        bool StaticChanged,
        double TimestampSeconds);

    private float _smoothedFrameSeconds;
    private readonly float[] _recentFrameMs = new float[180];
    private int _recentFrameIndex;
    private int _recentFrameCount;
    private FrameMetrics _lastFrame;
    private FrameMetrics? _lastSpike;
    private int _lastStaticCount = -1;

    protected Game2D() => DebugPanel.Section("Draw")
        .Toggle("Graphics", () => DrawGraphics, value => DrawGraphics = value, "Draw game graphics. World debug and UI remain visible when disabled.")
        .Toggle("Grid", () => DrawGrid, value => DrawGrid = value, "Overlay the world-space debug grid.")
        .Toggle("FPS", () => DrawFps, value => DrawFps = value, "Show a smoothed FPS and frame-time overlay.")
        .Toggle("Collision shapes", () => DrawCollisionShapes, value => DrawCollisionShapes = value, "Overlay every collider that is switched on: bodies, and the sensors where things hurt, guard and hit.")
        .Toggle("Skeletons", () => DrawSkeletons, value => DrawSkeletons = value, "Show bones and joints in each character's current pose.");

    public Camera2D Camera { get; } = new();
    public ParallaxBackground2D Background { get; } = [];
    /// <summary>The physics world whose colliders the collision-shape debug overlay draws. A game sets it whenever it builds a new one.</summary>
    public PhysicsWorld2D? PhysicsWorld { get; protected set; }
    public Scene2D Scene { get; } = [];
    public TextureCache2D Textures { get; } = new(AssetPaths.Current.Runtime);
    /// <summary>Debug controls shown by the game's tool UI. Engine toggles register here; games add their own.</summary>
    public DebugPanel DebugPanel { get; } = new();
    /// <summary>Draw game graphics. World debug and UI stay visible when off.</summary>
    public bool DrawGraphics { get; set; } = true;
    public bool DrawGrid { get; set; }
    public bool DrawFps { get; set; } = true;
    protected virtual float FpsOverlayTop => 24f;
    public bool DrawCollisionShapes { get; set; }
    public bool DrawSkeletons { get; set; }
    public virtual string WindowTitle => "App2d";
    public virtual bool ExitOnEscape => true;
    public bool ExitRequested { get; protected set; }
    protected virtual Color4b BackgroundColor => DebugTheme.Background;
    /// <summary>How strongly the world (background and scene) is desaturated to single-channel greyscale: 0 is full color, 1 is monochrome.</summary>
    protected virtual float WorldDesaturation => 0f;
    public virtual IGameToolUi2D? ToolUi => null;

    public virtual void Initialize()
    {
    }
    public abstract void Update(FrameTime time, InputState input);
    public virtual void AdvancePresentation(FrameTime time)
    {
    }

    /// <summary>Called between BeginFrame and EndFrame. Game graphics, then colored world overlays, then world debug, then UI.</summary>
    public void RenderFrame(Renderer2D renderer, FrameTime time)
    {
        renderer.Desaturation = DrawGraphics ? WorldDesaturation : 0f;
        renderer.Clear(DrawGraphics ? BackgroundColor : DebugTheme.Background);
        if (DrawGraphics)
        {
            renderer.Draw(Background);
            Render(renderer);
        }

        renderer.Desaturation = 0f;
        if (DrawGraphics)
        {
            RenderWorldOverlay(renderer);
        }

        RenderWorldDebug(renderer);
        RenderUI(renderer, time);
    }

    /// <summary>Game graphics only. The frame is already cleared; debug and UI draw afterward.</summary>
    public virtual void Render(Renderer2D renderer) => renderer.Draw(Scene);

    /// <summary>World-space graphics drawn in full color over the world, even while <see cref="WorldDesaturation"/> is active.</summary>
    protected virtual void RenderWorldOverlay(Renderer2D renderer) { }

    public virtual void Dispose()
    {
        Textures.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// The colours the collision overlay draws a collider in: one pair for what is solid, another for sensors. A game whose
    /// layers mean something can say more.
    /// </summary>
    protected virtual (Color4b Fill, Color4b Outline) DebugColors(Collider2D collider) =>
        Ensure.RequireNotNull(collider).IsSensor ? (DebugTheme.SensorFill, DebugTheme.SensorOutline) : (DebugTheme.ColliderFill, DebugTheme.ColliderOutline);

    /// <summary>World-space diagnostics over the game. Call base to include the grid, collision shapes and skeletons.</summary>
    public virtual void RenderWorldDebug(Renderer2D renderer)
    {
        if (DrawGrid)
        {
            DrawDebugGrid(renderer);
        }

        if (DrawCollisionShapes && PhysicsWorld is { } physicsWorld)
        {
            // Straight from the collision system: every collider that is switched on, whoever made it and whatever for.
            var colliders = physicsWorld.CollisionSystem.Colliders;
            for (var index = 0; index < colliders.Count; index++)
            {
                var collider = colliders[index];
                if (collider.IsEnabled)
                {
                    var (fill, outline) = DebugColors(collider);
                    renderer.DrawScreenOverlay(collider, fill, outline, 2f);
                }
            }
        }

        if (DrawSkeletons)
        {
            foreach (var item in Scene)
                DrawItemSkeletons(renderer, item);
        }
    }

    private static void DrawItemSkeletons(Renderer2D renderer, IRenderable2D item)
    {
        if (item is CharacterVisual2D character)
            renderer.DrawSkeleton(character);
        else if (item is RenderGroup2D { IsVisible: true } group)
            foreach (var part in group)
                DrawItemSkeletons(renderer, part);
    }

    internal void RecordFrameMetrics(
        float frameDeltaMs,
        float workMs,
        float updateMs,
        float renderMs,
        float presentMs,
        int ticks,
        int gen0,
        int gen1,
        int gen2,
        int cacheBakes,
        double totalSeconds)
    {
        var broadPairs = 0;
        var narrowTests = 0;
        var staticChanged = false;
        if (PhysicsWorld is { } physics)
        {
            var collision = physics.CollisionSystem;
            broadPairs = physics.LastCandidatePairCount;
            narrowTests = collision.LastCandidatePairCount;
            var staticCount = collision.StaticBroadPhase.Count;
            staticChanged = _lastStaticCount >= 0 && staticCount != _lastStaticCount;
            _lastStaticCount = staticCount;
        }

        _lastFrame = new FrameMetrics(
            frameDeltaMs, workMs, updateMs, renderMs, presentMs, ticks,
            gen0, gen1, gen2, cacheBakes, broadPairs, narrowTests, staticChanged, totalSeconds);

        if (totalSeconds > 2d && frameDeltaMs > 0f)
        {
            _recentFrameMs[_recentFrameIndex] = frameDeltaMs;
            _recentFrameIndex = (_recentFrameIndex + 1) % _recentFrameMs.Length;
            if (_recentFrameCount < _recentFrameMs.Length)
            {
                _recentFrameCount++;
            }
        }

        if (totalSeconds > 2d && (workMs >= 22f || frameDeltaMs >= 22f))
        {
            Debug.WriteLine($"[Spike @ {totalSeconds:0.0}s] {FormatSpike(_lastFrame)}");
            if (_lastSpike is not { } prev ||
                totalSeconds - prev.TimestampSeconds > 5d ||
                MathF.Max(workMs, frameDeltaMs) >= MathF.Max(prev.WorkMs, prev.FrameDeltaMs))
            {
                _lastSpike = _lastFrame;
            }
        }
    }

    private static string FormatSpike(FrameMetrics s, int? ageSeconds = null)
    {
        var age = ageSeconds is { } seconds ? $" ({seconds}s)" : string.Empty;
        var text = $"spike {MathF.Max(s.WorkMs, s.FrameDeltaMs):0.0}ms{age}: gap {s.FrameDeltaMs:0.0} upd {s.UpdateMs:0.0}(t={s.Ticks}) rnd {s.RenderMs:0.0} prs {s.PresentMs:0.0}";
        if (s.Gen0 > 0 || s.Gen1 > 0 || s.Gen2 > 0) text += $" gc {s.Gen0}/{s.Gen1}/{s.Gen2}";
        if (s.CacheBakes > 0) text += $" bake={s.CacheBakes}";
        if (s.StaticChanged) text += " chunk!";
        if (s.BroadPairs > 0 || s.NarrowTests > 0) text += $" phys {s.BroadPairs}/{s.NarrowTests}";
        return text;
    }

    /// <summary>HUD, menus, and screen-space diagnostic labels. Call base to include the FPS display.</summary>
    public virtual void RenderUI(Renderer2D renderer, FrameTime time)
    {
        if (!DrawFps)
        {
            return;
        }

        if (time.DeltaSeconds > 0f)
        {
            _smoothedFrameSeconds = _smoothedFrameSeconds <= 0f
                ? time.DeltaSeconds
                : float.Lerp(_smoothedFrameSeconds, time.DeltaSeconds, 0.1f);
        }

        if (_smoothedFrameSeconds <= 0f)
        {
            return;
        }

        var maxRecentMs = 0f;
        for (var i = 0; i < _recentFrameCount; i++)
        {
            if (_recentFrameMs[i] > maxRecentMs)
            {
                maxRecentMs = _recentFrameMs[i];
            }
        }

        var text = maxRecentMs > 0f
            ? $"{1f / _smoothedFrameSeconds:0.0} FPS (min {1000f / maxRecentMs:0.0})   {_smoothedFrameSeconds * 1000f:0.0} ms"
            : $"{1f / _smoothedFrameSeconds:0.0} FPS   {_smoothedFrameSeconds * 1000f:0.0} ms";
        if (_lastFrame.TimestampSeconds > 0d)
        {
            text += $"\nupd {_lastFrame.UpdateMs:0.0}(t={_lastFrame.Ticks})  rnd {_lastFrame.RenderMs:0.0}  prs {_lastFrame.PresentMs:0.0}  phys {_lastFrame.BroadPairs}/{_lastFrame.NarrowTests}";
        }

        if (_lastSpike is { } s)
        {
            var age = Math.Max(0, (int)(time.TotalSeconds - s.TimestampSeconds));
            text += $"\n{FormatSpike(s, age)}";
        }

        renderer.DrawScreenLabel(text, new Vector2f(Math.Max(24f, Camera.ViewportSize.X - renderer.MeasureScreenText(text) - 52f), FpsOverlayTop));
    }

    private static void DrawDebugGrid(Renderer2D renderer, float spacing = 50f, int majorLineEvery = 5)
    {
        var view = renderer.View;
        var visible = view.VisibleWorldBounds;
        for (var x = (int)MathF.Floor(visible.Left / spacing); x <= (int)MathF.Ceiling(visible.Right / spacing); x++)
        {
            renderer.DrawScreenSegment(
                view.WorldToDevice(new(x * spacing, visible.Bottom)),
                view.WorldToDevice(new(x * spacing, visible.Top)),
                x == 0 ? DebugTheme.GridAxis : x % majorLineEvery == 0 ? DebugTheme.GridMajor : DebugTheme.GridMinor,
                x == 0 ? 2f : 1f);
        }

        for (var y = (int)MathF.Floor(visible.Bottom / spacing); y <= (int)MathF.Ceiling(visible.Top / spacing); y++)
        {
            renderer.DrawScreenSegment(
                view.WorldToDevice(new(visible.Left, y * spacing)),
                view.WorldToDevice(new(visible.Right, y * spacing)),
                y == 0 ? DebugTheme.GridAxis : y % majorLineEvery == 0 ? DebugTheme.GridMajor : DebugTheme.GridMinor,
                y == 0 ? 2f : 1f);
        }
    }
}
