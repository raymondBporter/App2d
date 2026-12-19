using App2d.Core.Geometry.Clipping;
using App2d.Core.Geometry.Intersection;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Geometry.Meshes.Tessellation;

/// <summary>Backend-independent triangle and boundary views over shape geometry and caller-owned sampling storage.</summary>
/// <remarks>Borrowed views must be consumed before reusing scratch. Composite parts are separate surfaces, not a polygon union.</remarks>
public static class ShapeTessellation2D
{
    /// <summary>Reuses concave polygon triangulation; finite convex outlines use a fan. Half-spaces require finite clip bounds.</summary>
    public static IndexedTriangleEnumerable<Vector2f> Triangles(this Shape2D shape, Span<Vector2f> scratch,
        int roundSegments = 32, int cornerSegments = 8, Rect2f? clipBounds = null)
    {
        Ensure.NotNull(shape);
        if (shape is SimplePolygon2D polygon) return polygon.Mesh.Triangles;
        if (shape is HalfSpace2D halfSpace)
        {
            var count = PolygonClipping2D.ClipRectangleToHalfSpace(RequireClipBounds(clipBounds), halfSpace.Normal, halfSpace.Offset, scratch);
            return MeshTopology.TriangleFan(scratch[..count]);
        }
        return MeshTopology.TriangleFan(OutlineVertices(shape, scratch, roundSegments, cornerSegments));
    }

    /// <summary>Returns true perimeter segments. A half-space contributes only its boundary line, never the clip rectangle's edges.</summary>
    public static SegmentVertexEnumerable<Segment<Vector2f, float>, Vector2f> OutlineSegments(this Shape2D shape, Span<Vector2f> scratch,
        int roundSegments = 32, int cornerSegments = 8, Rect2f? clipBounds = null)
    {
        Ensure.NotNull(shape);
        if (shape is HalfSpace2D halfSpace)
        {
            Ensure.ThrowIfTooShort(scratch, 2);
            var boundary = Line2D.Create(halfSpace.Normal * halfSpace.Offset, halfSpace.Normal.PerpCcw);
            var count = 0;
            if (boundary.TryClipToRectangle(RequireClipBounds(clipBounds), out var start, out var end))
            {
                scratch[0] = start;
                scratch[1] = end;
                count = 2;
            }
            return MeshTopology.Segments(scratch[..count], closed: false);
        }
        return MeshTopology.Segments(OutlineVertices(shape, scratch, roundSegments, cornerSegments));
    }

    private static ReadOnlySpan<Vector2f> OutlineVertices(Shape2D shape, Span<Vector2f> scratch, int roundSegments, int cornerSegments) => shape switch
    {
        ConvexPolygon2D polygon => polygon.Vertices,
        SimplePolygon2D polygon => polygon.Vertices,
        _ => shape.GetOutlineVerts(scratch, roundSegments, cornerSegments)
    };

    // Every count divides the shared unit circle. The maximum chord error is r * (1 - cos(pi/n)).
    // Solve for the largest radius at each detail level once, in pixels.
    private static readonly (int Segments, double MaxRadiusSquared)[] CurveLevels =
    [
        Level(12), Level(16), Level(20), Level(24), Level(30), Level(40),
        Level(48), Level(60), Level(80), Level(120)
    ];

    private static (int, double) Level(int segments)
    {
        var radius = .25 / (1 - Math.Cos(Math.PI / segments));
        return (segments, radius * radius);
    }

    /// <summary>Sampling quality for a projected curve. Keeps view scale out of the stored geometry.</summary>
    public static int RoundSegmentsFor(this Shape2D shape, Matrix3x2 localToView) => shape switch
    {
        Circle2D circle => CurveSegments(circle.Radius, localToView),
        Ellipse2D ellipse => CurveSegments(MathF.Max(ellipse.Radii.X, ellipse.Radii.Y), localToView),
        Capsule2 capsule => CurveSegments(capsule.Radius, localToView),
        _ => 32
    };

    /// <summary>Targets a quarter pixel of error, up to <see cref="VertexGenerator2D.UnitCircleSegments"/> sides.</summary>
    public static int CurveSegments(float radius, Matrix3x2 localToView)
    {
        Ensure.NonNegative(radius);
        Ensure.Finite(localToView);
        return ProjectedCurveSegments(new(localToView.X), new(localToView.Y), radius);
    }

    // The longest projected radius bounds the error for the whole ellipse. The axes can be skewed
    // after projection, so use the larger eigenvalue of their Gram matrix. Widen before squaring.
    internal static int ProjectedCurveSegments(Vector2f xAxis, Vector2f yAxis, double scale)
    {
        var x = xAxis.ToVector2d();
        var y = yAxis.ToVector2d();
        var xx = x.LengthSquared();
        var yy = y.LengthSquared();
        var xy = x.Dot(y);
        var longestSquared = .5 * (xx + yy + Math.Sqrt((xx - yy) * (xx - yy) + 4 * xy * xy));
        var radiusSquared = longestSquared * scale * scale;
        foreach (var (Segments, MaxRadiusSquared) in CurveLevels)
            if (radiusSquared <= MaxRadiusSquared) return Segments;
        return VertexGenerator2D.UnitCircleSegments;
    }

    private static Rect2f RequireClipBounds(Rect2f? clipBounds)
    {
        if (clipBounds is not { IsFinite: true } bounds)
            throw new ArgumentException("An infinite shape needs finite local clip bounds.", nameof(clipBounds));
        return bounds;
    }
}
