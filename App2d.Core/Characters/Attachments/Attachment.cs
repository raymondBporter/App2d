using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Collections.Immutable;

namespace App2d.Core.Characters.Attachments;

/// <summary>
/// One drawn piece of a character: how it looks, and one number for its place in the drawing order. That number is an
/// offset from the layer of the joint or mount the piece is on, so a piece on the left arm is drawn with the left arm
/// wherever a clip puts it; smaller is nearer the viewer. A character is a skeleton and a list of these. The pose stays 2D
/// and provides the joint and mount transforms for these pieces.
/// </summary>
public abstract record Attachment(string Name, RenderMaterial2D Material, float Layer)
{
    /// <summary>
    /// This piece flipped left to right in its mount's own axes, for the other side of a pair: the right glove from the left.
    /// A piece drawn through joints has no side and returns itself.
    /// </summary>
    public virtual Attachment Mirrored() => this;

    /// <summary>
    /// This piece for a skeleton that numbers its joints and mounts differently, as a <see cref="SkeletonGraft2D"/> does, at a
    /// size; null when a joint or mount it is drawn on is gone there. A line's width is kept at any size.
    /// </summary>
    public abstract Attachment? Renumbered(SkeletonMap2D map, float scale = 1);

    /// <summary>Every piece that still has somewhere to be drawn, renumbered.</summary>
    public static ImmutableArray<Attachment> Renumbered(ImmutableArray<Attachment> pieces, SkeletonMap2D map, float scale = 1) =>
        [.. pieces.Select(p => p.Renumbered(map, scale)).OfType<Attachment>()];
}

/// <summary>
/// A shape drawn in a mount's own axes, filled and edged. At zero <see cref="Thickness"/> it stays flat; with a positive
/// thickness it extrudes into a shaded 3D solid without leaving 2D shape authoring.
/// </summary>
public sealed record MountedShape(string Name, MountId Mount, Shape2D Shape, RenderMaterial2D Material, float Layer = 0) : Attachment(Name, Material, Layer)
{
    /// <summary>How many straight pieces a round shape's outline is cut into.</summary>
    public const int RoundSegments = ShapePainter2D.RoundSegments;

    private IndexedMesh3D? _extrudedSolid;

    /// <summary>Optional effects authored in the flat shape's local coordinates.</summary>
    public ImmutableArray<RenderEffect2D> Effects { get; init; } = [];

    /// <summary>Extrusion depth along the mount's Z axis; zero keeps the shape flat.</summary>
    public float Thickness { get; init; }

    /// <summary>The cached 3D solid when <see cref="Thickness"/> is positive, or null for a flat shape.</summary>
    public IndexedMesh3D? ExtrudedSolid
    {
        get => Thickness > 0 ? _extrudedSolid ??= MeshGenerators3D.Extrude(Shape, Thickness) : null;
        internal init => _extrudedSolid = value;
    }

    public override Attachment? Renumbered(SkeletonMap2D map, float scale = 1)
    {
        if (map[Mount] == MountId.None) return null;
        var piece = this with { Mount = map[Mount] };
        if (scale == 1) return piece;
        return piece.Transformed(Similarity2D.FromScale(scale));
    }

    public override Attachment Mirrored() => Transformed(Similarity2D.FlipX);

    private MountedShape Transformed(Similarity2D transform) => new(Name, Mount, Shape.Transform(transform), Material, Layer)
    {
        Thickness = Thickness * transform.Scale,
        Effects = Effects.IsDefaultOrEmpty ? [] : [.. Effects.Select(effect => effect.Transformed(transform))]
    };

    /// <summary>Adds the shape's outline in the skeleton's own space, for a mount that lies flat.</summary>
    public void Trace(Skeleton2D skeleton, ReadOnlySpan<RigidTransform2D> world, List<Vector2f> points)
    {
        var place = skeleton.Mounts[(int)Mount].World(world).ToFrame();
        var count = Shape.GetOutlineVertCount(RoundSegments);
        Span<Vector2f> buffer = count <= 64 ? stackalloc Vector2f[count] : new Vector2f[count];
        foreach (var vertex in Shape.GetOutlineVerts(buffer, RoundSegments)) points.Add(place.TransformPoint(vertex));
    }
}

/// <summary>One corner of a <see cref="SkinnedShape"/>: a point in a mount's own axes, at a layer on top of that mount's.</summary>
public readonly record struct SkinCorner(MountId Mount, Vector2f Point, float Layer = 0);

