using App2d.Core.Geometry.Clipping;
using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Validation;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using App2d.Core.Geometry.Primitives.Operations;

namespace App2d.Core.Characters.Attachments;

/// <summary>
/// One drawn piece of a character: how it looks, and one number for its place in the drawing order. That number is an
/// offset from the layer of the joint or mount the piece is on, so a piece on the left arm is drawn with the left arm
/// wherever a clip puts it; smaller is nearer the viewer. A character is a skeleton and a list of these. The pose stays 2D
/// and knows nothing about them, and each kind of piece knows how to paint itself.
/// </summary>
public abstract record Attachment(string Name, RenderMaterial2D Material, float Layer)
{
    /// <summary>Adds this piece's triangles to the mesh for a posed skeleton.</summary>
    public abstract void Paint(LayeredMesh mesh, PosedSkeleton2D pose);

    /// <summary>
    /// This piece flipped left to right in its mount's own axes, for the other side of a pair: the right glove from the left.
    /// A piece drawn through joints has no side and returns itself.
    /// </summary>
    public virtual Attachment Mirrored() => this;

    /// <summary>
    /// This piece for a skeleton that numbers its joints and mounts differently, as a <see cref="SkeletonGraft2D"/> does, at a
    /// size; null when a joint or mount it is drawn on is gone there. A line's width is kept at any size.
    /// </summary>
    public abstract Attachment? Renumbered(ImmutableArray<int> joints, ImmutableArray<int> mounts, float scale = 1);

    /// <summary>Every piece that still has somewhere to be drawn, renumbered.</summary>
    public static ImmutableArray<Attachment> Renumbered(ImmutableArray<Attachment> pieces, ImmutableArray<int> joints, ImmutableArray<int> mounts, float scale = 1) =>
        [.. pieces.Select(p => p.Renumbered(joints, mounts, scale)).OfType<Attachment>()];
}

/// <summary>A second colour painted over part of a shape and cut to its outline: a belly, a wing's bone. Its corners are in the shape's own axes and must be convex.</summary>
public sealed record PaintPatch(string Fill, ImmutableArray<Vector2f> Corners)
{
    /// <summary>How much nearer the viewer each patch sits than the one under it, so it never fights the shape for the same depth.</summary>
    internal const float Lift = .00001f;
}

/// <summary>
/// A shape drawn in a mount's own axes, filled and edged. At zero <see cref="Thickness"/> it stays flat; with a positive
/// thickness it extrudes into a shaded 3D solid without leaving 2D shape authoring.
/// </summary>
public sealed record MountedShape(string Name, int Mount, Shape2D Shape, RenderMaterial2D Material, float Layer = 0) : Attachment(Name, Material, Layer)
{
    /// <summary>How many straight pieces a round shape's outline is cut into.</summary>
    public const int RoundSegments = 48;

    private IndexedMesh3D? _extrudedSolid;

    /// <summary>Further colours painted over a flat shape's fill, under the edge.</summary>
    public ImmutableArray<PaintPatch> Patches { get; init; } = [];

    /// <summary>Extrusion depth along the mount's Z axis; zero keeps the shape flat.</summary>
    public float Thickness { get; init; }

    /// <summary>The cached 3D solid when <see cref="Thickness"/> is positive, or null for a flat shape.</summary>
    public IndexedMesh3D? ExtrudedSolid
    {
        get => Thickness > 0 ? _extrudedSolid ??= MeshGenerators3D.Extrude(Shape, Thickness) : null;
        internal init => _extrudedSolid = value;
    }

    public override Attachment? Renumbered(ImmutableArray<int> joints, ImmutableArray<int> mounts, float scale = 1)
    {
        if (mounts[Mount] < 0) return null;
        var piece = this with { Mount = mounts[Mount] };
        if (scale == 1) return piece;
        return piece.Transformed(Similarity2D.FromScale(scale));
    }

    public override Attachment Mirrored() => Transformed(Similarity2D.FlipX);

