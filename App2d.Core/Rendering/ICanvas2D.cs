namespace App2d.Core.Rendering;

/// <summary>
/// Flat artwork in draw order. Positions and radii use world units, stroke widths use pixels.
/// Implementations consume the points during the call so the caller can reuse its scratch space.
/// </summary>
public interface ICanvas2D
{
    void FillDisk(Vector2f center, float radius, Color4b color);
    void StrokeCircle(Vector2f center, float radius, Color4b color, float width);
    void StrokeSegment(Vector2f start, Vector2f end, Color4b color, float width);
    void StrokePolyline(ReadOnlySpan<Vector2f> points, Color4b color, float width);
    void FillConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b color);
}
