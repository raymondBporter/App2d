using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Construction;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Core.Characters.Attachments;

/// <summary>
/// Additional or multi-role functional collider on a <see cref="CharacterPart"/>. When <see cref="Piece"/> names one of the
/// part's pieces, it reuses that piece's exact <see cref="PartPiece.CollisionShape"/>; when both <see cref="Piece"/> and
/// <see cref="Shape"/> are omitted, it uses the part's local geometry bounds.
/// </summary>
public readonly record struct PartCollider(string Name, ColliderUse Use, Shape2D? Shape = null, Vector2f Offset = default, string? Piece = null) : IValidatable
{
    public static PartCollider FromPiece(string name, ColliderUse use, string piece, Vector2f offset = default) =>
        new(name, use, Offset: offset, Piece: piece);
    public static PartCollider ImplicitBounds(string name, ColliderUse use, Vector2f offset = default) => new(name, use, null, offset);

    public void Validate()
    {
        Ensure.ThrowIfNullOrWhiteSpace(Name);
        Ensure.ThrowIf(!Enum.IsDefined(Use), "Unknown collider use.", nameof(Use));
        Shape?.Validate();
        Ensure.Finite(Offset);
        if (Piece is not null) Ensure.ThrowIfNullOrWhiteSpace(Piece);
    }
}

/// <summary>A resolved mount-local collision shape and offset ready to bind onto a skeleton mount.</summary>
public readonly record struct ResolvedPartCollider(string Name, ColliderUse Use, Shape2D Shape, Vector2f Offset);

/// <summary>
/// One mount-independent piece of a <see cref="CharacterPart"/>, authored in the mount's local axes. Tagging
/// <see cref="Collider"/> reuses the piece's own geometry directly for attack, guard, hurt, or trigger collision without
/// duplicating shapes.
/// </summary>
public abstract record PartPiece(string Name, RenderMaterial2D Material, float Layer) : IValidatable
{
    /// <summary>When set, this visual piece also acts as a collider of the given role using its own geometry.</summary>
    public ColliderUse? Collider { get; init; }

    public abstract Attachment Bind(int mount, float layerOffset = 0);
    public abstract Rect2f LocalBounds();
    public abstract Shape2D CollisionShape();

    public virtual void Validate()
    {
        Ensure.ThrowIfNullOrWhiteSpace(Name);
        Ensure.ThrowIfNull(Material);
        Material.Validate();
        Ensure.Finite(Layer);
        if (Collider is { } use) Ensure.ThrowIf(!Enum.IsDefined(use), "Unknown collider use.", nameof(Collider));
    }
}

/// <summary>A 2D shape piece in mount-local axes, optionally extruded by <see cref="Thickness"/> into a 3D solid.</summary>
public sealed record PartShape(string Name, Shape2D Shape, RenderMaterial2D Material, float Layer = 0) : PartPiece(Name, Material, Layer)
{
    private IndexedMesh3D? _extruded;
    private Shape2D? _collisionShape;

    public float Thickness { get; init; }
    public ImmutableArray<PaintPatch> Patches { get; init; } = [];

    /// <summary>The shared extruded mesh when <see cref="Thickness"/> is positive, or null when flat.</summary>
    public IndexedMesh3D? ExtrudedSolid => Thickness > 0 ? _extruded ??= MeshGenerators3D.Extrude(Shape, Thickness) : null;

    public override Attachment Bind(int mount, float layerOffset = 0) =>
        new MountedShape(Name, mount, Shape, Material, Layer + layerOffset)
        {
            Thickness = Thickness,
            Patches = Patches,
            ExtrudedSolid = ExtrudedSolid
        };

    public override Rect2f LocalBounds() => ShapeBounds2D.Calculate(Shape);

    /// <summary>Reuses convex shapes directly and decomposes concave polygons into their exact triangle mesh.</summary>
    public override Shape2D CollisionShape() => _collisionShape ??= Shape switch
    {
        ConvexShape2D or CompositeShape2D => Shape,
        SimplePolygon2D { Mesh.TriangleCount: 1 } single => SingleTriangle(single.Mesh),
        SimplePolygon2D polygon => polygon.Mesh.ToCompositeShape(),
        _ => BoundsRectangle(LocalBounds())
    };

