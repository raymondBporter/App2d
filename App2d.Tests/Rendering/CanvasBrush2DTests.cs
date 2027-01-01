using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Rendering;
using App2d.Rendering;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class CanvasBrush2DTests
{
    [Fact]
    public void LayeredMeshCanvasSupportsWorldUnitsRoundCapsAndOutlinedEllipses()
    {
        var mesh = new LayeredMesh { PixelsPerUnit = 2f, Layer = 1.5f };
        ICanvas2D canvas = mesh;

        canvas.StrokeSegment(new(0, 0), new(10, 0), Color4b.White, 4f, LineCap2D.Round);
        Assert.Equal(-2f, mesh.Min.X, 2);
        Assert.Equal(12f, mesh.Max.X, 2);
        Assert.Equal(4f, mesh.Max.Y - mesh.Min.Y, 2);

        mesh.Clear();
        mesh.Layer = 1.5f;
        canvas.DrawEllipse(new(5, 3), new(6, 2), Color4b.Lime, Color4b.Red, 1f);
        Assert.True(mesh.TriangleCount > 12);
        Assert.Contains(mesh.Vertices.ToArray(), v => v.Color == Color4b.Lime);
        Assert.Contains(mesh.Vertices.ToArray(), v => v.Color == Color4b.Red);
        foreach (var vertex in mesh.Vertices) Assert.Equal(1.5f, vertex.Layer);
    }

    [Fact]
    public void BrushDrawsTransformedPrimitivesAndMaterialsIntoLayeredMesh()
    {
        var mesh = new LayeredMesh { PixelsPerUnit = 2f };
        var ink = new Color4b(30, 30, 40);
        var material = RenderMaterial2D.FromColors(Color4b.Cyan, Color4b.Yellow, 2f);

        var scaled = CanvasBrush2D.Scaled(mesh, new(10, 5), -2f, 0.5f, 2f, ink);
        Assert.Equal(new Vector2f(4, 7), scaled.Point(3, 4));
        scaled.Oval(0, 0, 5, 4, Color4b.Lime, 1f);
        scaled.InkedLine(0, 0, 4, 0, Color4b.White, 2f, 1f, LineCap2D.Round);
        scaled.Dot(1, 2, 1.5f, Color4b.Gold, 0.5f);

        var rotated = CanvasBrush2D.At(mesh, new(20, 0), ink, MathF.PI * 0.5f);
        rotated.Oval(0, 0, 8, 2, material);
        rotated.Box(-2, -2, 4, 4, material);
        rotated.Tri(0, 0, 4, 0, 2, 3, material);

        var vertices = mesh.Vertices.ToArray();
        Assert.Contains(vertices, v => v.Color == Color4b.Lime);
        Assert.Contains(vertices, v => v.Color == ink);
        Assert.Contains(vertices, v => v.Color == Color4b.Cyan);
        Assert.Contains(vertices, v => v.Color == Color4b.Yellow);
        foreach (var v in vertices)
        {
            Assert.True(float.IsFinite(v.Position.X) && float.IsFinite(v.Position.Y));
            Assert.Equal(0f, v.Position.Z);
        }
    }

    [Fact]
    public void BrushRendersIdenticalShapesOntoRenderer2D()
    {
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        var ink = Color4b.White;
        var material = RenderMaterial2D.FromColors(Color4b.Blue, Color4b.Red, 4f);

        renderer.BeginFrame(128, 128);
        renderer.Clear(Color4b.Transparent);
        var brush = CanvasBrush2D.Scaled(renderer, Vector2f.Zero, -1f, 0.5f, 1f, ink);
        brush.Oval(0, 0, 24, 24, Color4b.Lime, 4f);
        brush.Box(-30, -40, 16, 16, material);
        brush.Dot(0, 40, 6, Color4b.Gold, 3f);
        renderer.EndFrame();

        var pixels = graphics.ReadPixels();
        // Oval centered at (0,0) with radii (24, 12) due to scaleY = 0.5
        Assert.Equal(Color4b.Lime, pixels[64 * 128 + 64]);
        Assert.Equal(Color4b.Lime, pixels[64 * 128 + 64 + 18]);
        Assert.Equal(Color4b.White, pixels[(64 - 12) * 128 + 64]);
        Assert.Equal(Color4b.Transparent, pixels[(64 + 18) * 128 + 64]);
        // Box mirrored across X -> world X in [14, 30], world Y in [-20, -12] -> screen X in [78, 94], Y in [76, 84]
        Assert.Equal(Color4b.Blue, pixels[80 * 128 + 86]);
        Assert.Equal(Color4b.Red, pixels[80 * 128 + 94]);
        // Dot at world (0, 20) -> screen (64, 44) with gold center and white border
        Assert.Equal(Color4b.Gold, pixels[44 * 128 + 64]);
        Assert.Equal(Color4b.White, pixels[37 * 128 + 64]);
    }

    [Fact]
    public void ScreenCanvasDrawsInScreenPixelsRegardlessOfCameraZoom()
    {
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(new Camera2D { Position = new(500, -300), Zoom = 3f }, graphics.Device);

        renderer.BeginFrame(128, 128);
        renderer.Clear(Color4b.Transparent);
        var brush = CanvasBrush2D.At(renderer.Screen, new(64, 64), Color4b.White);
        brush.Box(-20, -20, 40, 40, Color4b.Lime, 4f);
        brush.Line(-20, 35, 20, 35, Color4b.Red, 4f);
        renderer.EndFrame();

        var pixels = graphics.ReadPixels();
        Assert.Equal(Color4b.Lime, pixels[64 * 128 + 64]);
        Assert.Equal(Color4b.White, pixels[64 * 128 + 84]);
        Assert.Equal(Color4b.Lime, pixels[64 * 128 + 80]);
        Assert.Equal(Color4b.Red, pixels[99 * 128 + 64]);
        Assert.Equal(Color4b.Transparent, pixels[95 * 128 + 64]);
    }
}
