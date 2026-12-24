using App2d.Core.Geometry;
using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Json;
using System.Text.Json;

namespace App2d.Tests.Curves;

public sealed class CurveSerialization2DTests
{
    public static TheoryData<GeometryKind> BuiltInCurves => [.. GeometryJson2D.CurveKinds];

    private static ICurve2D CreateCurve(GeometryKind kind) => kind switch
    {
        GeometryKind.LineSegment => LineSegmentCurve2D.Create(new(-2, 1), new(3, 4)),
        GeometryKind.Polyline => PolylineCurve2D.Create([new(-2, 1), new(1, 3), new(3, 4)]),
        GeometryKind.RoundedPolyline => RoundedPolylineCurve2D.Create([new(0, 0), new(1, 0), new(1, 2)], .7f),
        GeometryKind.Arc => Arc2D.Create(new(1, -2), 3, .25f, -2.5f),
        GeometryKind.QuadraticBezier => QuadraticBezier2D.Create(new(0, 0), new(2, 3), new(4, 0)),
        GeometryKind.CubicBezier => CubicBezier2D.Create(new(0, 0), new(1, 3), new(3, -2), new(5, 1)),
        GeometryKind.BSpline => BSpline2D.Create([new(0, 0), new(1, 2), new(2, -1), new(3, 2), new(4, 0)]),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    [Theory]
    [MemberData(nameof(BuiltInCurves))]
    public void TaggedValuesRoundTripIntoEquivalentRuntimeCurves(GeometryKind kind)
    {
        var original = CreateCurve(kind);
        var json = original.ToJson();
        using var document = JsonDocument.Parse(json);
        Assert.Equal(kind, document.RootElement.GetProperty("kind").Deserialize<GeometryKind>());
        var restored = GeometryJson2D.CurveFromJson(json).Validated();
        Assert.Equal(original.GetType(), restored.GetType());
        foreach (var amount in new[] { 0f, .13f, .5f, .87f, 1f })
        {
            Assert.InRange(Vector2f.Distance(original.Evaluate(amount), restored.Evaluate(amount)), 0, 1e-5f);
            Assert.InRange(Vector2f.Distance(original.Derivative(amount), restored.Derivative(amount)), 0, 1e-5f);
        }
    }

    [Fact]
    public void ShapeAndDegreeDataSurviveTheRoundTrip()
    {
        var original = BSpline2D.Create([new(0, 0), new(1, 2), new(3, 0)], degree: 2);
        var definition = Assert.IsType<BSpline2D>(GeometryJson2D.CurveFromJson(original.ToJson<ICurve2D>()));
        Assert.Equal(2, definition.Degree);
        Assert.Equal(original.ControlPoints.ToArray(), definition.ControlPoints.ToArray());
    }

    private sealed class CurveEnvelope
    {
        public required ICurve2D Path { get; init; }
    }

    [Fact]
    public void GeometryWorksInsideExistingAuthoredJsonOptions()
    {
        var envelope = new CurveEnvelope
        {
            Path = new LineSegmentCurve2D { Start = new(1, 2), End = new(3, 4) }.Validated()
        };
        var json = JsonSerializer.Serialize(envelope, JsonProfiles.Objects);
        Assert.Contains("\"kind\": \"line\"", json);
        Assert.Contains("\"x\": 1", json);
        var restored = JsonSerializer.Deserialize<CurveEnvelope>(json, JsonProfiles.Objects)!;
        Assert.Equal(new Vector2f(3, 4), restored.Path.Validated().Evaluate(1));
    }

    [Fact]
    public void UnknownKindsMissingFieldsAndMisspelledFieldsAreRejected()
    {
        Assert.Throws<JsonException>(() => GeometryJson2D.CurveFromJson("{\"kind\":\"spiral\"}"));
        Assert.Throws<JsonException>(() => GeometryJson2D.CurveFromJson("{\"kind\":\"line\",\"start\":{\"x\":0,\"y\":0}}"));
        Assert.Throws<JsonException>(() => GeometryJson2D.CurveFromJson("{\"kind\":\"line\",\"start\":{\"x\":0,\"y\":0},\"end\":{\"x\":1,\"y\":1},\"edn\":0}"));
    }

    [Fact]
    public void InvalidCurveParametersFailWhenValidated()
    {
        var definition = GeometryJson2D.CurveFromJson("{\"kind\":\"b-spline\",\"degree\":3,\"controlPoints\":[{\"x\":0,\"y\":0},{\"x\":1,\"y\":1}]}");
        Assert.Throws<ArgumentException>(definition.Validate);
        Assert.Throws<ArgumentException>(definition.Validate);
    }

    private static readonly Dictionary<string, ICurve2D> Cases = new()
    {
        ["Line with NaN start"] = new LineSegmentCurve2D { Start = new(float.NaN, 0), End = Vector2f.One },
        ["Line with infinite end"] = new LineSegmentCurve2D { Start = Vector2f.Zero, End = new(0, float.PositiveInfinity) },
        ["Null polyline points"] = new PolylineCurve2D { Points = null! },
        ["Single polyline point"] = new PolylineCurve2D { Points = [Vector2f.Zero] },
        ["NaN polyline point"] = new PolylineCurve2D { Points = [Vector2f.Zero, new(float.NaN, 1)] },
        ["Negative arc radius"] = new Arc2D { Center = Vector2f.Zero, Radius = -1, StartAngleRadians = 0, SweepAngleRadians = 1 },
        ["NaN arc center"] = new Arc2D { Center = new(float.NaN, 0), Radius = 1, StartAngleRadians = 0, SweepAngleRadians = 1 },
        ["NaN arc start angle"] = new Arc2D { Center = Vector2f.Zero, Radius = 1, StartAngleRadians = float.NaN, SweepAngleRadians = 1 },
        ["Infinite arc sweep"] = new Arc2D { Center = Vector2f.Zero, Radius = 1, StartAngleRadians = 0, SweepAngleRadians = float.PositiveInfinity },
        ["NaN quadratic control"] = new QuadraticBezier2D { Start = Vector2f.Zero, Control = new(float.NaN, 0), End = Vector2f.One },
        ["NaN cubic control"] = new CubicBezier2D { Start = Vector2f.Zero, Control1 = Vector2f.UnitY, Control2 = new(float.NaN, 0), End = Vector2f.One },
        ["Null spline controls"] = new BSpline2D { ControlPoints = null! },
        ["Zero spline degree"] = new BSpline2D { ControlPoints = [Vector2f.Zero, Vector2f.One], Degree = 0 },
        ["Spline degree too high"] = new BSpline2D { ControlPoints = [Vector2f.Zero, Vector2f.One], Degree = 2 },
        ["NaN spline control"] = new BSpline2D { ControlPoints = [Vector2f.Zero, new(float.NaN, 0)], Degree = 1 }
    };

    public static TheoryData<string> InvalidValues => [.. Cases.Keys];

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void ValidationRejectsInvalidEditableGeometry(string caseName)
    {
        var builder = Cases[caseName];
        Assert.ThrowsAny<ArgumentException>(builder.Validate);
        Assert.ThrowsAny<ArgumentException>(() => builder.Validated());
    }

    [Theory]
    [InlineData("{\"kind\":\"arc\",\"center\":{\"x\":0,\"y\":0},\"radius\":-1,\"startAngleRadians\":0,\"sweepAngleRadians\":1}")]
    [InlineData("{\"kind\":\"polyline\",\"points\":[{\"x\":0,\"y\":0}]}")]
    [InlineData("{\"kind\":\"b-spline\",\"degree\":0,\"controlPoints\":[{\"x\":0,\"y\":0},{\"x\":1,\"y\":1}]}")]
    public void DeserializationDefersGeometryValidationForBothBuilderRoots(string json)
    {
        var curve = GeometryJson2D.CurveFromJson(json);
        var geometry = GeometryJson2D.FromJson(json);
        Assert.Equal(curve.GetType(), geometry.GetType());
        Assert.ThrowsAny<ArgumentException>(curve.Validate);
        Assert.ThrowsAny<ArgumentException>(geometry.Validate);
    }

    [Fact]
    public void BuiltCurvesAreValueTypesAndKeepSnapshotsOfEditablePoints()
    {
        foreach (var kind in BuiltInCurves)
        {
            var type = CreateCurve(kind).GetType();
            Assert.True(type.IsValueType);
            Assert.True(type.IsDefined(typeof(System.Runtime.CompilerServices.IsReadOnlyAttribute), inherit: false));
        }

        Vector2f[] points = [Vector2f.Zero, Vector2f.One];
        PolylineCurve2D polyline = PolylineCurve2D.Create(points);
        BSpline2D spline = BSpline2D.Create(points, 1);
        points[1] = new(100, 100);
        Assert.Equal(Vector2f.One, polyline.Evaluate(1));
        Assert.Equal(Vector2f.One, spline.Evaluate(1));
        var quadratic = BSpline2D.Create([Vector2f.Zero, new(1, 2), new(2, 0)], 2);
        Assert.Equal(new Vector2f(1, 1), quadratic.Evaluate(.5f));
        Assert.Equal(new Vector2f(1, 2), (quadratic with { Degree = 1 }).Evaluate(.5f));
        Assert.Equal(new Vector2f(1, 1), quadratic.Evaluate(.5f));
        var edited = spline with { ControlPoints = [Vector2f.Zero, new(3, 3)] };
        Assert.Equal(new Vector2f(3, 3), edited.Evaluate(1));
        Assert.Equal(Vector2f.One, spline.Evaluate(1));
    }

    [Fact]
    public void CurvesWithExecutableProfilesHaveNoJsonSchema()
    {
        var curve = NormalOffsetCurve2D.Create(LineSegmentCurve2D.Create(Vector2f.Zero, Vector2f.One), ProgressMapf.Constant(1f));
        Assert.Equal("\"normal-offset-curve\"", JsonSerializer.Serialize(curve.Kind));
        Assert.Throws<NotSupportedException>(() => curve.ToJson());
    }
}
