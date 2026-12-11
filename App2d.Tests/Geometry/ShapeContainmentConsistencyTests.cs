using App2d.Core.Geometry.Shapes;

namespace App2d.Tests.Geometry;

public sealed class ShapeContainmentConsistencyTests
{
    private static readonly Vector2f[] Square = [new(0, 0), new(4, 0), new(4, 4), new(0, 4)];

    [Fact]
    public void PolygonTypesAgreeExactlyAtAndJustOutsideAnEdge()
    {
        Shape2D[] shapes =
        [
            ConvexPolygon2D.Create(Square),
            SimplePolygon2D.Create(Square),
            AxisAlignedRectangle2D.Create(new(0, 0), new(4, 4)),
            Triangle2D.Create(new(0, 0), new(8, 0), new(0, 8)),
        ];
        foreach (var shape in shapes)
        {
            var name = shape.GetType().Name;
            Assert.True(shape.ContainsPoint(new(0, 0)), name);
            Assert.True(shape.ContainsPoint(new(2, 0)), name);
            Assert.True(shape.ContainsPoint(new(2, 1e-5f)), name);
            // The old cross-product tolerance accepted this point: 1e-5 off a 4-unit edge is a cross product of 4e-5.
            Assert.False(shape.ContainsPoint(new(2, -1e-5f)), name);
        }
    }

    [Fact]
    public void ContainsPointAgreesWithTheSignOfSignedDistance()
    {
        Shape2D[] shapes =
        [
            Circle2D.Create(1.3f, new(.2f, -.1f)),
            Ellipse2D.Create(new(1.6f, .7f), new(.1f, -.2f)),
            Capsule2.Create(new(-1.5f, -.2f), new(1, .4f), .6f),
            AxisAlignedRectangle2D.Create(2, 1),
            Rectangle2D.FromSize(2, 3),
            RoundedRectangle2D.Create(2, 1.5f, .3f),
            Triangle2D.Create(new(-1, -1), new(2, -1), new(.5f, 2)),
            ConvexPolygon2D.Create([new(-1, -1), new(2, -1), new(1.5f, 1), new(.5f, 2)]),
            SimplePolygon2D.Create([new(-2, -2), new(2, -2), new(2, 2), new(1, 2), new(1, -1), new(-1, -1), new(-1, 2), new(-2, 2)]),
            HalfSpace2D.Create(Vector2f.UnitY, .3f),
        ];
        var random = new Random(5);
        foreach (var shape in shapes)
        {
            for (var i = 0; i < 2000; i++)
            {
                var point = new Vector2f(random.NextFloat(-3f, 3f), random.NextFloat(-3f, 3f));
                var signedDistance = shape.SignedDistance(point);
                if (MathF.Abs(signedDistance) < 1e-5f) continue;
                Assert.True(shape.ContainsPoint(point) == signedDistance < 0f, $"{shape.GetType().Name} at {point}: signed distance {signedDistance}");
            }
        }
    }
}
