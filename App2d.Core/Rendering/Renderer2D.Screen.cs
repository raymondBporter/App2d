using App2d.Core.Collision;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Validation;
using Microsoft.Xna.Framework.Graphics;
using System.Numerics;
using XnaVector3 = Microsoft.Xna.Framework.Vector3;

namespace App2d.Core.Rendering;

public sealed partial class Renderer2D
{
    /// <summary>
    /// Screen-space <see cref="ICanvas2D"/> whose positions, radii, and stroke widths are in device pixels (Y down).
    /// Use for HUD, backdrops, and screen-space debug overlays.
    /// </summary>
    public ICanvas2D Screen => _screen;

    /// <summary>Draws a finite screen-space segment with positions and width in device pixels (Y down).</summary>
    public void DrawScreenSegment(Vector2f start, Vector2f end, Color4b color,
        float strokeWidth = 2f, LineCap2D cap = LineCap2D.Butt)
    {
        RequireFrame();
        Ensure.Finite(start);
        Ensure.Finite(end);
        Ensure.Positive(strokeWidth);
        ValidateLineCap(cap);
        SelectBatch(null, null);
        Line(start, end, color, strokeWidth, cap, cap);
    }

    /// <summary>Draws a filled screen-space circle with center and radius in device pixels (Y down).</summary>
    public void DrawScreenDisk(Vector2f center, float radius, Color4b color)
    {
        RequireFrame();
        Ensure.Finite(center);
        Ensure.NonNegative(radius);
        if (radius == 0f) return;
        Span<Vector2f> points = stackalloc Vector2f[VertexGenerator2D.UnitCircleSegments];
        var segments = ShapeTessellation2D.CurveSegments(radius, Matrix3x2.Identity);
        VertexGenerator2D.WriteCircle(points[..segments], center, radius);
        DrawScreenConvexPolygon(points[..segments], color);
    }

    /// <summary>Draws a screen-space circle outline with center, radius, and stroke width in device pixels (Y down).</summary>
    public void DrawScreenCircle(Vector2f center, float radius, Color4b color, float strokeWidth = 2f)
    {
        RequireFrame();
        Ensure.Finite(center);
        Ensure.NonNegative(radius);
        Ensure.Positive(strokeWidth);
        SelectBatch(null, null);
        Span<Vector2f> points = stackalloc Vector2f[VertexGenerator2D.UnitCircleSegments];
        var segments = ShapeTessellation2D.CurveSegments(radius, Matrix3x2.Identity);
        VertexGenerator2D.WriteCircle(points[..segments], center, radius);
        StrokePolygon(points[..segments], Matrix3x2.Identity, color, strokeWidth);
    }

    /// <summary>Draws a screen-space polyline with positions and width in device pixels (Y down).</summary>
    public void DrawScreenPolyline(ReadOnlySpan<Vector2f> points, Color4b color,
        float strokeWidth = 2f, LineCap2D cap = LineCap2D.Butt)
    {
        RequireFrame();
        Ensure.Positive(strokeWidth);
        ValidateLineCap(cap);
        foreach (var point in points)
        {
            Ensure.Finite(point, nameof(points));
        }

        SelectBatch(null, null);
        for (var i = 1; i < points.Length; i++)
        {
            Line(points[i - 1], points[i], color, strokeWidth,
                i == 1 ? cap : LineCap2D.Butt,
                i == points.Length - 1 ? cap : LineCap2D.Butt);
        }
    }

    /// <summary>Draws a filled screen-space rectangle with bounds in device pixels (Y down).</summary>
    public void DrawScreenRectangle(ScreenRectangle2D bounds, Color4b color) =>
        DrawScreenRectangle(bounds, color, null, 0f);

    /// <summary>Draws a screen-space rectangle with optional fill and outline width in device pixels (Y down).</summary>
    public void DrawScreenRectangle(ScreenRectangle2D bounds, Color4b? fillColor, Color4b? outlineColor = null, float strokeWidth = 0f)
    {
        Span<Vector2f> corners =
        [
            new(bounds.Left, bounds.Top),
            new(bounds.Right, bounds.Top),
            new(bounds.Right, bounds.Bottom),
            new(bounds.Left, bounds.Bottom)
        ];
        DrawScreenConvexPolygon(corners, fillColor, outlineColor, strokeWidth);
    }

