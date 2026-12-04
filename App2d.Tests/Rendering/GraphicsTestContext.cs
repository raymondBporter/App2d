using Microsoft.Xna.Framework.Graphics;

namespace App2d.Tests.Rendering;

[CollectionDefinition("Graphics", DisableParallelization = true)]
public sealed class GraphicsCollection;

internal sealed class GraphicsTestContext : IDisposable
{
    private readonly Form _window = new();
    public GraphicsDevice Device { get; }
    public RenderTarget2D Target { get; }

    public GraphicsTestContext(DepthFormat depthFormat = DepthFormat.None, int width = 128, int height = 128)
    {
        _window.ClientSize = new Size(width, height);
        Device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, new PresentationParameters
        {
            DeviceWindowHandle = _window.Handle,
            BackBufferWidth = width,
            BackBufferHeight = height,
            DepthStencilFormat = depthFormat,
            IsFullScreen = false,
            PresentationInterval = PresentInterval.Immediate
        });
        Target = new RenderTarget2D(Device, width, height, false, SurfaceFormat.Color, depthFormat);
        Device.SetRenderTarget(Target);
    }

    public Color4b[] ReadPixels()
    {
        Device.SetRenderTarget(null);
        var pixels = new Color4b[Target.Width * Target.Height];
        Target.GetData(pixels);
        Device.SetRenderTarget(Target);
        return pixels;
    }

    public void Dispose()
    {
        Device.SetRenderTarget(null);
        Target.Dispose();
        Device.Dispose();
        _window.Dispose();
    }
}
