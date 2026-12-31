using App2d.Core.Geometry.Primitives;
using App2d.Core.Library.Effects;
using App2d.Core.Library.Effects.Spells;
using App2d.Core.Rendering;

namespace App2d.Tests.Rendering;

public sealed class EffectLibraryTests
{
    [Theory]
    [InlineData(0f, 4f)]
    [InlineData(.5f, 8f)]
    [InlineData(2f, 2f)]
    public void StrokesKeepTheirPixelWidthAndFlatEnds(float scale, float expectedWidth)
    {
        var mesh = new LayeredMesh { PixelsPerUnit = scale };
        ICanvas2D canvas = mesh;
        canvas.StrokeSegment(default, default, Color4b.White, 4);
        Assert.Equal(0, mesh.Count);
        canvas.StrokeSegment(new(2, 0), new(12, 0), Color4b.White, 4);
        Assert.Equal(2, mesh.TriangleCount);
        Assert.Equal(2f, mesh.Min.X);
        Assert.Equal(12f, mesh.Max.X);
        Assert.Equal(expectedWidth, mesh.Max.Y - mesh.Min.Y);
    }

    [Fact]
    public void PathsStayOpenAndPreserveDrawOrderOnTheCurrentLayer()
    {
        var mesh = new LayeredMesh { Layer = 3 };
        ICanvas2D canvas = mesh;
        ReadOnlySpan<Vector2f> path = [new(0, 0), new(4, 5), new(10, 2)];
        var glow = new Color4b(90, 175, 255, 110);
        canvas.StrokePolyline(path, glow, 4);
        Assert.Equal(4, mesh.TriangleCount);
        canvas.FillConvexPolygon(path, Color4b.White);
        Assert.Equal(5, mesh.TriangleCount);
        Assert.Equal(glow, mesh.Vertices[0].Color);
        Assert.Equal(Color4b.White, mesh.Vertices[^1].Color);
        foreach (var vertex in mesh.Vertices) Assert.Equal(3f, vertex.Layer);
    }

    [Fact]
    public void PoisonAuraOnlyNeedsBoundsSeedAndTime()
    {
        var bounds = Rect2f.Create(new(-12, -16), new(12, 16));
        var mesh = new LayeredMesh();
        PoisonArt.Status.DrawAura(mesh, bounds, 7, .25f);
        var first = mesh.Vertices.ToArray();
        Assert.NotEmpty(first);
        mesh.Clear();
        PoisonArt.Status.DrawAura(mesh, bounds, 7, .25f);
        Assert.True(mesh.Vertices.SequenceEqual(first));
        mesh.Clear();
        PoisonArt.Status.DrawAura(mesh, bounds, 8, .25f);
        Assert.False(mesh.Vertices.SequenceEqual(first));
    }

    [Fact]
    public void SpellArtBuildsFiniteGeometryWithoutAGraphicsDevice()
    {
        var mesh = new LayeredMesh { PixelsPerUnit = 2 };
        foreach (var t in new[] { 0f, .5f, 1f })
        {
            Check(() => MeteorArt.DrawFlight(mesh, default, default));
            Check(() => FireballArt.DrawFlight(mesh, default, default));
            Check(() => EnergyBoltArt.DrawCast(mesh, default, t, mirror: true));
            Check(() => LightningArt.DrawImpact(mesh, default, hit: true, seed: 7, fade: t, clock: .25f));
            Assert.True(mesh.Max.Y >= 460);
            Check(() => ExplodeArt.DrawImpact(mesh, default, hit: true, fade: t));
            Check(() => FlamestrikeArt.DrawImpact(mesh, default, default, hit: true, fade: t, clock: .3f));
            Check(() => HealingArt.DrawCast(mesh, default, isSmall: false, progress: t, clock: .3f));
            Check(() => PoisonArt.Status.DrawTick(mesh, default, t));
        }

        void Check(Action draw)
        {
            mesh.Clear();
            draw();
            Assert.True(mesh.TriangleCount > 0);
            foreach (var vertex in mesh.Vertices)
            {
                Assert.True(float.IsFinite(vertex.Position.X) && float.IsFinite(vertex.Position.Y));
                Assert.Equal(0f, vertex.Position.Z);
            }
        }
    }
}
