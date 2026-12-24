using App2d.Core.Geometry;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using static App2d.Tests.Geometry.VectorComparers;

namespace App2d.Tests.Geometry;

public sealed class ShapePosed2DTests
{
    private static readonly Similarity2D Pose = Similarity2D.FromAxis(new(10, -4), OrientedFrame2D.AxisFromAngle(MathF.PI / 3), scale: 2f);

    private static readonly Shape2D[] SampleShapes =
    [
        Circle2D.Create(1, new(1, 2)),
        Capsule2.Create(new(0, 0), new(3, 1), .5f),
        Triangle2D.Create(new(0, 0), new(2, 0), new(0, 1)),
        ConvexPolygon2D.Create([new(0, 0), new(2, 0), new(2, 1), new(0, 1)]),
        Rectangle2D.FromSize(3, 1, new(1, 1), .4f),
        RoundedRectangle2D.FromSize(3, 2, .5f, new(1, 1), .4f),
        Ellipse2D.Create(new(2, 1), new(1, 1), .4f),
    ];

    public static TheoryData<GeometryKind> Shapes => [.. SampleShapes.Select(item => item.Kind)];

    [Theory]
    [MemberData(nameof(Shapes))]
    public void PosedShapeSupportsWhereThePosedOriginalSupports(GeometryKind kind)
    {
        var shape = SampleShapes.Single(item => item.Kind == kind);
        var posed = Assert.IsType<ConvexShape2D>(shape.Transform(Pose), exactMatch: false);
        Assert.Equal(shape.GetType(), posed.GetType());
        foreach (var angle in new[] { 0f, .9f, 2.2f, 4f })
        {
            var worldDirection = OrientedFrame2D.AxisFromAngle(angle);
            var expected = Pose.TransformPoint(((ConvexShape2D)shape).GetSupportPoint(Pose.TransposeTransformDirection(worldDirection)));
            Assert.Equal(expected, posed.GetSupportPoint(worldDirection), Loose);
        }
        Assert.Equal(shape.Area * 4f, posed.Area, 3);
    }

    [Fact]
    public void IdentityReturnsTheSameGeometry()
    {
        var box = Rectangle2D.FromSize(3, 1, new(1, 1), .4f);
        var same = Assert.IsType<Rectangle2D>(box.Transform(Similarity2D.Identity));
        Assert.Equal(box.Center, same.Center, Near);
        Assert.Equal(box.HalfSize, same.HalfSize, Near);
        Assert.Equal(box.Axis, same.Axis, Near);
    }

    [Fact]
    public void MirrorKeepsOrientedShapesValid()
    {
        var mirrored = Similarity2D.FromAxis(Vector2f.Zero, Vector2f.UnitX, mirror: true);
        var rounded = Assert.IsType<RoundedRectangle2D>(RoundedRectangle2D.FromSize(3, 2, .5f, new(1, 1), .4f).Transform(mirrored));
        Assert.Equal(new Vector2f(1, -1), rounded.Center, Near);
        Assert.Equal(.5f, rounded.Radius);
    }

    [Fact]
    public void AxisAlignedRectangleStaysAlignedOnQuarterTurnsAndBecomesOrientedWhenTilted()
    {
        var box = AxisAlignedRectangle2D.Create(new(0, 0), new(2, 1));
        var turned = Assert.IsType<AxisAlignedRectangle2D>(box.Transform(Similarity2D.FromAxis(Vector2f.Zero, Vector2f.UnitY)));
        Assert.Equal(new Vector2f(-1, 0), turned.Min, Near);
        Assert.Equal(new Vector2f(0, 2), turned.Max, Near);
        var pose = Similarity2D.FromAxis(new(2, 3), OrientedFrame2D.AxisFromAngle(.5f), mirror: true, scale: 2);
        var tilted = Assert.IsType<Rectangle2D>(box.Transform(pose));
        foreach (var direction in new[] { Vector2f.UnitX, Vector2f.UnitY, -Vector2f.UnitX, -Vector2f.UnitY })
        {
            var expected = pose.TransformPoint(box.GetSupportPoint(pose.TransposeTransformDirection(direction)));
            Assert.Equal(expected, tilted.GetSupportPoint(direction), Near);
        }
    }

    [Fact]
    public void CompositeAndHalfSpacePose()
    {
        var composite = CompositeShape2D.Create([Circle2D.Create(1), Rectangle2D.FromSize(2, 2)]);
        var posed = Assert.IsType<CompositeShape2D>(composite.Transform(Pose));
        Assert.Equal(2, posed.Parts.Length);
        Assert.Equal(composite.Area * 4f, posed.Area, 3);
        var floor = Assert.IsType<HalfSpace2D>(HalfSpace2D.Create(Vector2f.UnitY, 0f).Transform(Similarity2D.FromTranslation(new(0, 3))));
        Assert.Equal(3f, floor.Offset, 5);
    }

    [Fact]
    public void PosedRejectsDegeneratePoses()
    {
        Assert.ThrowsAny<ArgumentException>(() => Circle2D.Create(1).Transform(default));
    }
}
