using App2d.Core.Rendering;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace App2d.Core.Characters.Attachments;

/// <summary>Paints attachments onto a <see cref="LayeredMesh"/>. A smaller layer is nearer the viewer.</summary>
public static class AttachmentPainter
{
    /// <summary>Adds every attachment to the mesh for a posed skeleton.</summary>
    public static void Paint(LayeredMesh mesh, PosedSkeleton2D pose, ImmutableArray<Attachment> attachments) => Paint(mesh, pose, attachments.AsSpan());

    /// <summary>Adds every attachment to the mesh for a posed skeleton.</summary>
    [OverloadResolutionPriority(1)]
    public static void Paint(LayeredMesh mesh, PosedSkeleton2D pose, ReadOnlySpan<Attachment> attachments)
    {
        foreach (var attachment in attachments) attachment.Paint(mesh, pose);
        mesh.Layer = 0;
    }

    /// <summary>The colour a material fills with, or strokes a path in.</summary>
    internal static Color4b? Fill(RenderMaterial2D material) => material.FillColor;

    /// <summary>The colour and width a material edges with, when it has an edge.</summary>
    internal static (Color4b Color, float Width)? Edge(RenderMaterial2D material) => material.Edge;

    /// <summary>A 2D stroke of straight segments on the mesh's layer: the edge underneath along its whole length, wider by its width on each side, then the stroke itself.</summary>
    internal static void Stroke(LayeredMesh mesh, ReadOnlySpan<Vector2f> points, RenderMaterial2D material, Vector2f localUp)
    {
        var width = material.StrokeWidth ?? 0;
        if (Edge(material) is { } edge) mesh.Polyline(points, width + edge.Width * 2, edge.Color);
        if (Fill(material) is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Polyline(points, width, ink);
            mesh.ApplyGradient(first, material, ink, new(localUp, 0));
        }
    }

    /// <summary>A stroke of straight segments on the mesh's layer: the edge underneath along its whole length, wider by its width on each side, then the stroke itself.</summary>
    internal static void Stroke(LayeredMesh mesh, ReadOnlySpan<Vector3f> points, RenderMaterial2D material, Vector3f localUp)
    {
        var width = material.StrokeWidth ?? 0;
        if (Edge(material) is { } edge) mesh.Polyline(points, width + edge.Width * 2, edge.Color);
        if (Fill(material) is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Polyline(points, width, ink);
            mesh.ApplyGradient(first, material, ink, localUp);
        }
    }

    /// <summary>One straight 2D stroke: the edge underneath, wider by its width on each side, then the stroke itself.</summary>
    internal static void Segment(LayeredMesh mesh, Vector2f from, Vector2f to, RenderMaterial2D material, float fromLayer = 0, float toLayer = 0) =>
        Segment(mesh, new Vector3f(from, 0), new Vector3f(to, 0), material, fromLayer, toLayer);

    /// <summary>
    /// One straight stroke: the edge underneath, wider by its width on each side, then the stroke itself. Each end may sit at
    /// its own layer, on top of the mesh's.
    /// </summary>
    internal static void Segment(LayeredMesh mesh, Vector3f from, Vector3f to, RenderMaterial2D material, float fromLayer = 0, float toLayer = 0)
    {
        var width = material.StrokeWidth ?? 0;
        if (Edge(material) is { } edge) mesh.Line(from, to, width + edge.Width * 2, edge.Color, fromLayer, toLayer);
        if (Fill(material) is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Line(from, to, width, ink, fromLayer, toLayer);
            mesh.ApplyGradient(first, material, ink, Vector3f.UnitY);
        }
    }
}
