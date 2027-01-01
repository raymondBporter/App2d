using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Validation;

namespace App2d.Core.Rendering;

public sealed partial class LayeredMesh : ICanvas2D
{
    private int CircleSegments(float radius) => PixelsPerUnit > 0f
        ? ShapeTessellation2D.ProjectedCurveSegments(Vector2f.UnitX, Vector2f.UnitY, (double)radius * PixelsPerUnit)
        : 32;

    private int CirclePoints(Span<Vector2f> points, Vector2f center, float radius)
    {
        Ensure.Finite(center);
        Ensure.NonNegative(radius);
        var count = CircleSegments(radius);
        return VertexGenerator2D.WriteCircle(points[..count], center, radius);
    }

    void ICanvas2D.FillDisk(Vector2f center, float radius, Color4b color)
    {
        if (radius == 0) return;
        Span<Vector2f> points = stackalloc Vector2f[VertexGenerator2D.UnitCircleSegments];
        var count = CirclePoints(points, center, radius);
        FillFan(points[..count], color);
    }

    void ICanvas2D.StrokeCircle(Vector2f center, float radius, Color4b color, float width)
    {
        Span<Vector2f> points = stackalloc Vector2f[VertexGenerator2D.UnitCircleSegments];
        var count = CirclePoints(points, center, radius);
        foreach (var segment in MeshTopology.Segments(points[..count]))
            Stroke(segment.Start, segment.End, color, width);
    }

    void ICanvas2D.StrokeSegment(Vector2f start, Vector2f end, Color4b color, float width, LineCap2D cap) =>
        Stroke(start, end, color, width, cap, cap);

    void ICanvas2D.StrokePolyline(ReadOnlySpan<Vector2f> points, Color4b color, float width, LineCap2D cap)
    {
        for (var i = 1; i < points.Length; i++)
        {
            Stroke(points[i - 1], points[i], color, width,
                i == 1 ? cap : LineCap2D.Butt,
                i == points.Length - 1 ? cap : LineCap2D.Butt);
        }
    }

    private void Stroke(Vector2f start, Vector2f end, Color4b color, float width,
        LineCap2D startCap = LineCap2D.Butt, LineCap2D endCap = LineCap2D.Butt)
    {
        Ensure.Positive(width);
        Span<Vector2f> vertices = stackalloc Vector2f[StrokeTessellation2D.MaximumSegmentVertices];
        var count = StrokeTessellation2D.WriteSegment(vertices, start, end, width, startCap, endCap);
        foreach (var triangle in MeshTopology.TriangleList(vertices[..count]))
            Triangle(triangle.A, triangle.B, triangle.C, color);
    }

    void ICanvas2D.FillConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b color)
    {
        Ensure.ThrowIfTooShort(points, 3);
        FillFan(points, color);
    }

    void ICanvas2D.DrawConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b? fillColor, Color4b? outlineColor,
        float strokeWidth)
    {
        Ensure.ThrowIfTooShort(points, 3);
        if (fillColor is null && outlineColor is null)
            throw new ArgumentException("Provide a fill color, an outline color, or both.", nameof(fillColor));
        foreach (var point in points) Ensure.Finite(point, nameof(points));
        if (fillColor is { } fill) FillFan(points, fill);
        if (outlineColor is { } outline && strokeWidth > 0f)
        {
            foreach (var segment in MeshTopology.Segments(points))
                Stroke(segment.Start, segment.End, outline, strokeWidth);
        }
    }

    void ICanvas2D.DrawEllipse(Vector2f center, Vector2f radii, Color4b? fillColor, Color4b? outlineColor,
        float strokeWidth)
    {
        Ensure.Finite(center);
        Ensure.NonNegative(radii);
        if (fillColor is null && outlineColor is null)
            throw new ArgumentException("Provide a fill color, an outline color, or both.", nameof(fillColor));
        if (radii.X == 0 || radii.Y == 0) return;
        Span<Vector2f> points = stackalloc Vector2f[VertexGenerator2D.UnitCircleSegments];
        var count = CircleSegments(MathF.Max(radii.X, radii.Y));
        VertexGenerator2D.WriteEllipse(points[..count], center, radii);
        ((ICanvas2D)this).DrawConvexPolygon(points[..count], fillColor, outlineColor, strokeWidth);
    }

    private void FillFan(ReadOnlySpan<Vector2f> points, Color4b color)
    {
        foreach (var triangle in MeshTopology.TriangleFan(points))
            Triangle(triangle.A, triangle.B, triangle.C, color);
    }
}
