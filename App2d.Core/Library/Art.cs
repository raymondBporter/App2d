using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library;

/// <summary>Shared <see cref="RenderGraphic"/> shorthand builders for procedural library artwork.</summary>
internal static class Art
{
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
