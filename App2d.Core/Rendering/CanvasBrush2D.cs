using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Rendering;

/// <summary>
/// Zero-allocation immediate-mode drawing cursor over an <see cref="ICanvas2D"/> in a local 2D coordinate frame,
/// sharing a default ink color and supporting both raw colors and <see cref="RenderMaterial2D"/> presets.
/// Works identically against <see cref="Renderer2D"/> and <see cref="LayeredMesh"/>.
/// </summary>
public readonly record struct CanvasBrush2D
{
    private readonly ICanvas2D _canvas;
    private readonly Matrix3x2 _transform;
    private readonly float _strokeScale;
    private readonly Vector2f _radiiScale;
    private readonly bool _isAxisAligned;

    public CanvasBrush2D(ICanvas2D canvas, Matrix3x2 transform, Color4b ink = default, float strokeScale = 1f)
    {
        Ensure.NotNull(canvas);
        Ensure.Finite(transform);
        Ensure.Positive(strokeScale);
        _canvas = canvas;
        _transform = transform;
        Ink = ink;
        _strokeScale = strokeScale;
        _isAxisAligned = transform.M12 == 0f && transform.M21 == 0f;
        _radiiScale = new(MathF.Abs(transform.M11), MathF.Abs(transform.M22));
    }

    public ICanvas2D Canvas => _canvas;
    public Matrix3x2 Transform => _transform;
    public Color4b Ink { get; }
    public float StrokeScale => _strokeScale;

    /// <summary>Creates a brush placed at <paramref name="origin"/> with optional counter-clockwise <paramref name="angle"/> (radians) and uniform <paramref name="scale"/>.</summary>
    public static CanvasBrush2D At(ICanvas2D canvas, Vector2f origin, Color4b ink = default, float angle = 0f, float scale = 1f)
    {
        Ensure.Finite(origin);
        Ensure.Finite(angle);
        Ensure.Positive(scale);
        var transform = Matrix3x2.Identity;
        if (scale != 1f) transform *= Matrix3x2.CreateScale(scale);
        if (angle != 0f) transform *= Matrix3x2.CreateRotation(angle);
        transform *= Matrix3x2.CreateTranslation(origin.X, origin.Y);
        return new(canvas, transform, ink, scale);
    }

    /// <summary>Creates an axis-aligned brush with independent X/Y scaling (including horizontal/vertical flips) and an explicit stroke scale.</summary>
    public static CanvasBrush2D Scaled(ICanvas2D canvas, Vector2f origin, float scaleX, float scaleY, float strokeScale, Color4b ink = default)
    {
        Ensure.Finite(origin);
        Ensure.Finite(scaleX);
        Ensure.Finite(scaleY);
        return new(canvas, Matrix3x2.CreateScale(scaleX, scaleY) * Matrix3x2.CreateTranslation(origin.X, origin.Y), ink, strokeScale);
    }

    public CanvasBrush2D WithInk(Color4b ink) => new(_canvas, _transform, ink, _strokeScale);

    public Vector2f Point(float x, float y) => Vector2f.Transform(new(x, y), _transform);
    public Vector2f Point(Vector2f local) => Vector2f.Transform(local, _transform);

    public void Line(float x1, float y1, float x2, float y2, Color4b color, float width,
        LineCap2D cap = LineCap2D.Butt, StrokeUnits2D units = StrokeUnits2D.World) =>
        _canvas.StrokeSegment(Point(x1, y1), Point(x2, y2), color, ScaleWidth(width, units), cap, units);

    public void Line(float x1, float y1, float x2, float y2, RenderMaterial2D material,
        LineCap2D cap = LineCap2D.Butt, StrokeUnits2D units = StrokeUnits2D.World)
    {
        Ensure.NotNull(material);
        var width = material.StrokeWidth ?? 0f;
        if (material.Edge is { } edge)
            Line(x1, y1, x2, y2, edge.Color, width + edge.Width * 2f, cap, material.OutlineUnits);
        if (material.FillColor is { } fill && width > 0f)
            Line(x1, y1, x2, y2, fill, width, cap, units);
    }

    /// <summary>Strokes an ink backing line widened by <paramref name="border"/>, followed by the inner <paramref name="fill"/> stroke.</summary>
    public void InkedLine(float x1, float y1, float x2, float y2, Color4b fill, float width, float border,
        LineCap2D cap = LineCap2D.Butt, StrokeUnits2D units = StrokeUnits2D.World)
    {
        if (border > 0f) Line(x1, y1, x2, y2, Ink, width + border, cap, units);
        Line(x1, y1, x2, y2, fill, width, cap, units);
    }

    /// <summary>Draws a filled disk in local scale, optionally backed by a concentric ink disk widened by <paramref name="border"/>.</summary>
    public void Dot(float x, float y, float radius, Color4b fill, float border = 0f)
    {
        var center = Point(x, y);
        if (border > 0f) _canvas.FillDisk(center, (radius + border) * _strokeScale, Ink);
        _canvas.FillDisk(center, radius * _strokeScale, fill);
    }

    public void Ring(float x, float y, float radius, Color4b color, float width, StrokeUnits2D units = StrokeUnits2D.World) =>
        _canvas.StrokeCircle(Point(x, y), radius * _strokeScale, color, ScaleWidth(width, units), units);

    public void Oval(float x, float y, float rx, float ry, Color4b fill, float outlineWidth = 0f) =>
        DrawOval(x, y, rx, ry, fill, outlineWidth > 0f ? Ink : null, outlineWidth, StrokeUnits2D.World);

    public void Oval(float x, float y, float rx, float ry, RenderMaterial2D material)
    {
        Ensure.NotNull(material);
        var edge = material.Edge;
        DrawOval(x, y, rx, ry, material.FillColor, edge?.Color, edge?.Width ?? 0f, material.OutlineUnits);
    }

    public void Tri(float x1, float y1, float x2, float y2, float x3, float y3, Color4b fill, float outlineWidth = 0f) =>
        _canvas.DrawConvexPolygon([Point(x1, y1), Point(x2, y2), Point(x3, y3)], fill,
            outlineWidth > 0f ? Ink : null, ScaleOutline(outlineWidth, StrokeUnits2D.World));

    public void Tri(float x1, float y1, float x2, float y2, float x3, float y3, RenderMaterial2D material)
    {
        Ensure.NotNull(material);
        var edge = material.Edge;
        _canvas.DrawConvexPolygon([Point(x1, y1), Point(x2, y2), Point(x3, y3)], material.FillColor,
            edge?.Color, ScaleOutline(edge?.Width ?? 0f, material.OutlineUnits), material.OutlineUnits);
    }

    public void Quad(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, Color4b fill, float outlineWidth = 0f) =>
        _canvas.DrawConvexPolygon([Point(x1, y1), Point(x2, y2), Point(x3, y3), Point(x4, y4)], fill,
            outlineWidth > 0f ? Ink : null, ScaleOutline(outlineWidth, StrokeUnits2D.World));

    public void Box(float x, float y, float width, float height, Color4b fill, float outlineWidth = 0f) =>
        Quad(x, y, x + width, y, x + width, y + height, x, y + height, fill, outlineWidth);

    public void Box(float x, float y, float width, float height, RenderMaterial2D material)
    {
        Ensure.NotNull(material);
        var edge = material.Edge;
        _canvas.DrawConvexPolygon([Point(x, y), Point(x + width, y), Point(x + width, y + height), Point(x, y + height)],
            material.FillColor, edge?.Color, ScaleOutline(edge?.Width ?? 0f, material.OutlineUnits), material.OutlineUnits);
    }

    public void Polygon(ReadOnlySpan<Vector2f> localPoints, Color4b? fill, Color4b? outline = null,
        float outlineWidth = 0f, StrokeUnits2D units = StrokeUnits2D.World)
    {
        Ensure.ThrowIfTooShort(localPoints, 3);
        Span<Vector2f> world = localPoints.Length <= 64 ? stackalloc Vector2f[localPoints.Length] : new Vector2f[localPoints.Length];
        for (var i = 0; i < localPoints.Length; i++) world[i] = Point(localPoints[i]);
        _canvas.DrawConvexPolygon(world, fill, outline, ScaleOutline(outlineWidth, units), units);
    }

    public void Polygon(ReadOnlySpan<Vector2f> localPoints, RenderMaterial2D material)
    {
        Ensure.NotNull(material);
        var edge = material.Edge;
        Polygon(localPoints, material.FillColor, edge?.Color, edge?.Width ?? 0f, material.OutlineUnits);
    }

    private void DrawOval(float x, float y, float rx, float ry, Color4b? fill, Color4b? outline, float outlineWidth, StrokeUnits2D units)
    {
        Ensure.NonNegative(rx);
        Ensure.NonNegative(ry);
        var scaledOutline = ScaleOutline(outlineWidth, units);
        if (_isAxisAligned)
        {
            _canvas.DrawEllipse(Point(x, y), new(rx * _radiiScale.X, ry * _radiiScale.Y), fill, outline, scaledOutline, units);
            return;
        }

        if (rx == 0f || ry == 0f) return;
        Span<Vector2f> ring = stackalloc Vector2f[32];
        VertexGenerator2D.WriteEllipse(ring, new(x, y), new(rx, ry));
        for (var i = 0; i < ring.Length; i++) ring[i] = Point(ring[i]);
        _canvas.DrawConvexPolygon(ring, fill, outline, scaledOutline, units);
    }

    private float ScaleWidth(float width, StrokeUnits2D units) =>
        units == StrokeUnits2D.World ? width * _strokeScale : width;

    private float ScaleOutline(float width, StrokeUnits2D units) =>
        width > 0f ? ScaleWidth(width, units) : 0f;
}
