using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Spatial;
using App2d.Core.Geometry.Primitives.Operations;

namespace App2d.Tests.Geometry;

public sealed class Distance2DTests
{
    [Theory]
    [InlineData(0, -2)]
    [InlineData(2, 0)]
    [InlineData(5, 3)]
    public void PointQueriesDistinguishInteriorBoundaryAndExterior(float x, float expected)
    {
        Shape2D[] shapes =
        [
            Circle2D.Create(2), Capsule2.Create(new(0, -1), new(0, 1), 2),
            Rectangle2D.FromSize(4, 6),
            ConvexPolygon2D.Create([new(-2, -3), new(2, -3), new(2, 3), new(-2, 3)]),
            HalfSpace2D.Create(Vector2f.UnitX, 2)
        ];
        var point = new Vector2f(x, 0);
        foreach (var shape in shapes)
        {
            Assert.Equal(expected, ShapeDistance2D.SignedDistance(point, shape), 5);
            Assert.Equal(expected, ShapeDistance2D.SignedDistance(shape, point), 5);
            Assert.Equal(Math.Max(0, expected), ShapeDistance2D.Distance(point, shape), 5);
        }
    }

    [Fact]
    public void RectangleCornerDistanceIsEuclideanAndZeroAreaRectsWork()
    {
        var rectangle = Rect2f.Create(new(-1), new(1));
        Assert.Equal(5f, Distance2D.SignedDistance(new Vector2f(4, 5), rectangle));
        Assert.Equal(5f, Distance2D.SignedDistance(rectangle, Rect2f.Create(new(4, 5), new(6, 7))));
        Assert.Equal(-1f, Distance2D.SignedDistance(Vector2f.Zero, rectangle));
        Assert.Equal(0f, Distance2D.Distance(Vector2f.Zero, rectangle));
        Assert.Equal(5f, Distance2D.Distance(new Vector2f(3, 4), default(Rect2f)));
        Assert.Equal(0f, Distance2D.SignedDistance(Vector2f.Zero, default));
        Assert.Equal(-1f, Distance2D.SignedDistance(default(Rect2f), rectangle));
        Assert.Equal(5f, Distance2D.Distance(default(Rect2f), Rect2f.Create(new(3, 4), new(3, 4))));
    }

    [Fact]
    public void AnyRectangleContractGetsDistanceQueries()
    {
        var region = new Region(new(-1), new(1));
        var other = Rect2f.Create(new(4, 5), new(5, 6));
        Assert.Equal(-1f, region.SignedDistanceTo(Vector2f.Zero));
        Assert.Equal(0f, region.DistanceTo(Vector2f.Zero));
        Assert.Equal(5f, region.DistanceTo(other));
        Assert.Equal(5f, region.SignedDistanceTo(other));
    }

    [Fact]
    public void IntervalContainmentNeedsEscapeDepthNotJustIntersectionLength()
    {
        var inner = Interval<float>.Create(-1, 1);
        var outer = Interval<float>.Create(-5, 5);
        Assert.Equal(-6f, Distance2D.SignedDistance(inner, outer, out var direction));
        Assert.Equal(-1f, direction);
        Assert.Equal(-6f, Distance2D.SignedDistance(outer, inner));
        Assert.Equal(0f, Distance2D.SignedDistance(inner, Interval<float>.Create(1, 3)));
        Assert.Equal(2f, Distance2D.Distance(inner, Interval<float>.Create(3, 5)));
    }

    [Fact]
    public void PolygonPointQueryReturnsBoundaryFeatureAndSupportsEitherWinding()
    {
        Vector2f[] vertices = [new(-1), new(1, -1), new(1), new(-1, 1)];
        var signed = Distance2D.SignedDistanceToConvexPolygon(new(4, 5), vertices, out var closest, out var edge);
        Assert.Equal(5f, signed);
        Assert.Equal(new Vector2f(1, 1), closest);
        Assert.Equal(1, edge);
        Array.Reverse(vertices);
        Assert.Equal(-1f, Distance2D.SignedDistanceToConvexPolygon(Vector2f.Zero, vertices));
        Assert.Equal(5f, Distance2D.SignedDistanceToConvexPolygon(new(4, 5), vertices));
        Assert.True(Distance2D.SignedDistanceToConvexPolygon(new(1.000001f, 0), vertices) > 0f);
        Assert.Throws<ArgumentOutOfRangeException>(() => Distance2D.SignedDistanceToConvexPolygon(default, []));
    }

