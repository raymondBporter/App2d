using App2d.Core.Geometry.Containment;
using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A filled capsule in local space: every point within <see cref="Radius"/> of the spine segment.</summary>
public readonly partial record struct Capsule2 : IConvexShape2D, ISimilarityTransformable2D<Capsule2>
{
    public GeometryKind Kind => GeometryKind.Capsule;

    public Capsule2 Transform(Similarity2D pose)
    {
        pose.Validate();
        var (start, end, radius) = ShapeTransforms2D.Capsule(this, pose);
        return Builder.Create(start, end, radius);
    }

    IConvexShape2D IConvexShape2D.Transform(Similarity2D pose) => Transform(pose);

    /// <summary>Creates a capsule.</summary>
    /// <param name="start">The finite spine start; may equal <paramref name="end"/> for a circle.</param>
    /// <param name="end">The finite spine end.</param>
    /// <param name="radius">The finite, positive radius.</param>
    public Capsule2(Vector2f start, Vector2f end, float radius)
    {
        Start = start;
        End = end;
        Radius = radius;
    }

    /// <summary>The spine start.</summary>
    public Vector2f Start { get; init; }

    /// <summary>The spine end.</summary>
    public Vector2f End { get; init; }

    /// <summary>The center of the capsule's spine, in either endpoint order.</summary>
    public Vector2f Center => Rect2f.FromPoints(Start, End).Center;

    /// <summary>The radius around the spine.</summary>
    public float Radius { get; init; }

    /// <inheritdoc/>
    public float Area => Area2D.Capsule(Start, End, Radius);

    /// <inheritdoc/>
    public float Diameter => Diameter2D.Capsule(Start, End, Radius);

    /// <inheritdoc/>
    public bool ContainsPoint(Vector2f localPoint) => Containment2D.Capsule(localPoint, Start, End, Radius);

    /// <inheritdoc/>
    public Vector2f GetSupportPoint(Vector2f localDirection) => SupportPoint2D.Capsule(localDirection, Start, End, Radius);
}
