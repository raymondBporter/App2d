using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Rendering;
using Microsoft.Xna.Framework.Graphics;
using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;

namespace App2d.Core.Hosting;

public sealed partial class GameHost : IDisposable
{
    private const double FixedDeltaSeconds = 1d / 60d;
    private const int MaxTicksPerFrame = 2;
    private const double TargetFrameSeconds = 1d / 60d;
    private const double MaximumFrameSeconds = 0.1d;
    private readonly Game2D _game;
    private readonly Form _window;
    private readonly GraphicsSurface2D _surface;
    private readonly InputState _input = new();
    private Renderer2D? _renderer;
    private readonly IGameToolUi2D? _toolUi;
    private readonly Stopwatch _clock = new();
    private FrameTime _frameTime;
    private FrameTime _renderFrameTime;
    private double _accumulator;
    private double _previousTime;
    private double _nextFrameTime;
    private double _simulationTime;
    private double _nextTitleUpdateTime;
    private long _advancedFrameNumber = -1;
    private float _frameUpdateMs;
    private float _frameRenderMs;
    private int _frameTicks;
    private bool _closeRequested;

    private bool _disposed;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMessage
    {
        public nint Handle;
        public uint Message;
        public nint WParam;
        public nint LParam;
        public uint Time;
        public int X;
        public int Y;
    }