    private MountedShape Transformed(Similarity2D transform) => new(Name, Mount, Shape.Transform(transform), Material, Layer)
    {
        Thickness = Thickness * transform.Scale,
        Patches = [.. Patches.Select(patch => patch with { Corners = [.. patch.Corners.Select(transform.TransformPoint)] })]
    };

    /// <summary>Adds the shape's outline in the skeleton's own space, for a mount that lies flat.</summary>
    public void Trace(Skeleton2D skeleton, ReadOnlySpan<RigidTransform2D> world, List<Vector2f> points)
    {
        var place = skeleton.Mounts[Mount].World(world).ToFrame();
        var count = Shape.GetOutlineVertCount(RoundSegments);
        Span<Vector2f> buffer = count <= 64 ? stackalloc Vector2f[count] : new Vector2f[count];
        foreach (var vertex in Shape.GetOutlineVerts(buffer, RoundSegments)) points.Add(place.TransformPoint(vertex));
    }

    public override void Paint(LayeredMesh mesh, PosedSkeleton2D pose)
    {
        mesh.Layer = pose.MountLayer(Mount) + Layer;
        if (ExtrudedSolid is { } solid)
        {
            var solidEdge = AttachmentPainter.Edge(Material);
            mesh.Solid(solid, pose.MountFrame(Mount), AttachmentPainter.Fill(Material), solidEdge?.Color, solidEdge?.Width ?? 0, DirectionalLight3D.Props,
                gradientEnd: Material.GradientEndColor);
            return;
        }
        var segments = SegmentsIn(mesh);
        if (pose.IsMountPlanar(Mount))
        {
            var flat = pose.MountFrame2D(Mount);
            if (AttachmentPainter.Fill(Material) is { } flatFill)
            {
                var first = mesh.Count;
                mesh.Fill(Shape, flat, flatFill, segments);
                mesh.ApplyGradient(first, Material, flatFill, new(flat.YAxis, 0));
            }
            if (!Patches.IsEmpty)
            {
                foreach (var cut in Cuts.GetValue(this, static shape => shape.CutPatches()))
                {
                    for (var i = 0; i < cut.Triangles.Length; i += 3)
                    {
                        mesh.Triangle(flat.TransformPoint(cut.Triangles[i]), flat.TransformPoint(cut.Triangles[i + 1]), flat.TransformPoint(cut.Triangles[i + 2]), cut.Color, cut.Lift, cut.Lift, cut.Lift);
                    }
                }
            }
            if (AttachmentPainter.Edge(Material) is { } flatEdge) mesh.Outline(Shape, flat, flatEdge.Color, flatEdge.Width, segments);
            return;
        }

        var place = pose.MountFrame(Mount);
        if (AttachmentPainter.Fill(Material) is { } fill)
        {
            var first = mesh.Count;
            mesh.Fill(Shape, place, fill, segments);
            mesh.ApplyGradient(first, Material, fill, place.YAxis);
        }
        if (!Patches.IsEmpty)
        {
            foreach (var cut in Cuts.GetValue(this, static shape => shape.CutPatches()))
            {
                for (var i = 0; i < cut.Triangles.Length; i += 3)
                {
                    mesh.Triangle(place.TransformPoint(new(cut.Triangles[i], 0)), place.TransformPoint(new(cut.Triangles[i + 1], 0)), place.TransformPoint(new(cut.Triangles[i + 2], 0)), cut.Color, cut.Lift, cut.Lift, cut.Lift);
                }
            }
        }
        if (AttachmentPainter.Edge(Material) is { } edge) mesh.Outline(Shape, place, edge.Color, edge.Width, segments);
    }

    /// <summary>
    /// How many pieces the shape's curve is cut into for a mesh: all <see cref="RoundSegments"/> when the mesh does not say
    /// how big it will be seen, and fewer, staying within a quarter pixel of round, when it will be seen small. A toe a
    /// couple of pixels across does not need the 48 sides a head filling the studio does.
    /// </summary>
    private int SegmentsIn(LayeredMesh mesh) => mesh.PixelsPerUnit > 0 && Shape is Circle2D or Ellipse2D or Capsule2
        ? Math.Min(RoundSegments, Shape.RoundSegmentsFor(System.Numerics.Matrix3x2.CreateScale(mesh.PixelsPerUnit)))
        : RoundSegments;