    [Theory]
    [InlineData(0, -3)]
    [InlineData(2, -1)]
    [InlineData(3, 0)]
    [InlineData(6, 3)]
    public void CirclePairsIncludeCoincidentCentersAndTouching(float x, float expected)
    {
        AssertPair(Circle2D.Create(1), Circle2D.Create(2, new(x, 0)), expected);
        Assert.Equal(expected, Distance2D.SignedDistanceBetweenCircles(default, 1, new(x, 0), 2));
    }

    [Fact]
    public void PolygonPairsHandleCornerGapsContainmentAndContact()
    {
        var box = Rectangle2D.FromSize(2, 2);
        var diagonal = ConvexPolygon2D.Create([new(4, 5), new(6, 5), new(6, 7), new(4, 7)]);
        AssertPair(box, diagonal, 5);
        AssertPair(box, Rectangle2D.FromSize(10, 10), -6);
        AssertPair(box, Rectangle2D.FromSize(2, 2, new(2, 0)), 0);
        var diamond = ConvexPolygon2D.Create([new(0, -3), new(3, 0), new(0, 3), new(-3, 0)]);
        AssertPair(box, diamond, -5 / MathF.Sqrt(2));
    }

    [Fact]
    public void CirclePolygonPairsHandleInsideAndOutsideCenters()
    {
        var box = Rectangle2D.FromSize(2, 2);
        AssertPair(Circle2D.Create(.5f), box, -1.5f);
        AssertPair(Circle2D.Create(2, new(4, 5)), box, 3);
        AssertPair(Circle2D.Create(1, new(2, 0)), box, 0);
        AssertPair(Circle2D.Create(2, new(2, 0)), box, -1);
    }

    [Fact]
    public void CrossingCapsulesNeedMoreThanTheirCombinedRadiiToEscape()
    {
        var horizontal = Capsule2.Create(new(-2, 0), new(2, 0), 1);
        var vertical = Capsule2.Create(new(0, -2), new(0, 2), 1);
        AssertPair(horizontal, vertical, -4);
        Assert.Equal(-4f, Distance2D.SignedDistanceBetweenCapsules(horizontal.Start, horizontal.End, 1, vertical.Start, vertical.End, 1));
        AssertPair(horizontal, Capsule2.Create(new(-2, 1.5f), new(2, 1.5f), 1), -.5f);
        AssertPair(horizontal, Capsule2.Create(new(5, 0), new(7, 0), 1), 1);
        AssertPair(Capsule2.Create(default, default, 1), Capsule2.Create(new(5, 0), new(5, 0), 1), 3);
        AssertPair(Circle2D.Create(1), horizontal, -2);
    }

    [Fact]
    public void CapsulePolygonPairsUseBothEndCapsAndInteriorPenetration()
    {
        var box = Rectangle2D.FromSize(2, 2);
        AssertPair(Capsule2.Create(new(-2, 0), new(2, 0), 1), box, -2);
        AssertPair(Capsule2.Create(new(4, 5), new(4, 7), 1), box, 4);
    }

