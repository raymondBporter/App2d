using App2d.Core.Geometry.Meshes.Tessellation;

namespace App2d.Core.Rendering;

/// <summary>
/// Flat artwork in draw order. Positions, radii, and stroke widths all share the canvas's own coordinate space
/// (world units on <see cref="App2d.Rendering.Renderer2D"/>, local units on <see cref="LayeredMesh"/>, or screen pixels
/// on <see cref="App2d.Rendering.Renderer2D.Screen"/>). Implementations consume spans during the call so the caller can reuse scratch space.
/// </summary>
public interface ICanvas2D
{
    void FillDisk(Vector2f center, float radius, Color4b color);
    void StrokeCircle(Vector2f center, float radius, Color4b color, float width);
    void StrokeSegment(Vector2f start, Vector2f end, Color4b color, float width, LineCap2D cap = LineCap2D.Butt);
    void StrokePolyline(ReadOnlySpan<Vector2f> points, Color4b color, float width, LineCap2D cap = LineCap2D.Butt);
    void FillConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b color);
    void DrawConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b? fillColor,
        Color4b? outlineColor = null, float strokeWidth = 0f);
    void DrawEllipse(Vector2f center, Vector2f radii, Color4b? fillColor,
        Color4b? outlineColor = null, float strokeWidth = 0f);
}
