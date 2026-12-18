using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using System.Collections.Immutable;

namespace App2d.Core.Rendering;

/// <summary>Paints one finite outline on the mesh's current layer. Effects work in the shape's local coordinates.</summary>
public static class ShapePainter2D
{
    public static void Paint(LayeredMesh mesh, Shape2D shape, RenderMaterial2D material, Frame3D placement,
        ImmutableArray<RenderEffect2D> effects = default, float time = 0)
    {
        var segments = RoundSegments;
        if (shape is Circle2D or Ellipse2D)
        {
            var (center, x, y) = PlacedEllipse(shape, placement);
            if (mesh.PixelsPerUnit > 0)
                segments = ShapeTessellation2D.ProjectedCurveSegments(x.XY, y.XY, mesh.PixelsPerUnit);

            // Place the rim once for both the fan and the stroke. Stroke after placement so the
            // ellipse's unequal radii never stretch the ink. Effects need their local points below.
            if (effects.IsDefaultOrEmpty)
            {
                var points = mesh.SurfacePoints(segments);
                var circle = VertexGenerator2D.UnitCircle;
                var stride = VertexGenerator2D.UnitCircleSegments / segments;
                for (var i = 0; i < segments; i++)
                {
                    var direction = circle[i * stride];
                    points[i] = center + x * direction.X + y * direction.Y;
                }
                PaintSurface(mesh, material, placement.YAxis, points, null);
                return;
            }
        }
        else if (shape is Capsule2 capsule && mesh.PixelsPerUnit > 0)
        {
            segments = ShapeTessellation2D.ProjectedCurveSegments(placement.XAxis.XY, placement.YAxis.XY,
                (double)mesh.PixelsPerUnit * capsule.Radius);
        }

        if (!effects.IsDefaultOrEmpty)
        {
            var surface = PreparedSurface2D.For(shape, effects, segments);
            var points = mesh.SurfacePoints(surface.Outline.Length);
            for (var i = 0; i < points.Length; i++)
                points[i] = placement.TransformPoint(new(surface.DeformPoint(surface.Outline[i], time), 0));
            PaintSurface(mesh, material, placement.YAxis, points, surface);
            return;
        }
        if (material.FillColor is { } fill)
        {
            var first = mesh.Count;
            mesh.Fill(shape, placement, fill, segments);
            mesh.ApplyGradient(first, material, fill, placement.YAxis);
        }
        if (material.Edge is { } edge) mesh.Outline(shape, placement, edge.Color, edge.Width, segments);
    }

    internal const int RoundSegments = 48;

    private static (Vector3f Center, Vector3f X, Vector3f Y) PlacedEllipse(Shape2D shape, Frame3D placement)
    {
        if (shape is Circle2D circle)
            return (placement.TransformPoint(new(circle.Center, 0)), placement.XAxis * circle.Radius, placement.YAxis * circle.Radius);

        var ellipse = (Ellipse2D)shape;
        var frame = ellipse.Frame;
        return (placement.TransformPoint(new(frame.Center, 0)),
            placement.TransformDirection(new(frame.Axis * ellipse.Radii.X, 0)),
            placement.TransformDirection(new(frame.Perp * ellipse.Radii.Y, 0)));
    }

    private static void PaintSurface(LayeredMesh mesh, RenderMaterial2D material, Vector3f up, ReadOnlySpan<Vector3f> points, PreparedSurface2D? surface)
    {
        if (material.FillColor is { } fill)
        {
            var first = mesh.Count;
            var triangles = surface is null ? MeshTopology.TriangleFan(points.Length) : surface.Topology;
            foreach (var (a, b, c) in triangles)
                mesh.Triangle(points[a], points[b], points[c], fill);
            mesh.ApplyGradient(first, material, fill, up);
        }
        surface?.Emit(mesh, points);
        if (material.Edge is { } edge)
            mesh.Polyline(points, edge.Width, edge.Color, closed: true, -LayeredMesh.InkLift);
    }
}