    [LibraryImport("user32.dll", EntryPoint = "PeekMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PeekMessage(out NativeMessage message, nint windowHandle, uint filterMin, uint filterMax, uint removeFlags);

    [LibraryImport("winmm.dll")]
    private static partial uint timeBeginPeriod(uint period);

    [LibraryImport("winmm.dll")]
    private static partial uint timeEndPeriod(uint period);

    public GameHost(Game2D game)
    {
        _game = game;
        _surface = new GraphicsSurface2D();
        _surface.RenderFrame += RenderSurface;
        _surface.DeviceDisposing += ReleaseRenderer;
        _surface.Dock = DockStyle.Fill;
        _surface.TabStop = true;
        _window = new Form
        {
            Text = game.WindowTitle,
            ClientSize = new Size(2000, 1400),
            StartPosition = FormStartPosition.CenterScreen,
            WindowState = FormWindowState.Maximized
        };

        _window.Controls.Add(_surface);
        _input.Attach(_window, _surface);
        _toolUi = game.ToolUi;
        _toolUi?.Attach(_surface);
        _window.FormClosed += (_, _) => Application.Idle -= OnIdle;
        _window.Shown += (_, _) => _surface.Focus();
    }

    public void Run()
    {
        _game.Initialize();
        _clock.Start();
        _nextFrameTime = _clock.Elapsed.TotalSeconds;
        Application.Idle += OnIdle;
        var previousLatencyMode = GCSettings.LatencyMode;
        GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
        _ = timeBeginPeriod(1);
        try
        {
            Application.Run(_window);
        }
        finally
        {
            _ = timeEndPeriod(1);
            GCSettings.LatencyMode = previousLatencyMode;
            Application.Idle -= OnIdle;
        }
    }

    private void OnIdle(object? sender, EventArgs e)
    {
        while (!_disposed && !_closeRequested && !PeekMessage(out _, 0, 0, 0, 0))
        {
            var now = _clock.Elapsed.TotalSeconds;
            var remaining = _nextFrameTime - now;
            if (remaining > 0.003d)
            {
                Thread.Sleep(1);
                continue;
            }
            if (remaining > 0d)
            {
                Thread.SpinWait(64);
                continue;
            }

            StepFrame(now);
        }
    }

    private void StepFrame(double totalTime)
    {
        // Lock to 60 Hz when frames finish on time, and run smoothly without a VSync/timer cliff when late.
        _nextFrameTime = totalTime - _nextFrameTime > TargetFrameSeconds
            ? totalTime + TargetFrameSeconds
            : _nextFrameTime + TargetFrameSeconds;
        var elapsedSeconds = Math.Clamp(totalTime - _previousTime, 0d, MaximumFrameSeconds);
        _previousTime = totalTime;
        _accumulator = Math.Min(_accumulator + elapsedSeconds, MaximumFrameSeconds);
        _renderFrameTime = new FrameTime((float)elapsedSeconds, totalTime, _renderFrameTime.FrameNumber + 1);

        var deviceWidth = Math.Max(1, _surface.ClientSize.Width);
        var deviceHeight = Math.Max(1, _surface.ClientSize.Height);
        _input.SetDeviceMapping(_surface.ClientSize, deviceWidth, deviceHeight);
        _game.Camera.SetViewport(deviceWidth, deviceHeight);

        var gc0Before = GC.CollectionCount(0);
        var gc1Before = GC.CollectionCount(1);
        var gc2Before = GC.CollectionCount(2);
        var bakesBefore = RenderGraphic.MeshCacheBakeCount;
        _frameUpdateMs = 0f;
        _frameRenderMs = 0f;
        _frameTicks = 0;

        // Painting drives the UI first, then simulation, then the world and tool UI rendering.
        _surface.Refresh();
        // Minimized surfaces do not paint, but the fixed simulation still advances.
        if (_advancedFrameNumber != _renderFrameTime.FrameNumber)
        {
            AdvanceGame();
        }

        var workMs = (float)((_clock.Elapsed.TotalSeconds - totalTime) * 1000d);
        _game.RecordFrameMetrics(
            (float)(elapsedSeconds * 1000d),
            workMs,
            _frameUpdateMs,
            _frameRenderMs,
            (float)_surface.LastPresentMilliseconds,
            _frameTicks,
            GC.CollectionCount(0) - gc0Before,
            GC.CollectionCount(1) - gc1Before,
            GC.CollectionCount(2) - gc2Before,
            RenderGraphic.MeshCacheBakeCount - bakesBefore,
            totalTime);

        if (_closeRequested)
        {
            _window.Close();
        }
    }

    private void AdvanceGame()
    {
        _advancedFrameNumber = _renderFrameTime.FrameNumber;
        if (_game.ExitOnEscape && _input.Keyboard.WasPressed(Keys.Escape))
        {
            _input.EndFrame();
            _closeRequested = true;
            return;
        }

        var updateStart = Stopwatch.GetTimestamp();
        while (_accumulator >= FixedDeltaSeconds && _frameTicks < MaxTicksPerFrame)
        {
            _input.PollGamepad();
            _simulationTime += FixedDeltaSeconds;
            _frameTime = new FrameTime(
                (float)FixedDeltaSeconds,
                _simulationTime,
                _frameTime.FrameNumber + 1);
            _game.Update(_frameTime, _input);
            _input.EndFrame();
            if (_game.ExitRequested)
            {
                _closeRequested = true;
                return;
            }
            _accumulator -= FixedDeltaSeconds;
            _frameTicks++;
        }

        if (_accumulator >= FixedDeltaSeconds)
        {
            _accumulator %= FixedDeltaSeconds;
        }

        _game.AdvancePresentation(_renderFrameTime);
        _frameUpdateMs = (float)Stopwatch.GetElapsedTime(updateStart).TotalMilliseconds;

        if (_renderFrameTime.TotalSeconds >= _nextTitleUpdateTime)
        {
            var title = _game.WindowTitle;
            if (!string.Equals(_window.Text, title, StringComparison.Ordinal))
            {
                _window.Text = title;
            }

            _nextTitleUpdateTime = _renderFrameTime.TotalSeconds + 0.25d;
        }
    }

    private void RenderSurface(GraphicsDevice device, int width, int height)
    {
        var toolUiStart = Stopwatch.GetTimestamp();
        _toolUi?.BeginFrame(device, _renderFrameTime);
        _input.SetToolCapture(_toolUi?.CaptureKeyboard ?? false, _toolUi?.CaptureMouse ?? false);
        var toolUiMs = Stopwatch.GetElapsedTime(toolUiStart).TotalMilliseconds;
        if (_advancedFrameNumber != _renderFrameTime.FrameNumber)
        {
            AdvanceGame();
        }

        var renderStart = Stopwatch.GetTimestamp();
        _renderer ??= new Renderer2D(_game.Camera, device);
        _renderer.BeginFrame(width, height, (float)_renderFrameTime.TotalSeconds);
        try
        {
            _game.RenderFrame(_renderer, _renderFrameTime);
        }
        finally
        {
            _renderer.EndFrame();
        }
        _toolUi?.Render();
        _frameRenderMs = (float)(toolUiMs + Stopwatch.GetElapsedTime(renderStart).TotalMilliseconds);
    }

    private void ReleaseRenderer()
    {
        _toolUi?.ReleaseDevice();
        _renderer?.Dispose();
        _renderer = null;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Application.Idle -= OnIdle;
        ReleaseRenderer();
        _toolUi?.Dispose();
        _surface.Dispose();
        _window.Dispose();
        _game.Dispose();
    }
}
