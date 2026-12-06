using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Shapes;

/// <summary>
/// The solid side of an infinite line: every point with dot(point, <see cref="Normal"/>) &lt;= <see cref="Offset"/>.
/// The normal points toward free space. Area and diameter are infinite; axis-aligned bounds retain the boundary edge.
/// </summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public sealed record HalfSpace2D : Shape2D, ISimilarityTransformable2D<HalfSpace2D>
{
    public override GeometryKind Kind => GeometryKind.HalfSpace;

    public HalfSpace2D() { }

    /// <summary>Creates a half-space from normalized data. <see cref="Create"/> normalizes and validates input.</summary>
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

    public override void Validate()
    {
        Ensure.NonZero(Normal, "outwardNormal");
        Ensure.Finite(Offset, "offset");
        Ensure.LessThanOrEqual(Math.Abs(Normal.ToVector2d().Length() - 1), 1e-6, "outwardNormal");
    }

    public static HalfSpace2D Create(Vector2f outwardNormal, float offset)
    {
        Ensure.NonZero(outwardNormal);
        Ensure.Finite(offset);
        var wide = outwardNormal.ToVector2d();
        var length = wide.Length();
        return new HalfSpace2D((wide / length).ToVector2f(), (float)(offset / length)).Validated();
    }

    public static HalfSpace2D FromPoint(Vector2f pointOnBoundary, Vector2f outwardNormal)
    {
        Ensure.Finite(pointOnBoundary);
        Ensure.NonZero(outwardNormal);
        var wide = outwardNormal.ToVector2d();
        var normal = (wide / wide.Length()).ToVector2f();
        return Create(normal, (float)pointOnBoundary.ToVector2d().Dot(normal.ToVector2d()));
    }

    public override HalfSpace2D Transform(Similarity2D pose)
    {
        pose.Validate();
        var (normal, offset) = ShapeTransforms2D.HalfSpace(this, pose);
        return Create(normal, offset);
    }

    /// <inheritdoc/>
    public override float Area => float.PositiveInfinity;

    /// <inheritdoc/>
    public override float Diameter => float.PositiveInfinity;

    /// <inheritdoc/>
    public override bool ContainsPoint(Vector2f localPoint) => Containment2D.HalfSpace(localPoint, Normal, Offset);
}
