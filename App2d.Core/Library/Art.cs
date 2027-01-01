using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using System.Collections.Immutable;

namespace App2d.Core.Library;

/// <summary>Shared <see cref="RenderGraphic"/> and material shorthand builders for procedural library artwork.</summary>
internal static class Art
{
    /// <summary>The near-black outline ink shared across characters and props.</summary>
    public const string Ink = "#222b32";

    /// <summary>A plain fill, edged in ink unless told otherwise; a stroke width makes it a line.</summary>
    public static RenderMaterial2D Paint(string fill, float edge = 0, string edgeColor = Ink, float? stroke = null) =>
        new() { Fill = fill, StrokeWidth = stroke, Outline = edge > 0 ? new(edgeColor, edge) : null };

    public static RenderGraphic Polygon(string color, float layer, params Vector2f[] points) =>
        Polygon(Paint(color), layer, points);

    public static RenderGraphic Polygon(RenderMaterial2D material, float layer, params Vector2f[] points) =>
        RenderGraphic.Shape(SimplePolygon2D.Create(points), material, layer);

    public static RenderGraphic Oval(string color, float layer, float x, float y, float rx, float ry) =>
        Oval(Paint(color), layer, x, y, rx, ry);

    public static RenderGraphic Oval(RenderMaterial2D material, float layer, float x, float y, float rx, float ry) =>
        RenderGraphic.Shape(Ellipse2D.Create(new(rx, ry), new(x, y)), material, layer);

    public static RenderGraphic Line(string color, float layer, float width, params ImmutableArray<Vector2f> points) =>
        RenderGraphic.Path(points, Paint(color, stroke: width), layer);
}