    /// <summary>Draws a filled screen-space convex polygon with vertices in device pixels (Y down).</summary>
    public void DrawScreenConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b color) =>
        DrawScreenConvexPolygon(points, color, null, 0f);

    /// <summary>Draws a screen-space convex polygon with optional fill and outline width in device pixels (Y down).</summary>
    public void DrawScreenConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b? fillColor,
        Color4b? outlineColor = null, float strokeWidth = 0f)
    {
        RequireFrame();
        Ensure.ThrowIfTooShort(points, 3);
        if (fillColor is null && outlineColor is null)
        {
            throw new ArgumentException("Provide a fill color, an outline color, or both.", nameof(fillColor));
        }

        foreach (var point in points)
        {
            Ensure.Finite(point, nameof(points));
        }

        SelectBatch(null, null);
        if (fillColor is { } fill)
        {
            foreach (var triangle in MeshTopology.TriangleFan(points))
            {
                Triangle(Vertex(triangle.A, fill), Vertex(triangle.B, fill), Vertex(triangle.C, fill));
            }
        }

        if (outlineColor is { } outline && strokeWidth > 0f)
        {
            StrokePolygon(points, Matrix3x2.Identity, outline, strokeWidth);
        }
    }

    /// <summary>Draws a screen-space ellipse with optional fill and outline width in device pixels (Y down).</summary>
    public void DrawScreenEllipse(Vector2f center, Vector2f radii, Color4b? fillColor,
        Color4b? outlineColor = null, float strokeWidth = 0f)
    {
        RequireFrame();
        Ensure.Finite(center);
        Ensure.NonNegative(radii);
        if (fillColor is null && outlineColor is null)
        {
            throw new ArgumentException("Provide a fill color, an outline color, or both.", nameof(fillColor));
        }

        if (radii.X == 0f || radii.Y == 0f) return;
        Span<Vector2f> points = stackalloc Vector2f[VertexGenerator2D.UnitCircleSegments];
        var segments = ShapeTessellation2D.CurveSegments(MathF.Max(radii.X, radii.Y), Matrix3x2.Identity);
        VertexGenerator2D.WriteEllipse(points[..segments], center, radii);
        DrawScreenConvexPolygon(points[..segments], fillColor, outlineColor, strokeWidth);
    }

    /// <summary>Draws a solid-color screen-space quad strip in device pixels (Y down).</summary>
    public void DrawScreenQuadStrip(ReadOnlySpan<Vector2f> left, ReadOnlySpan<Vector2f> right, Color4b color)
    {
        RequireFrame();
        Ensure.ThrowIfTooShort(left, 2);
        Ensure.SameCount(right.Length, left.Length, "Left and right edges must have the same vertex count.", nameof(right));
        SelectBatch(null, null);

        color = ApplyDesaturation(color);
        var premul = Color4b.FromNonPremultiplied(color.R, color.G, color.B, color.A);
        var prevL = new VertexPositionColorTexture(new XnaVector3(left[0].X, left[0].Y, 0), premul, default);
        var prevR = new VertexPositionColorTexture(new XnaVector3(right[0].X, right[0].Y, 0), premul, default);

        for (var i = 1; i < left.Length; i++)
        {
            var curL = new VertexPositionColorTexture(new XnaVector3(left[i].X, left[i].Y, 0), premul, default);
            var curR = new VertexPositionColorTexture(new XnaVector3(right[i].X, right[i].Y, 0), premul, default);

            if (_vertexCount + 6 > _vertices.Length)
            {
                Flush();
            }

            _vertices[_vertexCount++] = prevL;
            _vertices[_vertexCount++] = curL;
            _vertices[_vertexCount++] = curR;
            _vertices[_vertexCount++] = prevL;
            _vertices[_vertexCount++] = curR;
            _vertices[_vertexCount++] = prevR;

            prevL = curL;
            prevR = curR;
        }
    }

    /// <summary>Draws a local shape placed directly into device pixels with a shader.</summary>
    public void DrawScreenShape(Shape2D shape, Matrix3x2 localToScreen, IShader2D material)
    {
        RequireFrame();
        Ensure.NotNull(shape);
        Ensure.NotNull(material);
        Ensure.Finite(localToScreen);
        DrawMaterial(shape, localToScreen, ShapeBounds2D.Calculate(shape), material);
    }

    /// <summary>
    /// Projects a world-space shape into screen space and draws a debug/editor overlay with constant screen-pixel outline width.
    /// </summary>
    public void DrawScreenOverlay(Shape2D shape, Matrix3x2 localToWorld,
        Color4b? fillColor = null, Color4b? outlineColor = null, float screenOutlineWidth = 2f)
    {
        RequireFrame();
        Ensure.NotNull(shape);
        Ensure.Finite(localToWorld);
        if (fillColor is null && outlineColor is null)
        {
            throw new ArgumentException("Provide a fill color, an outline color, or both.", nameof(fillColor));
        }

        DrawOverlayCore(shape, View.LocalToDevice(localToWorld), ShapeBounds2D.Calculate(shape),
            fillColor, outlineColor, screenOutlineWidth);
    }

    /// <summary>
    /// Projects a world-space shape into screen space and draws a debug/editor overlay with constant screen-pixel outline width.
    /// </summary>
    public void DrawScreenOverlay(Shape2D shape, Color4b? fillColor = null, Color4b? outlineColor = null,
        float screenOutlineWidth = 2f) =>
        DrawScreenOverlay(shape, Matrix3x2.Identity, fillColor, outlineColor, screenOutlineWidth);

    /// <summary>
    /// Projects a collider into screen space and draws a debug overlay with constant screen-pixel outline width.
    /// </summary>
    public void DrawScreenOverlay(Collider2D collider, Color4b? fillColor = null, Color4b? outlineColor = null,
        float screenOutlineWidth = 2f)
    {
        RequireFrame();
        Ensure.NotNull(collider);
        if (fillColor is null && outlineColor is null)
        {
            throw new ArgumentException("Provide a fill color, an outline color, or both.", nameof(fillColor));
        }

        if (!IsCulled(collider.WorldBounds))
        {
            DrawOverlayCore(collider.Shape, View.LocalToDevice(collider.Pose.ToMatrix()), collider.LocalBounds,
                fillColor, outlineColor, screenOutlineWidth);
        }
    }

    private void DrawOverlayCore(Shape2D shape, Matrix3x2 matrix, Rect2f bounds,
        Color4b? fillColor, Color4b? outlineColor, float screenOutlineWidth)
    {
        SelectBatch(null, null);
        if (fillColor is { } fill)
        {
            FillShape(shape, matrix, bounds.IsFinite ? bounds : GetVisibleLocalBounds(matrix), new SolidColorShader(fill));
        }

        if (outlineColor is { } outline)
        {
            Ensure.Positive(screenOutlineWidth);
            OutlineShape(shape, matrix, bounds, outline, screenOutlineWidth);
        }
    }

    private sealed class ScreenCanvas2D(Renderer2D renderer) : ICanvas2D
    {
        public void FillDisk(Vector2f center, float radius, Color4b color) =>
            renderer.DrawScreenDisk(center, radius, color);

        public void StrokeCircle(Vector2f center, float radius, Color4b color, float width) =>
            renderer.DrawScreenCircle(center, radius, color, width);

        public void StrokeSegment(Vector2f start, Vector2f end, Color4b color, float width, LineCap2D cap) =>
            renderer.DrawScreenSegment(start, end, color, width, cap);

        public void StrokePolyline(ReadOnlySpan<Vector2f> points, Color4b color, float width, LineCap2D cap) =>
            renderer.DrawScreenPolyline(points, color, width, cap);

        public void FillConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b color) =>
            renderer.DrawScreenConvexPolygon(points, color);

        public void DrawConvexPolygon(ReadOnlySpan<Vector2f> points, Color4b? fillColor, Color4b? outlineColor,
            float strokeWidth) =>
            renderer.DrawScreenConvexPolygon(points, fillColor, outlineColor, strokeWidth);

        public void DrawEllipse(Vector2f center, Vector2f radii, Color4b? fillColor, Color4b? outlineColor,
            float strokeWidth) =>
            renderer.DrawScreenEllipse(center, radii, fillColor, outlineColor, strokeWidth);
    }
}