    private static Triangle2D SingleTriangle(TriangleMesh2D mesh)
    {
        var (a, b, c) = mesh.TriangleAt(0);
        return Triangle2D.Create(a, b, c);
    }

    internal static Rectangle2D BoundsRectangle(Rect2f bounds) =>
        Rectangle2D.FromSize(MathF.Max(bounds.Size.X, .05f), MathF.Max(bounds.Size.Y, .05f), (bounds.Min + bounds.Max) * .5f);

    public override void Validate()
    {
        base.Validate();
        Ensure.ThrowIfNull(Shape);
        Shape.Validate();
        Ensure.NonNegative(Thickness, nameof(Thickness));
        foreach (var patch in Patches) ColorExtensions.FromHexRgb(patch.Fill);
    }
}

/// <summary>A stroked path of straight segments in mount-local axes.</summary>
public sealed record PartPath(string Name, ImmutableArray<Vector2f> Points, RenderMaterial2D Material, float Layer = 0) : PartPiece(Name, Material, Layer)
{
    public override Attachment Bind(int mount, float layerOffset = 0) =>
        new MountedPath(Name, mount, Points, Material, Layer + layerOffset);

    public override Rect2f LocalBounds()
    {
        var min = Points[0];
        var max = Points[0];
        for (var i = 1; i < Points.Length; i++)
        {
            min = Vector2f.Min(min, Points[i]);
            max = Vector2f.Max(max, Points[i]);
        }
        var half = (Material.StrokeWidth ?? 0f) * .5f;
        return Rect2f.Create(min - new Vector2f(half), max + new Vector2f(half));
    }

    public override Shape2D CollisionShape()
    {
        var radius = MathF.Max((Material.StrokeWidth ?? .02f) * .5f, .01f);
        if (Points.Length == 2) return Capsule2.Create(Points[0], Points[1], radius);
        return CompositeShape2D.Create(Enumerable.Range(0, Points.Length - 1)
            .Select(i => (ConvexShape2D)Capsule2.Create(Points[i], Points[i + 1], radius)));
    }

    public override void Validate()
    {
        base.Validate();
        Ensure.ThrowIf(Points.IsDefault || Points.Length < 2, $"Part path '{Name}' needs at least two points.");
    }
}

/// <summary>A bespoke 3D solid piece in mount-local axes for shapes that are not simple 2D extrusions.</summary>
public sealed record PartSolid(string Name, IndexedMesh3D Solid, RenderMaterial2D Material, float Layer = 0) : PartPiece(Name, Material, Layer)
{
    /// <summary>Optional exact 2D silhouette for collision (such as a spearhead's <see cref="Triangle2D"/>).</summary>
    public Shape2D? Silhouette { get; init; }

    public override Attachment Bind(int mount, float layerOffset = 0) =>
        new MountedSolid(Name, mount, Solid, Material, Layer + layerOffset);

    public override Rect2f LocalBounds()
    {
        var first = Solid.Vertices[0].XY;
        var min = first;
        var max = first;
        for (var i = 1; i < Solid.Vertices.Count; i++)
        {
            var xy = Solid.Vertices[i].XY;
            min = Vector2f.Min(min, xy);
            max = Vector2f.Max(max, xy);
        }
        return Rect2f.Create(min, max);
    }

    public override Shape2D CollisionShape() => Silhouette ?? PartShape.BoundsRectangle(LocalBounds());

    public override void Validate()
    {
        base.Validate();
        Ensure.ThrowIfNull(Solid);
        Solid.Validate();
        Silhouette?.Validate();
    }
}

/// <summary>
/// A reusable prop or wardrobe asset in mount-local coordinates, independent of any skeleton mount index. Characters and
/// inventory screens bind its visual pieces and geometry-derived colliders to whichever mount holds or wears it.
/// </summary>
public sealed record CharacterPart(string Name, ImmutableArray<PartPiece> Pieces) : IValidatable
{
    private Rect2f? _bounds;

    /// <summary>Optional weapon reach tip in mount-local coordinates.</summary>
    public Vector2f? Tip { get; init; }
    /// <summary>Optional projectile launch point in mount-local coordinates.</summary>
    public Vector2f? Muzzle { get; init; }
    /// <summary>Additional or secondary-role colliders (beyond pieces tagged directly with <see cref="PartPiece.Collider"/>).</summary>
    public ImmutableArray<PartCollider> Colliders { get; init; } = [];