    /// <summary>One patch cut to the shape, as triangles in the shape's own axes.</summary>
    private readonly record struct PatchCut(Color4b Color, float Lift, Vector2f[] Triangles);

    /// <summary>The cut patches of each piece that has any. Where a patch falls on a shape never changes with the pose, so it is worked out once per piece.</summary>
    private static readonly ConditionalWeakTable<MountedShape, PatchCut[]> Cuts = [];

    private PatchCut[] CutPatches()
    {
        var corners = new Vector2f[Shape.GetOutlineVertCount(RoundSegments)];
        Shape.GetOutlineVerts(corners, RoundSegments);
        var cuts = new PatchCut[Patches.Length];
        for (var i = 0; i < cuts.Length; i++)
        {
            var triangles = new List<Vector2f>();
            void Add(List<Vector2f> cut)
            {
                foreach (var (a, b, c) in MeshTopology.TriangleFan(cut.Count)) triangles.AddRange([cut[a], cut[b], cut[c]]);
            }
            // Cut to each triangle of a polygon, which may be concave, or to the whole of a convex outline.
            if (Shape is SimplePolygon2D concave)
            {
                foreach (var (a, b, c) in MeshTopology.Triangles(concave.Mesh.Indices)) Add(PolygonClipping2D.ClipConvex(Patches[i].Corners, [corners[a], corners[b], corners[c]]));
            }
            else
            {
                Add(PolygonClipping2D.ClipConvex(Patches[i].Corners, corners));
            }
            cuts[i] = new(ColorExtensions.FromHexRgb(Patches[i].Fill), -PaintPatch.Lift * (i + 1), [.. triangles]);
        }
        return cuts;
    }
}

/// <summary>One corner of a <see cref="SkinnedShape"/>: a point in a mount's own axes, at a layer on top of that mount's.</summary>
public readonly record struct SkinCorner(int Mount, Vector2f Point, float Layer = 0);

