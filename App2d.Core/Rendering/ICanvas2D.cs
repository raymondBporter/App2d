using App2d.Core.Geometry.Meshes.Tessellation;

namespace App2d.Core.Rendering;

/// <summary>
/// Flat artwork in draw order. Positions and radii use world units; stroke widths default to pixels
/// (or world units via <see cref="StrokeUnits2D.World"/>). Implementations consume the points during
/// the call so the caller can reuse its scratch space.
/// </summary>
public interface ICanvas2D
{
    void FillDisk(Vector2f center, float radius, Color4b color);
    void StrokeCircle(Vector2f center, float radius, Color4b color, float width,
        StrokeUnits2D units = StrokeUnits2D.Pixels);
    void StrokeSegment(Vector2f start, Vector2f end, Color4b color, float width,
        LineCap2D cap = LineCap2D.Butt, StrokeUnits2D units = StrokeUnits2D.Pixels);
    void StrokePolyline(ReadOnlySpan<Vector2f> points, Color4b color, float width,
        LineCap2D cap = LineCap2D.Butt, StrokeUnits2D units = StrokeUnits2D.Pixels);
    void FillConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b color);
    void DrawConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b? fillColor,
        Color4b? outlineColor = null, float strokeWidth = 0f, StrokeUnits2D units = StrokeUnits2D.World);
    void DrawEllipse(Vector2f center, Vector2f radii, Color4b? fillColor,
        Color4b? outlineColor = null, float strokeWidth = 0f, StrokeUnits2D units = StrokeUnits2D.World);
}