    [Fact]
    public void RawConvexQueriesSupportRepeatedVerticesPointsAndSegments()
    {
        Vector2f[] box = [new(-1), new(1, -1), new(1, -1), new(1), new(-1, 1)];
        Assert.Equal(-1f, Distance2D.SignedDistanceBetweenConvexPolygons(box, [Vector2f.Zero]));
        Assert.Equal(5f, Distance2D.SignedDistanceBetweenConvexPolygons(box, [new(4, 5)]));
        Assert.Equal(3f, Distance2D.SignedDistanceBetweenConvexPolygons([new(0, 0), new(2, 0)], [new(5, 0)]));
        Assert.Equal(3f, Distance2D.SignedDistanceBetweenConvexPolygons([new(0, 0), new(2, 0)], [new(5, 0), new(6, 0)]));
        Assert.Equal(0f, Distance2D.DistanceBetweenConvexPolygons([new(-2, 0), new(2, 0)], [new(0, -2), new(0, 2)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => Distance2D.SignedDistanceBetweenConvexPolygons([], box));
    }

    [Fact]
    public void HalfSpaceQueriesMeasureTheDeepestPoint()
    {
        var floor = HalfSpace2D.Create(new(0, 2), 4); // boundary y = 2
        AssertPair(Circle2D.Create(1, new(0, 5)), floor, 2);
        AssertPair(Circle2D.Create(1), floor, -3);
        AssertPair(Capsule2.Create(new(0, 3), new(0, 5), 1), floor, 0);
        AssertPair(Rectangle2D.FromSize(2, 4), floor, -4);
    }

    [Fact]
    public void SpatialQueriesRespectRotationReflectionScaleAndWorldUnits()
    {
        var box = new SpatialObject2D(Rectangle2D.FromSize(2, 4));
        box.Transform.Scale = new(-2, 2);
        box.Rotation = MathF.PI / 2;
        box.Position = new(10, 20); // world extents x=6..14, y=18..22
        var circle = new SpatialObject2D(Circle2D.Create(1))
        {
            Scale = 2,
            Position = new(19, 22)
        };
        Assert.Equal(3f, SpatialDistance2D.SignedDistance(box, circle), 4);
        Assert.Equal(3f, SpatialDistance2D.SignedDistance(circle, box), 4);
        Assert.Equal(3f, SpatialDistance2D.Distance(box, circle), 4);
        Assert.Equal(-2f, SpatialDistance2D.SignedDistance(new Vector2f(10, 20), box), 4);
        Assert.Equal(5f, SpatialDistance2D.SignedDistance(new Vector2f(17, 26), box), 4);
        Assert.Equal(3f, ShapeDistance2D.SignedDistance(box.Shape, box.CollisionPose, circle.Shape, circle.CollisionPose), 4);
        circle.Position = new(15, 22);
        Assert.Equal(-1f, SpatialDistance2D.SignedDistance(box, circle), 4); // pose cache refreshes
        box.Transform.Scale = new(2, 1);
        Assert.Throws<ArgumentException>(() => SpatialDistance2D.Distance(box, circle));
    }

    [Fact]
    public void TransformedHalfSpaceUsesItsWorldBoundary()
    {
        var wall = new SpatialObject2D(HalfSpace2D.Create(Vector2f.UnitX, 1))
        {
            Scale = 2,
            Rotation = MathF.PI / 2,
            Position = new(3, 5) // boundary y = 7
        };
        var circle = new SpatialObject2D(Circle2D.Create(1))
        {
            Position = new(3, 10)
        };
        Assert.Equal(2f, SpatialDistance2D.SignedDistance(circle, wall), 4);
        Assert.Equal(2f, SpatialDistance2D.SignedDistance(wall, circle), 4);
    }

    [Fact]
    public void CompositeUnsignedDistancePreservesGapsButSignedQueriesFailExplicitly()
    {
        var union = CompositeShape2D.Create([Circle2D.Create(1, new(-3, 0)), Circle2D.Create(1, new(3, 0))]);
        Assert.Equal(2f, ShapeDistance2D.Distance(Vector2f.Zero, union));
        Assert.Equal(0f, ShapeDistance2D.Distance(new Vector2f(3, 0), union));
        Assert.Equal(1f, ShapeDistance2D.Distance(union, Circle2D.Create(1)));
        Assert.Equal(1f, ShapeDistance2D.Distance(Circle2D.Create(1), union));
        Assert.Equal(0f, ShapeDistance2D.Distance(union, union));
        Assert.Throws<NotSupportedException>(() => ShapeDistance2D.SignedDistance(Vector2f.Zero, union));
        Assert.Throws<NotSupportedException>(() => ShapeDistance2D.SignedDistance(union, Circle2D.Create(1)));
        Assert.Throws<NotSupportedException>(() => ShapeDistance2D.SignedDistance(HalfSpace2D.Create(Vector2f.UnitY, 0), HalfSpace2D.Create(-Vector2f.UnitY, 0)));
    }

    [Fact]
    public void RawSegmentQueriesIncludeDegenerateSegmentsAndIntersections()
    {
        Assert.Equal(5f, Distance2D.DistanceToSegment(new(3, 4), default, default));
        Assert.Equal(0f, Distance2D.DistanceBetweenSegments(new(-2, 0), new(2, 0), new(0, -2), new(0, 2)));
        Assert.Equal(5f, Distance2D.DistanceBetweenSegments(default, default, new(3, 4), new(3, 4)));
        Assert.Equal(3f, Distance2D.DistanceToCapsule(new(4, 5), default, new(4, 0), 2));
    }

    [Theory]
    [InlineData(.1f, .1f)]
    [InlineData(-.1f, 0f)]
    public void AlmostParallelSegmentsStillFindTheClosestEndOrIntersection(float endY, float expected)
    {
        var firstStart = Vector2f.Zero;
        var firstEnd = new Vector2f(1000, 0);
        var secondStart = new Vector2f(0, .2f);
        var secondEnd = new Vector2f(1000, endY);
        Assert.Equal(expected, Distance2D.DistanceBetweenSegments(firstStart, firstEnd, secondStart, secondEnd), 5);
        Assert.Equal(expected, Distance2D.DistanceBetweenSegments(secondStart, secondEnd, firstStart, firstEnd), 5);
        var closest = ClosestPoint2D.BetweenSegments(firstStart, firstEnd, secondStart, secondEnd);
        Assert.InRange(closest.FirstParameter, 0f, 1f);
        Assert.InRange(closest.SecondParameter, 0f, 1f);
        Assert.True(Vector2f.Distance(Vector2f.Lerp(firstStart, firstEnd, closest.FirstParameter), closest.First) < .0001f);
        Assert.True(Vector2f.Distance(Vector2f.Lerp(secondStart, secondEnd, closest.SecondParameter), closest.Second) < .0001f);
    }

    private static void AssertPair(Shape2D first, Shape2D second, float expected)
    {
        Assert.Equal(expected, first.SignedDistance(second), 4);
        Assert.Equal(expected, second.SignedDistance(first), 4);
        Assert.Equal(Math.Max(0f, expected), first.Distance(second), 4);
        Assert.Equal(Math.Max(0f, expected), second.Distance(first), 4);
    }

    [Fact]
    public void EveryElevenByElevenShapePairSupportsSymmetricUnsignedDistanceIncludingHalfSpaces()
    {
        Shape2D[] shapes =
        [
            Circle2D.Create(1, new(-6, 0)),
            Ellipse2D.Create(new(1.5f, 0.8f), new(-2, 0), 0.3f),
            Capsule2.Create(new(2, -1), new(2, 1), 0.5f),
            Rectangle2D.FromSize(1.5f, 1f, new(6, 0), 0.2f),
            AxisAlignedRectangle2D.FromSize(1f, 2f, new(10, 0)),
            RoundedRectangle2D.FromSize(1.6f, 1.2f, 0.2f, new(14, 0), -0.3f),
            Triangle2D.Create(new(17, -1), new(19, -1), new(18, 1)),
            ConvexPolygon2D.CreateRegularHexagon(0.8f, new(22, 0)),
            SimplePolygon2D.Create([new(25, -1), new(27, -1), new(27, 1), new(26, 0.2f), new(25, 1)]),
            CompositeShape2D.Create([Circle2D.Create(0.5f, new(30, -0.5f)), Circle2D.Create(0.5f, new(30, 0.5f))]),
            HalfSpace2D.Create(Vector2f.UnitY, -5f), // solid y <= -5
        ];

        for (var i = 0; i < shapes.Length; i++)
        {
            Assert.Equal(0f, shapes[i].Distance(shapes[i]), 5);
            for (var j = i + 1; j < shapes.Length; j++)
            {
                var forward = shapes[i].Distance(shapes[j]);
                var reverse = shapes[j].Distance(shapes[i]);
                Assert.True(forward > 0f, $"{shapes[i].Kind} vs {shapes[j].Kind} expected positive gap, got {forward}");
                Assert.Equal(forward, reverse, 4);
            }
        }

        // Anti-parallel separated half-spaces: y <= -2 and y >= 3 -> gap is 5.
        var lower = HalfSpace2D.Create(Vector2f.UnitY, -2f);
        var upper = HalfSpace2D.Create(-Vector2f.UnitY, -3f);
        Assert.Equal(5f, lower.Distance(upper), 5);
        Assert.Equal(5f, upper.Distance(lower), 5);
        // Crossing half-spaces always intersect in 2D -> distance is 0.
        Assert.Equal(0f, lower.Distance(HalfSpace2D.Create(Vector2f.UnitX, 0f)));
    }

    private readonly record struct Region(Vector2f Min, Vector2f Max) : IRect2f;
}