/// <summary>
/// A flat polygon whose corners ride on different mounts, so it stretches as they move apart: a wing's skin between its
/// shoulder, elbow and tip. <see cref="Outline"/> is the shape as drawn at rest; it decides how the polygon is cut into
/// triangles and where its patches lie. <see cref="Corners"/> holds one entry per corner of that outline.
/// </summary>
public sealed record SkinnedShape(string Name, SimplePolygon2D Outline, ImmutableArray<SkinCorner> Corners, RenderMaterial2D Material, float Layer = 0)
    : Attachment(Name, Material, Layer)
{
    /// <summary>Further colours painted over the fill, under the edge. They stretch with the triangles they lie in.</summary>
    public ImmutableArray<PaintPatch> Patches { get; init; } = [];

    public override Attachment? Renumbered(ImmutableArray<int> joints, ImmutableArray<int> mounts, float scale = 1) => Corners.Any(c => mounts[c.Mount] < 0) ? null : this with
    {
        Outline = Outline.Scale(scale),
        Corners = [.. Corners.Select(c => c with { Mount = mounts[c.Mount], Point = c.Point * scale })],
        Patches = [.. Patches.Select(p => p with { Corners = [.. p.Corners.Select(c => c * scale)] })],
    };

    public override void Paint(LayeredMesh mesh, PosedSkeleton2D pose)
    {
        mesh.Layer = 0;
        var count = Corners.Length;
        Span<Vector2f> points = count <= 128 ? stackalloc Vector2f[count] : new Vector2f[count];
        Span<float> layers = count <= 128 ? stackalloc float[count] : new float[count];
        for (var i = 0; i < count; i++)
        {
            var corner = Corners[i];
            points[i] = pose.Skeleton.Mounts[corner.Mount].World(pose.World).TransformPoint(corner.Point);
            layers[i] = pose.MountLayer(corner.Mount) + corner.Layer + Layer;
        }
        if (AttachmentPainter.Fill(Material) is { } fill)
        {
            if (Material.GradientEndColor is { } bottom)
            {
                var rest = Outline.Vertices;
                var bounds = Rect2f.FromPoints(rest);
                foreach (var index in Outline.Mesh.Indices)
                {
                    var color = LinearGradientShader.SampleY(fill, bottom, rest[index].Y, bounds.Min.Y, bounds.Max.Y);
                    mesh.Vertex(points[index], color, layer: layers[index]);
                }
            }
            else
            {
                foreach (var (a, b, c) in MeshTopology.Triangles(Outline.Mesh.Indices))
                    mesh.Triangle(points[a], points[b], points[c], fill, layers[a], layers[b], layers[c]);
            }
        }
        if (!Patches.IsEmpty)
        {
            Span<Vector2f> placed = stackalloc Vector2f[PatchCut.MostCorners];
            Span<float> placedLayers = stackalloc float[PatchCut.MostCorners];
            foreach (var cut in Cuts.GetValue(this, static shape => shape.CutPatches()))
            {
                // A patch corner keeps its place inside the resting triangle as that triangle stretches.
                var (a, b, c) = (cut.A, cut.B, cut.C);
                for (var k = 0; k < cut.Weights.Length; k++)
                {
                    var weight = cut.Weights[k];
                    placed[k] = points[a] * weight.X + points[b] * weight.Y + points[c] * weight.Z;
                    placedLayers[k] = layers[a] * weight.X + layers[b] * weight.Y + layers[c] * weight.Z - cut.Lift;
                }
                mesh.Polygon(placed[..cut.Weights.Length], placedLayers[..cut.Weights.Length], cut.Color, null, 0);
            }
        }
        if (AttachmentPainter.Edge(Material) is { } edge) mesh.Polygon(points, layers, null, edge.Color, edge.Width);
    }

    /// <summary>
    /// One patch cut to one triangle of the outline: where each corner of the cut lies inside that triangle at rest, as
    /// weights of the triangle's three corners.
    /// </summary>
    private readonly record struct PatchCut(Color4b Color, float Lift, int A, int B, int C, Vector3f[] Weights)
    {
        /// <summary>A convex patch cut to a triangle gains at most one corner per side of the triangle; a patch has far fewer corners than this.</summary>
        public const int MostCorners = 64;
    }

    /// <summary>The cut patches of each piece that has any. Where a patch falls on the resting outline never changes with the pose, so it is worked out once per piece.</summary>
    private static readonly ConditionalWeakTable<SkinnedShape, PatchCut[]> Cuts = [];

    private PatchCut[] CutPatches()
    {
        var rest = Outline.VertexList;
        var cuts = new List<PatchCut>();
        for (var i = 0; i < Patches.Length; i++)
        {
            var color = ColorExtensions.FromHexRgb(Patches[i].Fill);
            var lift = PaintPatch.Lift * (i + 1);
            foreach (var (a, b, c) in MeshTopology.Triangles(Outline.Mesh.Indices))
            {
                var cut = PolygonClipping2D.ClipConvex(Patches[i].Corners, [rest[a], rest[b], rest[c]]);
                Ensure.ThrowIf(cut.Count > PatchCut.MostCorners, "A patch has too many corners.", nameof(Patches));
                var weights = new Vector3f[cut.Count];
                for (var k = 0; k < weights.Length; k++) weights[k] = TriangleMath2D.Barycentric(rest[a], rest[b], rest[c], cut[k]);
                cuts.Add(new(color, lift, a, b, c, weights));
            }
        }
        return [.. cuts];
    }
}

