using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Curves;

namespace App2d.Core.Rendering;

public static partial class AttachmentPainter
{
    private static void PaintJointPath(LayeredMesh mesh, JointPath path, PosedSkeleton2D pose)
    {
        mesh.Layer = 0;
        var width = path.Material.StrokeWidth ?? 0;
        // A single segment is just a line.
        if (path.Joints.Length == 2)
        {
            Segment(mesh, pose.World[(int)path.Joints[0]].Translation, pose.World[(int)path.Joints[1]].Translation, path.Material,
                pose.LayerOf(path.Joints[0]) + path.Layer, pose.LayerOf(path.Joints[1]) + path.Layer);
            return;
        }
        // Every limb is painted every frame, so its curve is measured on the stack rather than made.
        var count = path.Joints.Length;
        Span<Vector2f> corners = count <= 128 ? stackalloc Vector2f[count] : new Vector2f[count];
        Span<float> distance = count <= 128 ? stackalloc float[count] : new float[count];
        Span<float> trim = count <= 128 ? stackalloc float[count] : new float[count];
        Span<float> jointLayers = count <= 128 ? stackalloc float[count] : new float[count];
        for (var i = 0; i < count; i++)
        {
            corners[i] = pose.World[(int)path.Joints[i]].Translation;
            jointLayers[i] = pose.LayerOf(path.Joints[i]) + path.Layer;
        }
        var curve = RoundedPolylineCurve2D.Borrow(corners, path.Softness, distance, trim);
        var capacity = curve.SampleCapacity(path.Sections);
        Span<float> samples = capacity <= 128 ? stackalloc float[capacity] : new float[capacity];
        var amounts = curve.SampleParameters(path.Sections, samples);
        Span<Vector2f> points = amounts.Length <= 128 ? stackalloc Vector2f[amounts.Length] : new Vector2f[amounts.Length];
        Span<float> layers = amounts.Length <= 128 ? stackalloc float[amounts.Length] : new float[amounts.Length];
        for (var i = 0; i < amounts.Length; i++)
        {
            (points[i], layers[i]) = curve.EvaluateWithAttribute(jointLayers, amounts[i]);
        }
        // One ribbon through a bending path leaves no seams at the corners.
        if (path.Material.Edge is { } edge) mesh.Ribbon(points, layers, edge.Color, width + edge.Width * 2);
        if (path.Material.FillColor is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Ribbon(points, layers, ink, width);
            mesh.ApplyGradient(first, path.Material, ink, Vector3f.UnitY);
        }
    }

    private static void PaintMountedPath(LayeredMesh mesh, MountedPath path, PosedSkeleton2D pose)
    {
        if (path.Points.Length < 2) return;
        mesh.Layer = pose.MountLayer(path.Mount) + path.Layer;
        if (pose.IsMountPlanar(path.Mount))
        {
            var flat = path.Place(pose.MountFrame2D(path.Mount));
            Span<Vector2f> flatPlaced = path.Points.Length <= 64 ? stackalloc Vector2f[64] : new Vector2f[path.Points.Length];
            for (var i = 0; i < path.Points.Length; i++) flatPlaced[i] = flat.TransformPoint(path.Points[i]);
            Stroke(mesh, flatPlaced[..path.Points.Length], path.Material, flat.YAxis);
            return;
        }
        var place = path.Place(pose.MountFrame(path.Mount));
        Span<Vector3f> placed = path.Points.Length <= 64 ? stackalloc Vector3f[64] : new Vector3f[path.Points.Length];
        for (var i = 0; i < path.Points.Length; i++) placed[i] = place.TransformPoint(new(path.Points[i], 0));
        Stroke(mesh, placed[..path.Points.Length], path.Material, place.YAxis);
    }

    /// <summary>A 2D stroke of straight segments on the mesh's layer: the edge underneath along its whole length, wider by its width on each side, then the stroke itself.</summary>
    private static void Stroke(LayeredMesh mesh, ReadOnlySpan<Vector2f> points, RenderMaterial2D material, Vector2f localUp)
    {
        var width = material.StrokeWidth ?? 0;
        if (material.Edge is { } edge) mesh.Polyline(points, width + edge.Width * 2, edge.Color);
        if (material.FillColor is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Polyline(points, width, ink);
            mesh.ApplyGradient(first, material, ink, new(localUp, 0));
        }
    }

    /// <summary>A stroke of straight segments on the mesh's layer: the edge underneath along its whole length, wider by its width on each side, then the stroke itself.</summary>
    private static void Stroke(LayeredMesh mesh, ReadOnlySpan<Vector3f> points, RenderMaterial2D material, Vector3f localUp)
    {
        var width = material.StrokeWidth ?? 0;
        if (material.Edge is { } edge) mesh.Polyline(points, width + edge.Width * 2, edge.Color);
        if (material.FillColor is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Polyline(points, width, ink);
            mesh.ApplyGradient(first, material, ink, localUp);
        }
    }

    /// <summary>Strokes a straight line whose endpoints can have different layers.</summary>
    private static void Segment(LayeredMesh mesh, Vector2f from, Vector2f to, RenderMaterial2D material, float fromLayer, float toLayer)
    {
        var width = material.StrokeWidth ?? 0;
        if (material.Edge is { } edge) mesh.Line(from, to, width + edge.Width * 2, edge.Color, fromLayer, toLayer);
        if (material.FillColor is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Line(from, to, width, ink, fromLayer, toLayer);
            mesh.ApplyGradient(first, material, ink, Vector3f.UnitY);
        }
    }
}
