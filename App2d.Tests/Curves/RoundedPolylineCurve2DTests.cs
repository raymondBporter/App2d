using App2d.Core.Geometry;
using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Serialization;

namespace App2d.Tests.Curves;

public sealed class RoundedPolylineCurve2DTests
{
    [Theory]
    [InlineData(.01f)]
    [InlineData(.5f)]
    [InlineData(1f)]
    public void FilletHasNoReverseTurnAndKeepsEndpointTangents(float softness)
    {
        var curve = RoundedPolylineCurve2D.Builder.Create([new(0, 0), new(1, 0), new(1, 1)], softness);
        Assert.Equal(Vector2f.Zero, curve.Evaluate(0));
        Assert.Equal(Vector2f.One, curve.Evaluate(1));
        Assert.Equal(Vector2f.UnitX, Curve2D.Tangent(curve, 0));
        Assert.Equal(Vector2f.UnitY, Curve2D.Tangent(curve, 1));
        var previous = 0f;
        foreach (var t in curve.SampleParameters(1000))
        {
            var tangent = Curve2D.Tangent(curve, t);
            var angle = tangent.AngleRadians;
            Assert.InRange(angle, previous - 1e-5f, MathF.PI / 2 + 1e-5f);
            previous = angle;
            var p = curve.Evaluate(t);
            Assert.InRange(p.X, 0, 1);
            Assert.InRange(p.Y, 0, 1);
        }
        var enter = (1 - .48f * softness) / 2;
        var leave = (1 + .48f * softness) / 2;
        Assert.InRange(Vector2f.Distance(curve.Derivative(enter - 1e-6f), curve.Derivative(enter + 1e-6f)), 0, .002f);
        Assert.InRange(Vector2f.Distance(curve.Derivative(leave - 1e-6f), curve.Derivative(leave + 1e-6f)), 0, .002f);
    }

    [Fact]
    public void BoundariesAreAlwaysSampledAndDepthUsesTheSameWeights()
    {
        var curve = RoundedPolylineCurve2D.Builder.Create([new(0, 0), new(1, 0), new(1, 1)]);
        var samples = curve.SampleParameters(3);
        Assert.Contains(.26f, samples);
        Assert.Contains(.5f, samples);
        Assert.Contains(.74f, samples);
        foreach (var t in new[] { -.25f, 1.25f }.Concat(samples))
        {
            var p = curve.Evaluate(t);
            var depth = curve.Interpolate([0, 1, 3], t);
            Assert.Equal(p.X + 2 * p.Y, depth, 5);
            Assert.Equal((p, depth), curve.EvaluateWithAttribute([0, 1, 3], t));
        }
    }

    [Fact]
    public void FilletBlendsLargeScalarAttributesWithoutOverflow()
    {
        var curve = RoundedPolylineCurve2D.Builder.Create([Vector2f.Zero, Vector2f.UnitX, Vector2f.One]);
        var depth = curve.Interpolate([-float.MaxValue, float.MaxValue, float.MaxValue], .5f);
        Assert.Equal(.76f, depth / float.MaxValue, 6);
    }

    [Fact]
    public void LongerTailCanIntentionallyTurnBothWaysAndRoundTripThroughGeometryJson()
    {
        Vector2f[] points = [new(0, 0), new(1, 0), new(1, 1), new(2, 1), new(2, 2)];
        var original = RoundedPolylineCurve2D.Builder.Create(points, .8f);
        var restored = Assert.IsType<RoundedPolylineCurve2D>(GeometryJson2D.CurveFromJson(original.ToJson<ICurve2D>()));
        var curve = restored.Validated();
        Assert.Equal(points[0], curve.Evaluate(0));
        Assert.Equal(points[^1], curve.Evaluate(1));
        Assert.Equal(.8f, restored.Softness);
        var turns = Enumerable.Range(1, 999).Select(i =>
        {
            var a = curve.Derivative((i - 1) / 1000f);
            var b = curve.Derivative(i / 1000f);
            return a.X * b.Y - a.Y * b.X;
        }).ToArray();
        Assert.Contains(turns, t => t > .01f);
        Assert.Contains(turns, t => t < -.01f);
    }

    [Fact]
    public void CollapsedSpansStraightLinesAndFoldbacksStayFinite()
    {
        foreach (var points in new Vector2f[][]
        {
            [new(0, 0), new(0, 0), new(0, 0)], [new(0, 0), new(0, 0), new(1, 0)],
            [new(0, 0), new(1, 0), new(0, 0)], [new(0, 0), new(1, 0), new(2, 0)]
        })
        {
            foreach (var softness in new[] { 0f, 1f })
            {
                var curve = RoundedPolylineCurve2D.Builder.Create(points, softness);
                foreach (var t in curve.SampleParameters(20))
                {
                    var p = curve.Evaluate(t);
                    var d = curve.Derivative(t);
                    Assert.True(float.IsFinite(p.X + p.Y + d.X + d.Y));
                }
                Assert.Equal(points[0], curve.Evaluate(0));
                Assert.Equal(points[^1], curve.Evaluate(1));
            }
        }
    }

    [Fact]
    public void ACurveBorrowedOverItsCallersPointsIsTheSameCurve()
    {
        Vector2f[] points = [new(0, 0), new(2, 0), new(2, 1), new(5, 3), new(5, 3), new(4, -1)];
        float[] values = [0, 1, 4, 2, 8, -3];
        Span<float> distance = stackalloc float[points.Length];
        Span<float> trim = stackalloc float[points.Length];
        Span<float> buffer = stackalloc float[64];
        foreach (var softness in new[] { 0f, .4f, 1f })
        {
            var curve = RoundedPolylineCurve2D.Builder.Create(points, softness);
            var borrowed = RoundedPolylineCurve2D.Borrow(points, softness, distance, trim);

            var amounts = curve.SampleParameters(12);
            Assert.Equal(amounts, borrowed.SampleParameters(12, buffer[..borrowed.SampleCapacity(12)]).ToArray());
            foreach (var amount in amounts)
            {
                var expected = curve.EvaluateWithAttribute(values, amount);
                var actual = borrowed.EvaluateWithAttribute(values, amount);
                Assert.Equal(expected.Position, actual.Position);
                Assert.Equal(expected.Value, actual.Value);
            }
        }
    }
}