/// <summary>
/// A line through joints, rounded at each joint in between: a limb that bends with its elbow or knee. Its points are the
/// joints themselves, so it needs no mount and always lies in the skeleton's plane. Its layer runs from each joint's to the
/// next, so a leg whose hip and foot sit at different layers passes smoothly between them.
/// </summary>
public sealed record JointPath(string Name, ImmutableArray<int> Joints, RenderMaterial2D Material, float Layer = 0, float Softness = 1, int Sections = 20)
    : Attachment(Name, Material, Layer)
{
    public override Attachment? Renumbered(ImmutableArray<int> joints, ImmutableArray<int> mounts, float scale = 1) =>
        Joints.Any(j => joints[j] < 0) ? null : this with { Joints = [.. Joints.Select(j => joints[j])] };

    /// <summary>Adds the line's points in the skeleton's own space.</summary>
    public void Trace(ReadOnlySpan<RigidTransform2D> world, List<Vector2f> points)
    {
        if (Joints.Length == 2)
        {
            points.Add(world[Joints[0]].Translation);
            points.Add(world[Joints[1]].Translation);
            return;
        }
        var curve = Curve(world);
        foreach (var amount in curve.SampleParameters(Sections)) points.Add(curve.Evaluate(amount));
    }

    private RoundedPolylineCurve2D Curve(ReadOnlySpan<RigidTransform2D> world)
    {
        var corners = new Vector2f[Joints.Length];
        for (var i = 0; i < corners.Length; i++) corners[i] = world[Joints[i]].Translation;
        return RoundedPolylineCurve2D.Create(corners, Softness);
    }

    public override void Paint(LayeredMesh mesh, PosedSkeleton2D pose)
    {
        mesh.Layer = 0;
        var width = Material.StrokeWidth ?? 0;
        // A single segment is just a line.
        if (Joints.Length == 2)
        {
            AttachmentPainter.Segment(mesh, pose.World[Joints[0]].Translation, pose.World[Joints[1]].Translation, Material,
                pose.LayerOf(Joints[0]) + Layer, pose.LayerOf(Joints[1]) + Layer);
            return;
        }
        // Every limb is painted every frame, so its curve is measured on the stack rather than made.
        var count = Joints.Length;
        Span<Vector2f> corners = count <= 128 ? stackalloc Vector2f[count] : new Vector2f[count];
        Span<float> distance = count <= 128 ? stackalloc float[count] : new float[count];
        Span<float> trim = count <= 128 ? stackalloc float[count] : new float[count];
        Span<float> jointLayers = count <= 128 ? stackalloc float[count] : new float[count];
        for (var i = 0; i < count; i++)
        {
            corners[i] = pose.World[Joints[i]].Translation;
            jointLayers[i] = pose.LayerOf(Joints[i]) + Layer;
        }
        var curve = RoundedPolylineCurve2D.Borrow(corners, Softness, distance, trim);
        var capacity = curve.SampleCapacity(Sections);
        Span<float> samples = capacity <= 128 ? stackalloc float[capacity] : new float[capacity];
        var amounts = curve.SampleParameters(Sections, samples);
        Span<Vector2f> points = amounts.Length <= 128 ? stackalloc Vector2f[amounts.Length] : new Vector2f[amounts.Length];
        Span<float> layers = amounts.Length <= 128 ? stackalloc float[amounts.Length] : new float[amounts.Length];
        for (var i = 0; i < amounts.Length; i++)
        {
            (points[i], layers[i]) = curve.EvaluateWithAttribute(jointLayers, amounts[i]);
        }
        // One ribbon through a bending path leaves no seams at the corners.
        if (AttachmentPainter.Edge(Material) is { } edge) mesh.Ribbon(points, layers, edge.Color, width + edge.Width * 2);
        if (AttachmentPainter.Fill(Material) is { } ink && width > 0)
        {
            var first = mesh.Count;
            mesh.Ribbon(points, layers, ink, width);
            mesh.ApplyGradient(first, Material, ink, Vector3f.UnitY);
        }
    }
}

/// <summary>A line of straight segments drawn in a mount's own axes, such as the wrap on a sword's grip.</summary>
public sealed record MountedPath(string Name, int Mount, ImmutableArray<Vector2f> Points, RenderMaterial2D Material, float Layer = 0) : Attachment(Name, Material, Layer)
{
    public override Attachment Mirrored() => this with { Points = [.. Points.Select(Similarity2D.FlipX.TransformPoint)] };

