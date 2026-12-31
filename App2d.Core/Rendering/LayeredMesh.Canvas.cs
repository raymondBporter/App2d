using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Validation;

namespace App2d.Core.Rendering;

public sealed partial class LayeredMesh : ICanvas2D
{
    // A preview with no camera uses one pixel per unit. Keep strokes flat with butt caps,
    // matching the world renderer even when a translucent path doubles back on itself.
    private float CanvasScale => PixelsPerUnit > 0 ? PixelsPerUnit : 1;

    private int CirclePoints(Span<Vector2f> points, Vector2f center, float radius)
    {
        Ensure.Finite(center);
        Ensure.NonNegative(radius);
        var count = ShapeTessellation2D.ProjectedCurveSegments(Vector2f.UnitX, Vector2f.UnitY, (double)radius * CanvasScale);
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

    void ICanvas2D.StrokeSegment(Vector2f start, Vector2f end, Color4b color, float width) =>
        Stroke(start, end, color, width);

    void ICanvas2D.StrokePolyline(ReadOnlySpan<Vector2f> points, Color4b color, float width)
    {
        foreach (var segment in MeshTopology.Segments(points, closed: false))
            Stroke(segment.Start, segment.End, color, width);
    }

    private void Stroke(Vector2f start, Vector2f end, Color4b color, float width)
    {
        Span<Vector2f> vertices = stackalloc Vector2f[6];
        var count = StrokeTessellation2D.WriteSegment(vertices, start, end, width / CanvasScale);
        foreach (var triangle in MeshTopology.TriangleList(vertices[..count]))
            Triangle(triangle.A, triangle.B, triangle.C, color);
    }

    void ICanvas2D.FillConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b color)
    {
        Ensure.ThrowIfTooShort(points, 3);
        FillFan(points, color);
    }

    private void FillFan(ReadOnlySpan<Vector2f> points, Color4b color)
    {
        foreach (var triangle in MeshTopology.TriangleFan(points))
            Triangle(triangle.A, triangle.B, triangle.C, color);
    }
}