/// <summary>
/// A flat polygon whose corners ride on different mounts, so it stretches as they move apart: a wing's skin between its
/// shoulder, elbow and tip. <see cref="Outline"/> is the shape as drawn at rest; it decides how the polygon is cut into
/// triangles and where its patches lie. <see cref="Corners"/> holds one entry per corner of that outline.
/// </summary>
public sealed record SkinnedShape(string Name, SimplePolygon2D Outline, ImmutableArray<SkinCorner> Corners, RenderMaterial2D Material, float Layer = 0)
    : Attachment(Name, Material, Layer)
{
    /// <summary>Markings follow the rest outline. Vertex effects act on the posed corners in character-local XY.</summary>
    public ImmutableArray<RenderEffect2D> Effects { get; init; } = [];

    public override Attachment? Renumbered(SkeletonMap2D map, float scale = 1)
    {
        if (Corners.Any(c => map[c.Mount] == MountId.None)) return null;
        var effects = Effects;
        if (scale != 1 && !effects.IsDefaultOrEmpty)
        {
            var transform = Similarity2D.FromScale(scale);
            effects = [.. effects.Select(effect => effect.Transformed(transform))];
        }
        return this with
        {
            Outline = scale == 1 ? Outline : Outline.Scale(scale),
            Corners = [.. Corners.Select(c => c with { Mount = map[c.Mount], Point = c.Point * scale })],
            Effects = effects
        };
    }
}

/// <summary>
/// A line through joints, rounded at each joint in between: a limb that bends with its elbow or knee. Its points are the
/// joints themselves, so it needs no mount and always lies in the skeleton's plane. Its layer runs from each joint's to the
/// next, so a leg whose hip and foot sit at different layers passes smoothly between them.
/// </summary>
public sealed record JointPath(string Name, ImmutableArray<JointId> Joints, RenderMaterial2D Material, float Layer = 0, float Softness = 1, int Sections = 20)
    : Attachment(Name, Material, Layer)
{
    public override Attachment? Renumbered(SkeletonMap2D map, float scale = 1) =>
        Joints.Any(j => map[j] == JointId.None) ? null : this with { Joints = [.. Joints.Select(j => map[j])] };

    /// <summary>Adds the line's points in the skeleton's own space.</summary>
    public void Trace(ReadOnlySpan<RigidTransform2D> world, List<Vector2f> points)
    {
        if (Joints.Length == 2)
        {
            points.Add(world[(int)Joints[0]].Translation);
            points.Add(world[(int)Joints[1]].Translation);
            return;
        }
        var curve = Curve(world);
        foreach (var amount in curve.SampleParameters(Sections)) points.Add(curve.Evaluate(amount));
    }

    private RoundedPolylineCurve2D Curve(ReadOnlySpan<RigidTransform2D> world)
    {
        var corners = new Vector2f[Joints.Length];
        for (var i = 0; i < corners.Length; i++) corners[i] = world[(int)Joints[i]].Translation;
        return RoundedPolylineCurve2D.Create(corners, Softness);
    }
}

/// <summary>A line of straight segments drawn in a mount's own axes, such as the wrap on a sword's grip.</summary>
public sealed record MountedPath(string Name, MountId Mount, ImmutableArray<Vector2f> Points, RenderMaterial2D Material, float Layer = 0) : Attachment(Name, Material, Layer)
{
    public override Attachment Mirrored() => this with { Points = [.. Points.Select(Similarity2D.FlipX.TransformPoint)] };

    public override Attachment? Renumbered(SkeletonMap2D map, float scale = 1) =>
        map[Mount] == MountId.None ? null : this with { Mount = map[Mount], Points = [.. Points.Select(p => p * scale)] };
}

/// <summary>
/// A solid drawn in a mount's own axes: the one kind of piece with real depth. Its faces are shaded by a fixed light and its
/// silhouette is edged, so a blade or a boot reads as a thing with thickness. X and Y lie in the mount's plane; Z is toward
/// or away from the viewer.
/// </summary>
public sealed record MountedSolid(string Name, MountId Mount, IndexedMesh3D Solid, RenderMaterial2D Material, float Layer = 0) : Attachment(Name, Material, Layer)
{
    /// <summary>A solid made by pushing a flat 2D outline out to a thickness.</summary>
    public static MountedSolid Extruded(string name, MountId mount, ReadOnlySpan<Vector2f> outline, float thickness, RenderMaterial2D material, float layer = 0) =>
        new(name, mount, MeshGenerators3D.Extrude(outline, thickness), material, layer);

    /// <summary>A solid made by pushing a flat outline out to a thickness.</summary>
    public static MountedSolid Extruded(string name, MountId mount, IEnumerable<Vector3f> outline, float thickness, RenderMaterial2D material, float layer = 0) =>
        new(name, mount, MeshGenerators3D.Extrude(MeshGenerators3D.CounterClockwise(outline), thickness), material, layer);

    public override Attachment? Renumbered(SkeletonMap2D map, float scale = 1) =>
        map[Mount] == MountId.None ? null : this with { Mount = map[Mount], Solid = scale == 1 ? Solid : IndexedMesh3D.Create(Solid.Vertices.Select(v => v * scale), Solid.Triangles) };

    /// <summary>Flipping a solid turns every face inside out, so each triangle is wound the other way to face outward again.</summary>
    public override Attachment Mirrored()
    {
        var indices = Solid.Triangles.ToArray();
        for (var i = 0; i + 2 < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        return this with { Solid = IndexedMesh3D.Create(Solid.Vertices.Select(v => new Vector3f(-v.X, v.Y, v.Z)), indices) };
    }
}