    public override Attachment? Renumbered(ImmutableArray<int> joints, ImmutableArray<int> mounts, float scale = 1) =>
        mounts[Mount] < 0 ? null : this with { Mount = mounts[Mount], Points = [.. Points.Select(p => p * scale)] };

    public override void Paint(LayeredMesh mesh, PosedSkeleton2D pose)
    {
        if (Points.Length < 2) return;
        mesh.Layer = pose.MountLayer(Mount) + Layer;
        if (pose.IsMountPlanar(Mount))
        {
            var flat = pose.MountFrame2D(Mount);
            Span<Vector2f> flatPlaced = Points.Length <= 64 ? stackalloc Vector2f[64] : new Vector2f[Points.Length];
            for (var i = 0; i < Points.Length; i++) flatPlaced[i] = flat.TransformPoint(Points[i]);
            AttachmentPainter.Stroke(mesh, flatPlaced[..Points.Length], Material, flat.YAxis);
            return;
        }
        var place = pose.MountFrame(Mount);
        Span<Vector3f> placed = Points.Length <= 64 ? stackalloc Vector3f[64] : new Vector3f[Points.Length];
        for (var i = 0; i < Points.Length; i++) placed[i] = place.TransformPoint(new(Points[i], 0));
        AttachmentPainter.Stroke(mesh, placed[..Points.Length], Material, place.YAxis);
    }
}

/// <summary>
/// A solid drawn in a mount's own axes: the one kind of piece with real depth. Its faces are shaded by a fixed light and its
/// silhouette is edged, so a blade or a boot reads as a thing with thickness. X and Y lie in the mount's plane; Z is toward
/// or away from the viewer.
/// </summary>
public sealed record MountedSolid(string Name, int Mount, IndexedMesh3D Solid, RenderMaterial2D Material, float Layer = 0) : Attachment(Name, Material, Layer)
{
    /// <summary>A solid made by pushing a flat 2D outline out to a thickness.</summary>
    public static MountedSolid Extruded(string name, int mount, ReadOnlySpan<Vector2f> outline, float thickness, RenderMaterial2D material, float layer = 0) =>
        new(name, mount, MeshGenerators3D.Extrude(outline, thickness), material, layer);

    /// <summary>A solid made by pushing a flat outline out to a thickness.</summary>
    public static MountedSolid Extruded(string name, int mount, IEnumerable<Vector3f> outline, float thickness, RenderMaterial2D material, float layer = 0) =>
        new(name, mount, MeshGenerators3D.Extrude(MeshGenerators3D.CounterClockwise(outline), thickness), material, layer);

    public override Attachment? Renumbered(ImmutableArray<int> joints, ImmutableArray<int> mounts, float scale = 1) =>
        mounts[Mount] < 0 ? null : this with { Mount = mounts[Mount], Solid = scale == 1 ? Solid : IndexedMesh3D.Create(Solid.Vertices.Select(v => v * scale), Solid.Triangles) };

    /// <summary>Flipping a solid turns every face inside out, so each triangle is wound the other way to face outward again.</summary>
    public override Attachment Mirrored()
    {
        var indices = Solid.Triangles.ToArray();
        for (var i = 0; i + 2 < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        return this with { Solid = IndexedMesh3D.Create(Solid.Vertices.Select(v => new Vector3f(-v.X, v.Y, v.Z)), indices) };
    }

    public override void Paint(LayeredMesh mesh, PosedSkeleton2D pose)
    {
        mesh.Layer = pose.MountLayer(Mount) + Layer;
        var edge = AttachmentPainter.Edge(Material);
        mesh.Solid(Solid, pose.MountFrame(Mount), AttachmentPainter.Fill(Material), edge?.Color, edge?.Width ?? 0, DirectionalLight3D.Props,
            gradientEnd: Material.GradientEndColor);
    }
}