    /// <summary>Mount-local bounding box enclosing all pieces of this part.</summary>
    public Rect2f Bounds()
    {
        if (_bounds is { } cached) return cached;
        var first = Pieces[0].LocalBounds();
        var (min, max) = (first.Min, first.Max);
        for (var i = 1; i < Pieces.Length; i++)
        {
            var next = Pieces[i].LocalBounds();
            min = Vector2f.Min(min, next.Min);
            max = Vector2f.Max(max, next.Max);
        }
        _bounds = Rect2f.Create(min, max);
        return _bounds.Value;
    }

    /// <summary>Explicit <see cref="Tip"/> when given, otherwise the forward-most (+X) point of the part's geometry bounds.</summary>
    public Vector2f EffectiveTip
    {
        get
        {
            if (Tip is { } tip) return tip;
            var b = Bounds();
            return new(b.Max.X, (b.Min.Y + b.Max.Y) * .5f);
        }
    }

    /// <summary>Every functional collider on this part: pieces tagged with <see cref="PartPiece.Collider"/> followed by <see cref="Colliders"/>.</summary>
    public ImmutableArray<ResolvedPartCollider> EffectiveColliders()
    {
        var builder = ImmutableArray.CreateBuilder<ResolvedPartCollider>();
        foreach (var piece in Pieces)
        {
            if (piece.Collider is { } use)
            {
                builder.Add(new(piece.Name, use, piece.CollisionShape(), Vector2f.Zero));
            }
        }
        foreach (var entry in Colliders)
        {
            var (shape, offset) = ResolveCollider(entry);
            builder.Add(new(entry.Name, entry.Use, shape, offset));
        }
        return builder.ToImmutable();
    }

    public (Shape2D Shape, Vector2f Offset) ResolveCollider(PartCollider collider)
    {
        if (collider.Piece is { } pieceName)
        {
            var piece = Pieces.FirstOrDefault(p => string.Equals(p.Name, pieceName, StringComparison.Ordinal))
                ?? throw new InvalidDataException($"Part '{Name}' has no piece '{pieceName}' for collider '{collider.Name}'.");
            return (piece.CollisionShape(), collider.Offset);
        }
        if (collider.Shape is { } explicitShape) return (explicitShape, collider.Offset);
        var b = Bounds();
        var center = (b.Min + b.Max) * .5f;
        return (Rectangle2D.FromSize(MathF.Max(b.Size.X, .05f), MathF.Max(b.Size.Y, .05f)), center + collider.Offset);
    }

    public ImmutableArray<Attachment> Bind(int mount, float layerOffset = 0, bool mirror = false)
    {
        Ensure.NonNegative(mount);
        var bound = ImmutableArray.CreateBuilder<Attachment>(Pieces.Length);
        foreach (var piece in Pieces)
        {
            var attachment = piece.Bind(mount, layerOffset);
            bound.Add(mirror ? attachment.Mirrored() : attachment);
        }
        return bound.MoveToImmutable();
    }

    public Worn Wear(int mount, string? slot = null, float layerOffset = 0, bool mirror = false) =>
        new(slot ?? Name, mount, Bind(mount, layerOffset, mirror), Muzzle);

    public ImmutableArray<Attachment> Bind(Skeleton2D skeleton, string mountName, float layerOffset = 0, bool mirror = false)
    {
        Ensure.ThrowIfNull(skeleton);
        return Bind(skeleton.MountIndex(mountName), layerOffset, mirror);
    }

    public Worn Wear(Skeleton2D skeleton, string mountName, string? slot = null, float layerOffset = 0, bool mirror = false)
    {
        Ensure.ThrowIfNull(skeleton);
        return Wear(skeleton.MountIndex(mountName), slot, layerOffset, mirror);
    }

    public void Validate()
    {
        Ensure.ThrowIfNullOrWhiteSpace(Name);
        Ensure.ThrowIf(Pieces.IsDefaultOrEmpty, $"Character part '{Name}' needs at least one piece.");
        foreach (var piece in Pieces)
        {
            Ensure.ThrowIfNull(piece);
            piece.Validate();
        }
        foreach (var collider in Colliders)
        {
            collider.Validate();
            _ = ResolveCollider(collider);
        }
        if (Tip is { } tip) Ensure.Finite(tip);
        if (Muzzle is { } muzzle) Ensure.Finite(muzzle);
    }
}
