using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Rendering;
using System.Collections.Immutable;
using System.Numerics;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class RenderEffectPipelineTests
{
    [Fact]
    public void TwoDrawsShareLocalMarkingsAndComposeVertexEffectsBeforePlacement()
    {
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        var shape = Rectangle2D.FromSize(20, 20);
        var rightHalf = new RightHalf();
        RenderMaterial2D material = new() { Fill = "#0000ff" };
        ImmutableArray<RenderEffect2D> effects =
        [
            new WaveEffect2D(new(5, 0), Vector2f.Zero, 1),
            rightHalf,
            new DoubleX()
        ];

        renderer.BeginFrame(128, 128, MathF.PI / 2);
        renderer.Clear(Color4b.White);
        renderer.Draw(shape, material, effects);
        renderer.Draw(shape, material, Matrix3x2.CreateTranslation(0, 32), effects);
        renderer.EndFrame();

        var pixels = graphics.ReadPixels();
        foreach (var y in new[] { 64, 32 })
        {
            Color4b At(int x) => pixels[y * 128 + x];
            // Local X first shifts by 5, then doubles: left edge -10, center 10, right edge 30.
            Assert.Equal(Color4b.White, At(52));
            Assert.Equal(Color4b.Blue, At(56));
            Assert.Equal(Color4b.Blue, At(72));
            Assert.Equal(Color4b.Red, At(76));
            Assert.Equal(Color4b.Red, At(92));
            Assert.Equal(Color4b.White, At(96));
        }
        Assert.Equal(1, rightHalf.Preparations);
    }

    private sealed record DoubleX : VertexEffect2D
    {
        public override Vector2f Deform(Vector2f point, float time) => new(2 * point.X, point.Y);
    }

    private sealed record RightHalf : MarkingEffect2D
    {
        public int Preparations { get; private set; }

        public override void Prepare(Shape2D shape, List<PaintPatch> output)
        {
            Preparations++;
            output.Add(new("#ff0000", [new(0, -20), new(20, -20), new(20, 20), new(0, 20)]));
        }
    }
}
