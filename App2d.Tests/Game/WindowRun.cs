using App2d.Core;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Tests.Rendering;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Tests.Game;

/// <summary>
/// The real game run frame by frame the way its window does it, with the tool windows drawn over it. A key or a click reaches
/// both the game's input and the tool windows.
/// </summary>
internal sealed class WindowRun : IDisposable
{
    private readonly GraphicsTestContext _graphics;
    private readonly Renderer2D _renderer;
    private readonly int _width, _height;
    private long _ticks, _frames;

    public WindowRun(GameOptions options, int width, int height)
    {
        (_width, _height) = (width, height);
        _graphics = new(width: width, height: height);
        Game = new(options);
        _renderer = new(Game.Camera, _graphics.Device);
        Surface = new() { Size = new(width, height) };
        Target = RenderCapture2D.CreateTarget(_graphics.Device, width, height);
        Tools.Attach(Surface);
        Surface.GainFocus();
        Game.Camera.SetViewport(width, height);
        Game.Initialize();
        // Dear ImGui holds the keyboard for its first couple of frames, until its empty fallback window goes away.
        Frames(6);
    }

    public SideScrollerGame Game { get; }
    public ToolUi Tools => (ToolUi)Game.ToolUi!;
    public InputState Input { get; } = new();
    public FocusedSurface Surface { get; }
    /// <summary>The last frame.</summary>
    public RenderTarget2D Target { get; }

    public void Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _frames++;
            var time = new FrameTime(1f / 60f, _frames / 60.0, _frames);
            Tools.BeginFrame(_graphics.Device, time);
            Input.SetToolCapture(Tools.CaptureKeyboard, Tools.CaptureMouse);
            for (var step = 0; step < 2; step++)
            {
                _ticks++;
                Game.Update(new FrameTime(World.TickSeconds, _ticks * (double)World.TickSeconds, _ticks), Input);
                Input.EndFrame();
            }

            Game.AdvancePresentation(time);
            using (_graphics.Device.UseRenderTarget(Target, Color4b.Black))
            {
                _renderer.BeginFrame(_width, _height);
                Game.RenderFrame(_renderer, time);
                _renderer.EndFrame();
                Tools.Render();
            }
        }
    }

    public void Tap(Keys key)
    {
        Surface.Press(key);
        Input.SetKey(key & Keys.KeyCode, true);
        Frames(1);
        Surface.Release(key);
        Input.SetKey(key & Keys.KeyCode, false);
        Frames(1);
    }

    public void Click(Point at)
    {
        Surface.PressMouse(at, MouseButtons.Left);
        Frames(1);
        Surface.ReleaseMouse(at, MouseButtons.Left);
        Frames(2);
    }

    public void Dispose()
    {
        Tools.ReleaseDevice();
        Target.Dispose();
        Surface.Dispose();
        _renderer.Dispose();
        Game.Dispose();
        _graphics.Dispose();
    }

    /// <summary>A control that can be told it has the keyboard, as the game's window does.</summary>
    public sealed class FocusedSurface : Control
    {
        public void GainFocus() => OnGotFocus(EventArgs.Empty);
        public void Press(Keys key) => OnKeyDown(new(key));
        public void Release(Keys key) => OnKeyUp(new(key));
        public void PressMouse(Point at, MouseButtons button) => OnMouseDown(new(button, 1, at.X, at.Y, 0));
        public void ReleaseMouse(Point at, MouseButtons button) => OnMouseUp(new(button, 1, at.X, at.Y, 0));
    }
}
