using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Objects;

/// <summary>Traversal policy applied by the hosting game; not part of the mathematical shape.</summary>
public sealed record ObjectSurface2D
{
    /// <summary>Optional gameplay surface material key (such as "stone", "wood", or "ice").</summary>
    public string? MaterialKey { get; init; }
    [JsonIgnore]
    public SurfaceMaterial? Material { get; internal init; }
    /// <summary>Outward normal of the blocking face in object-local coordinates.</summary>
    public Vector2f? OneWayNormal { get; init; }
    public float OneWaySlop { get; init; } = 2f;

    public void Validate()
    {
        if (MaterialKey is not null && string.IsNullOrWhiteSpace(MaterialKey))
            throw new InvalidDataException("A surface material key cannot be empty.");
        Ensure.NonNegative(OneWaySlop);
        if (OneWayNormal is { } normal)
        {
            Ensure.Finite(normal);
            Ensure.Positive(normal.Length(), nameof(OneWayNormal));
        }
    }
}

/// <summary>Independent placement identity and world pose. The asset's shapes and motion use its local axes.</summary>
public sealed record ObjectPlacement2D(string Id, ObjectAsset2D Asset, Vector2f Position)
{
    /// <summary>Counter-clockwise orientation in radians.</summary>
    public float Rotation { get; init; }

    [JsonIgnore]
    public Similarity2D Pose => Similarity2D.FromRotation(Rotation).WithTranslation(Position);

    public void Validate()
    {
        Ensure.ThrowIfNullOrWhiteSpace(Id);
        Ensure.ThrowIfNull(Asset);
        Ensure.Finite(Position);
        Ensure.Finite(Rotation);
        Asset.Validate();
    }
}
