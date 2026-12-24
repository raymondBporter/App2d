using App2d.Core.Geometry;
using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Validation;
using System.Reflection;
using System.Text.Json;

namespace App2d.Tests.Geometry;

public sealed class GeometryValidation2DTests
{
    private static readonly Shape2D[] SampleShapes =
    [
        new Circle2D(0),
        new Ellipse2D(new(0, 1), Vector2f.Zero, Vector2f.UnitX),
        new Capsule2(Vector2f.Zero, Vector2f.One, -1),
        new Rectangle2D(Vector2f.Zero, new(-1, 1), Vector2f.UnitX),
        new AxisAlignedRectangle2D(Vector2f.One, Vector2f.Zero),
        new RoundedRectangle2D(Vector2f.Zero, new(.5f, .5f), 1, Vector2f.UnitX),
        new Triangle2D(Vector2f.Zero, Vector2f.One, new(2, 2)),
        new ConvexPolygon2D([Vector2f.Zero, Vector2f.One]),
        new SimplePolygon2D([Vector2f.Zero, Vector2f.One, new(2, 2)]),
        new HalfSpace2D(Vector2f.Zero, 0),
        new CompositeShape2D([]),
    ];

    public static TheoryData<GeometryKind> InvalidGeometry => [.. SampleShapes.Select(item => item.Kind)];

    [Theory]
    [MemberData(nameof(InvalidGeometry))]
    public void InvalidValuesCanBeConstructedAndSerializedBeforeValidation(GeometryKind kind)
    {
        var geometry = SampleShapes.Single(item => item.Kind == kind);
        var json = geometry.ToJson();
        var restored = GeometryJson2D.ShapeFromJson(json);
        Assert.Equal(geometry.GetType(), restored.GetType());
        Assert.ThrowsAny<ArgumentException>(geometry.Validate);
        Assert.ThrowsAny<ArgumentException>(restored.Validate);
    }

    [Fact]
    public void EveryGeometryTypeExposesStaticCreateWithoutNestedBuilderWrapper()
    {
        Type[] types =
        [
            typeof(Circle2D), typeof(Ellipse2D), typeof(Capsule2), typeof(Rectangle2D),
            typeof(AxisAlignedRectangle2D), typeof(RoundedRectangle2D), typeof(Triangle2D),
            typeof(ConvexPolygon2D), typeof(SimplePolygon2D), typeof(HalfSpace2D), typeof(CompositeShape2D),
            typeof(LineSegmentCurve2D), typeof(PolylineCurve2D), typeof(RoundedPolylineCurve2D), typeof(Arc2D),
            typeof(QuadraticBezier2D), typeof(CubicBezier2D), typeof(BSpline2D), typeof(NormalOffsetCurve2D),
            typeof(Rect2f), typeof(Rect2<Vector2f, float>), typeof(Size2D), typeof(Line2D), typeof(Ray2D),
            typeof(Ray3D), typeof(Triangle3D), typeof(TriangleMesh2D), typeof(IndexedMesh3D), typeof(Interval<float>)
        ];
        foreach (var type in types)
        {
            Assert.Null(type.GetNestedType("Builder"));
            Assert.True(typeof(IValidatable).IsAssignableFrom(type), type.Name);
            Assert.Contains(type.GetMethods(BindingFlags.Public | BindingFlags.Static), method => method.Name == "Create");
        }
    }

    [Fact]
    public void PrimitiveMeshAndCurveConstructorsDeferValidationUntilValidate()
    {
        var invalidOffset = new NormalOffsetCurve2D(null!, null!);
        Assert.Throws<ArgumentNullException>(invalidOffset.Validate);

        var invalidSize = new Size2D(0, -1);
        Assert.Throws<ArgumentOutOfRangeException>(invalidSize.Validate);

        var invalidLine = new Line2D(Vector2f.Zero, new(2, 0));
        Assert.False(invalidLine.IsValid);
        Assert.Throws<ArgumentOutOfRangeException>(invalidLine.Validate);

        var invalidRay = new Ray2D(Vector2f.Zero, Vector2f.Zero);
        Assert.False(invalidRay.IsValid);
        Assert.Throws<ArgumentOutOfRangeException>(invalidRay.Validate);

        var invalidRay3 = new Ray3D(Vector3f.Zero, new(0, 0, 5));
        Assert.Throws<ArgumentOutOfRangeException>(invalidRay3.Validate);

        var invalidTri3 = new Triangle3D(Vector3f.Zero, new(float.NaN, 0, 0), Vector3f.UnitY);
        Assert.Throws<ArgumentOutOfRangeException>(invalidTri3.Validate);

        var invalidMesh = new TriangleMesh2D([Vector2f.Zero], [0]);
        Assert.ThrowsAny<ArgumentException>(invalidMesh.Validate);
    }

