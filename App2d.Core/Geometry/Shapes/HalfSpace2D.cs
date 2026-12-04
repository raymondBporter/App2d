using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Shapes;

/// <summary>
/// The solid side of an infinite line: every point with dot(point, <see cref="Normal"/>) &lt;= <see cref="Offset"/>.
/// The normal points toward free space. Area and diameter are infinite; axis-aligned bounds retain the boundary edge.
/// </summary>
public readonly partial record struct HalfSpace2D : IShape2D, ISimilarityTransformable2D<HalfSpace2D>
{
    public GeometryKind Kind => GeometryKind.HalfSpace;

    public HalfSpace2D Transform(Similarity2D pose)
    {
        pose.Validate();
        var (normal, offset) = ShapeTransforms2D.HalfSpace(this, pose);
        return Builder.Create(normal, offset);
    }

    IShape2D IShape2D.Transform(Similarity2D pose) => Transform(pose);

    /// <summary>Creates a half-space from normalized data. Builder.Create normalizes and validates input.</summary>
    /// <param name="outwardNormal">The unit normal pointing toward free space.</param>
    /// <param name="offset">The finite signed boundary offset along <paramref name="outwardNormal"/>.</param>
    public HalfSpace2D(Vector2f outwardNormal, float offset)
    {
        Normal = outwardNormal;
        Offset = offset;
    }

    /// <summary>The unit normal pointing toward free space.</summary>
    public Vector2f Normal { get; init; }

    /// <summary>The signed boundary offset along <see cref="Normal"/>.</summary>
    public float Offset { get; init; }

    /// <inheritdoc/>
    public float Area => float.PositiveInfinity;

    /// <inheritdoc/>
    public float Diameter => float.PositiveInfinity;

    /// <inheritdoc/>
    public bool ContainsPoint(Vector2f localPoint) => Containment2D.HalfSpace(localPoint, Normal, Offset);

}
