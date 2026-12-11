using App2d.Core.Geometry.Shapes;
using App2d.Core.Json;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Text.Json;

namespace App2d.Tests.Rendering;

public sealed class RenderEffectSerializationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BuiltInEffectListRoundTripsInPaintOrder(bool useAssetOptions)
    {
        var options = useAssetOptions ? JsonProfiles.Objects : JsonSerializerOptions.Default;
        var polygon = new PaintPatch("#764921", [new(-1, 0), new(0, 1), new(1, 0)]);
        var circle = new PaintPatch("#123456", Circle2D.Create(.2f, new(.5f, .75f)));
        var ellipse = new PaintPatch("#aabbcc", Ellipse2D.Create(new(.1f, .3f), new(-.5f, 0)));
        var spots = new EllipticalSpotsEffect("#432100", 17, 5, new(.15f, .22f), new(.25f, .32f));
        var wave = new WaveEffect2D(new(0, .4f), new(2, 0), 1.5f, .5f);
        RenderEffect2D[] original = [new ClippedMarkingsEffect([polygon, circle, ellipse]), spots, wave];
        var json = JsonSerializer.Serialize(original, options);
        using var document = JsonDocument.Parse(json);
        Assert.Equal(["clippedMarkings", "ellipticalSpots", "wave"],
            document.RootElement.EnumerateArray().Select(effect => effect.GetProperty("kind").GetString()!).ToArray());
        Assert.False(document.RootElement[1].TryGetProperty("corners", out _));
        if (useAssetOptions)
        {
            var shapes = document.RootElement[0].GetProperty("markings");
            Assert.True(shapes[1].GetProperty("shape").TryGetProperty("radius", out _));
            var ellipseShape = shapes[2].GetProperty("shape");
            Assert.True(ellipseShape.TryGetProperty("radii", out _));
            Assert.False(ellipseShape.TryGetProperty("vertices", out _));
        }
        var restored = JsonSerializer.Deserialize<RenderEffect2D[]>(json, options)!;
        var marks = Assert.IsType<ClippedMarkingsEffect>(restored[0]).Markings;
        Assert.Equal(polygon.Fill, marks[0].Fill);
        Assert.Equal(Assert.IsType<ConvexPolygon2D>(polygon.Shape).Vertices.ToArray(),
            Assert.IsType<ConvexPolygon2D>(marks[0].Shape).Vertices.ToArray());
        Assert.Equal(circle, marks[1]);
        Assert.Equal(ellipse, marks[2]);
        Assert.Equal(spots, Assert.IsType<EllipticalSpotsEffect>(restored[1]));
        Assert.Equal(wave, Assert.IsType<WaveEffect2D>(restored[2]));
    }

    [Fact]
    public void SeededSpotLayoutSurvivesMirroringRotationScalingTranslationAndSaving()
    {
        var transform = Similarity2D.FromAxis(new(-4, 3), new(3, 4), mirror: true, scale: 2.5f);
        var shape = Triangle2D.Create(new(-2, 1), new(4, 0), new(1, 3));
        var spots = new EllipticalSpotsEffect("#765033", 31, 4, new(.1f, .2f), new(.3f, .35f));
        List<PaintPatch> original = [], repeat = [], differentSeed = [], transformed = [];
        spots.Prepare(shape, original);
        spots.Prepare(shape, repeat);
        (spots with { Seed = 32 }).Prepare(shape, differentSeed);
        var json = JsonSerializer.Serialize(spots.Transformed(transform), JsonProfiles.Objects);
        var restored = Assert.IsType<EllipticalSpotsEffect>(JsonSerializer.Deserialize<RenderEffect2D>(json, JsonProfiles.Objects));
        restored.Prepare(shape.Transform(transform), transformed);

        Assert.Equal(spots.Count, original.Count);
        Assert.NotEqual(original[0].Shape, differentSeed[0].Shape);
        for (var i = 0; i < original.Count; i++)
        {
            Assert.Equal(original[i], repeat[i]);
            var expected = Assert.IsType<Ellipse2D>(original[i].Shape).Transform(transform);
            var actual = Assert.IsType<Ellipse2D>(transformed[i].Shape);
            Assert.InRange(Vector2f.Distance(expected.Center, actual.Center), 0, .00001f);
            Assert.InRange(Vector2f.Distance(expected.Radii, actual.Radii), 0, .00001f);
            Assert.InRange(Vector2f.Distance(expected.Axis, actual.Axis), 0, .00001f);
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(1.7f)]
    public void WavePhaseAndDisplacementFollowTransformedArtwork(float seconds)
    {
        var transform = Similarity2D.FromAxis(new(2, 3), new(3, -4), mirror: true, scale: 2);
        var point = new Vector2f(.4f, -.7f);
        var wave = new WaveEffect2D(new(.2f, -.1f), new(1, 2), 3, .25f);
        var transformed = Assert.IsType<WaveEffect2D>(wave.Transformed(transform));
        var expected = transform.TransformPoint(wave.Deform(point, seconds));
        Assert.InRange(Vector2f.Distance(expected, transformed.Deform(transform.TransformPoint(point), seconds)), 0, .00001f);
    }
}
