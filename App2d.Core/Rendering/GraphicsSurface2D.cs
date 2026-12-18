using System.Diagnostics;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Core.Rendering;

/// <summary>A Direct3D-backed MonoGame surface hosted in a WinForms control. The game host and the tool windows share it.</summary>
public sealed class GraphicsSurface2D : Control
{
    private GraphicsDevice? _device;
    public event Action<GraphicsDevice, int, int>? RenderFrame;
    public event Action? DeviceDisposing;
    internal double LastPresentMilliseconds { get; private set; }

    /// <summary>Depth buffer format for the swap chain. The game needs a depth buffer; flat tool views can pass <see cref="DepthFormat.None"/>.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public DepthFormat DepthStencilFormat { get; init; } = DepthFormat.Depth24;

    public GraphicsSurface2D()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque, true);
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0 || !Visible ||
            FindForm()?.WindowState == FormWindowState.Minimized)
        {
            return;
        }

        if (_device?.GraphicsDeviceStatus == GraphicsDeviceStatus.Lost)
        {
            ReleaseDevice();
        }

        if (_device is null)
        {
            _device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, CreateParameters());
        }
        else if (_device.PresentationParameters.BackBufferWidth != ClientSize.Width ||
                    _device.PresentationParameters.BackBufferHeight != ClientSize.Height ||
                    _device.GraphicsDeviceStatus == GraphicsDeviceStatus.NotReset)
        {
            _device.Reset(CreateParameters());
        }

        RenderFrame?.Invoke(_device, ClientSize.Width, ClientSize.Height);
        var presentStart = Stopwatch.GetTimestamp();
        _device.Present();
        LastPresentMilliseconds = Stopwatch.GetElapsedTime(presentStart).TotalMilliseconds;
    }

    private PresentationParameters CreateParameters() =>
        new()
        {
            DeviceWindowHandle = Handle,
            BackBufferWidth = ClientSize.Width,
            BackBufferHeight = ClientSize.Height,
            BackBufferFormat = SurfaceFormat.Color,
            DepthStencilFormat = DepthStencilFormat,
            IsFullScreen = false,
            PresentationInterval = PresentInterval.Immediate,
            MultiSampleCount = 2
        };

    protected override void OnHandleDestroyed(EventArgs e)
    {
        ReleaseDevice();
        base.OnHandleDestroyed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ReleaseDevice();
        }

        base.Dispose(disposing);
    }

    private void ReleaseDevice()
    {
        if (_device is null)
        {
            return;
        }

        DeviceDisposing?.Invoke();
        _device.Dispose();
        _device = null;
    }
}
