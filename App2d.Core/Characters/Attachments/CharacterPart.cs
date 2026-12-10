using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Core.Characters.Attachments;

/// <summary>
/// One mount-independent piece of a <see cref="CharacterPart"/>, authored in the mount's local axes. Binding supplies the
/// target mount index so the same part definition can dress either hand, a holster, or an inventory icon.
/// </summary>
public abstract record PartPiece(string Name, RenderMaterial2D Material, float Layer) : IValidatable
{
    public abstract Attachment Bind(int mount, float layerOffset = 0);

    public virtual void Validate()
    {
        Ensure.ThrowIfNullOrWhiteSpace(Name);
        Ensure.ThrowIfNull(Material);
        Material.Validate();
        Ensure.Finite(Layer);
    }
}

/// <summary>A 2D shape piece in mount-local axes, optionally extruded by <see cref="Thickness"/> into a 3D solid.</summary>
public sealed record PartShape(string Name, Shape2D Shape, RenderMaterial2D Material, float Layer = 0) : PartPiece(Name, Material, Layer)
{
    private IndexedMesh3D? _extruded;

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

    public override void Validate()
    {
        base.Validate();
        Ensure.ThrowIf(Points.IsDefault || Points.Length < 2, $"Part path '{Name}' needs at least two points.");
    }
}

/// <summary>A bespoke 3D solid piece in mount-local axes for shapes that are not simple 2D extrusions.</summary>
public sealed record PartSolid(string Name, IndexedMesh3D Solid, RenderMaterial2D Material, float Layer = 0) : PartPiece(Name, Material, Layer)
{
    public override Attachment Bind(int mount, float layerOffset = 0) =>
        new MountedSolid(Name, mount, Solid, Material, Layer + layerOffset);

    public override void Validate()
    {
        base.Validate();
        Ensure.ThrowIfNull(Solid);
        Solid.Validate();
    }
}

/// <summary>
/// A reusable prop or wardrobe asset in mount-local coordinates, independent of any skeleton mount index. Characters and
/// inventory screens bind it to whichever mount holds or wears it.
/// </summary>
public sealed record CharacterPart(string Name, ImmutableArray<PartPiece> Pieces) : IValidatable
{
    /// <summary>Optional weapon reach tip in mount-local coordinates.</summary>
    public Vector2f? Tip { get; init; }
    /// <summary>Optional projectile launch point in mount-local coordinates.</summary>
    public Vector2f? Muzzle { get; init; }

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

    public void Validate()
    {
        Ensure.ThrowIfNullOrWhiteSpace(Name);
        Ensure.ThrowIf(Pieces.IsDefaultOrEmpty, $"Character part '{Name}' needs at least one piece.");
        foreach (var piece in Pieces)
        {
            Ensure.ThrowIfNull(piece);
            piece.Validate();
        }
        if (Tip is { } tip) Ensure.Finite(tip);
        if (Muzzle is { } muzzle) Ensure.Finite(muzzle);
    }
}