    [Fact]
    public void FactoriesRejectInvalidDataAndNormalizeHalfSpaces()
    {
        Assert.ThrowsAny<ArgumentException>(() => Circle2D.Create(0));
        Assert.ThrowsAny<ArgumentException>(() => AxisAlignedRectangle2D.Create(Vector2f.One, Vector2f.Zero));
        Assert.ThrowsAny<ArgumentException>(() => SimplePolygon2D.Create([Vector2f.Zero, Vector2f.One, new(2, 2)]));
        Assert.ThrowsAny<ArgumentException>(() => BSpline2D.Create([Vector2f.Zero, Vector2f.One], 3));
        var halfSpace = HalfSpace2D.Create(new(2, 0), 4);
        Assert.Equal(Vector2f.UnitX, halfSpace.Normal);
        Assert.Equal(2, halfSpace.Offset);
        halfSpace.Validate();
    }

    [Fact]
    public void ValueGeometryFactoriesDoNotAllocateForValidation()
    {
        for (var i = 0; i < 100; i++) Create();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) Create();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        static void Create()
        {
            CubicBezier2D.Create(Vector2f.Zero, new(.1f, 2), new(.8f, -1), Vector2f.One);
            Arc2D.Create(Vector2f.Zero, 1, 0, MathF.PI);
            LineSegmentCurve2D.Create(Vector2f.Zero, Vector2f.One);
            Rect2f.Create(Vector2f.Zero, Vector2f.One);
            Size2D.Create(2, 3);
            Ray2D.Create(Vector2f.Zero, Vector2f.UnitX);
        }
    }

    [Fact]
    public void ValidationStillRejectsNullReferenceGeometry()
    {
        IGeometryValue2D geometry = null!;
        var error = Assert.Throws<ArgumentNullException>(() => geometry.Validated());
        Assert.Equal("geometry", error.ParamName);
    }

    [Fact]
    public void CollectionValuesSnapshotInputAndWithEditsReplaceTheSnapshot()
    {
        Vector2f[] vertices = [new(0, 0), new(3, 0), new(0, 3)];
        var polygon = ConvexPolygon2D.Create(vertices);
        vertices[1] = new(300, 0);
        Assert.Equal(new Vector2f(3, 0), polygon.Vertices[1]);
        var edited = polygon with { Vertices = [new(0, 0), new(6, 0), new(0, 3)] };
        Assert.Equal(4.5f, polygon.Area);
        Assert.Equal(9f, edited.Area);

        ConvexShape2D[] parts = [Circle2D.Create(1)];
        var composite = CompositeShape2D.Create(parts);
        parts[0] = Circle2D.Create(10);
        Assert.Equal(MathF.PI, composite.Area);
        Assert.Single(composite.Parts.ToArray());
    }

    [Fact]
    public void DerivedGeometryFollowsWithEditsWithoutStaleConstructorCaches()
    {
        var triangle = Triangle2D.Create(Vector2f.Zero, new(2, 0), new(0, 2));
        Assert.Equal(2, triangle.Area);
        Assert.Equal(4, (triangle with { C = new(0, 4) }).Area);
        var polygon = SimplePolygon2D.Create([Vector2f.Zero, new(2, 0), new(0, 2)]);
        Assert.Equal(2, polygon.Area);
        Assert.Equal(4, (polygon with { Vertices = [Vector2f.Zero, new(4, 0), new(0, 2)] }).Area);
        var composite = CompositeShape2D.Create([Circle2D.Create(1), Circle2D.Create(1)]);
        Assert.Equal(2 * MathF.PI, composite.Area);
        Assert.Equal(MathF.PI, (composite with { IncludeOverlap = false }).Area);
        Assert.Equal(2 * MathF.PI, composite.Area);
    }

    [Fact]
    public void ConcreteJsonReadsTheSameValueAndDefersValidation()
    {
        var circle = JsonSerializer.Deserialize<Circle2D>("{\"kind\":\"circle\",\"center\":{\"x\":2,\"y\":3},\"radius\":-1}", GeometryJson2D.JsonOptions)!;
        Assert.Equal(new Vector2f(2, 3), circle.Center);
        Assert.Equal(-1, circle.Radius);
        Assert.ThrowsAny<ArgumentException>(circle.Validate);
        Assert.DoesNotContain("area", circle.ToJson());
        Assert.DoesNotContain("diameter", circle.ToJson());
    }

    [Fact]
    public void CircumcircleFactoryPassesThroughAllThreePointsInEitherOrder()
    {
        var a = new Vector2f(0, 0);
        var b = new Vector2f(2, 0);
        var c = new Vector2f(0, 2);
        var circle = Circle2D.FromPoints(a, b, c);
        var reversed = Circle2D.FromPoints(a, c, b);
        Assert.Equal(Vector2f.One, circle.Center);
        Assert.Equal(circle.Center, reversed.Center);
        foreach (var point in new[] { a, b, c })
            Assert.InRange(MathF.Abs(Vector2f.Distance(point, circle.Center) - circle.Radius), 0, .000001f);
        Assert.Throws<ArgumentOutOfRangeException>(() => Circle2D.FromPoints(Vector2f.Zero, Vector2f.One, new(2, 2)));
    }
}
