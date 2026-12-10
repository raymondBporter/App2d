using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Primitives;

/// <summary>
/// An origin and a unit direction, extending forward without limit. Distances are in input units.
/// Construct via <see cref="Create"/> or <see cref="FromDirection"/>: the default value has no direction and is rejected by every query.
/// </summary>
public readonly record struct Ray2D : IGeometry2D, IValidatable, ITransformable2D<Ray2D>
{
    [JsonConstructor]
    public Ray2D(Vector2f origin, Vector2f direction)
    {
        Origin = origin;
        Direction = direction;
    }

    /// <summary>The start of the ray.</summary>
    public Vector2f Origin { get; }

    /// <summary>The unit direction as a vector.</summary>
    public Vector2f Direction { get; }

    /// <summary>The validated unit direction.</summary>
    [JsonIgnore]
    public Direction2D UnitDirection => IsValid ? Direction2D.FromUnitUnchecked(Direction) : default;

    /// <summary>False for the default value or unnormalized direction.</summary>
    [JsonIgnore]
    public bool IsValid => Origin.IsFinite() && Direction.IsFinite() && Direction != Vector2f.Zero &&
        Math.Abs(Direction.ToVector2d().Length() - 1d) <= 1e-5;

    public void Validate()
    {
        Ensure.Finite(Origin);
        Ensure.NonZero(Direction);
        Ensure.LessThanOrEqual(Math.Abs(Direction.ToVector2d().Length() - 1d), 1e-5, nameof(Direction));
    }

    /// <summary>Creates a ray from an origin and any finite, nonzero direction; the direction is normalized.</summary>
    public static Ray2D Create(Vector2f origin, Vector2f direction)
    {
        Ensure.Finite(origin);
        return new Ray2D(origin, new Direction2D(direction).Vector).Validated();
    }

    /// <summary>Creates a ray from an origin and an already-normalized direction.</summary>
    public static Ray2D FromDirection(Vector2f origin, Direction2D direction)
    {
        Ensure.Finite(origin);
        direction.Validate();
        return new Ray2D(origin, direction.Vector).Validated();
    }

    /// <summary>Creates the ray from one finite point toward another, distinct point.</summary>
    public static Ray2D FromPoints(Vector2f origin, Vector2f target) => FromDirection(origin, Direction2D.FromPoints(origin, target));

    public Ray2D Transform(Similarity2D pose)
    {
        Validate();
        pose.Validate();
        return Create(pose.TransformPoint(Origin), pose.TransformDirection(Direction));
    }

    IGeometry2D ITransformable2D<IGeometry2D>.Transform(Similarity2D pose) => Transform(pose);

    /// <summary>Returns the point at a distance along the ray.</summary>
    public Vector2f PointAt(float t)
    {
        Validate();
        Ensure.NonNegative(t);
        return Origin + Direction * t;
    }

    /// <summary>The closest point on the ray to a point, clamped at the origin.</summary>
    public Vector2f ClosestPoint(Vector2f point)
    {
        Validate();
        return ClosestPoint2D.OnRay(point, Origin, Direction);
    }

    /// <summary>The distance from a point to the ray, measured to the origin for points behind it.</summary>
    public float Distance(Vector2f point) => Distance2D.Distance(point, this);

    public float DistanceTo(Vector2f point) => Distance(point);

    /// <summary>Tests containment with a distance tolerance of 0.00001 input units, including around the origin.</summary>
    public bool ContainsPoint(Vector2f point) => ContainsPoint(point, LinearGeometry2D.DefaultPointTolerance);

    /// <summary>Tests containment with an explicit tolerance; zero requests exact containment.</summary>
    public bool ContainsPoint(Vector2f point, float tolerance)
    {
        Validate();
        Ensure.NonNegative(tolerance);
        return LinearGeometry2D.Distance(point, Origin, Direction, forwardOnly: true) <= tolerance;
    }

    public Rect2f GetBoundingRect()
    {
        Validate();
        var (minX, maxX) = Direction.X > 0f ? (Origin.X, float.PositiveInfinity)
            : Direction.X < 0f ? (float.NegativeInfinity, Origin.X)
            : (Origin.X, Origin.X);
        var (minY, maxY) = Direction.Y > 0f ? (Origin.Y, float.PositiveInfinity)
            : Direction.Y < 0f ? (float.NegativeInfinity, Origin.Y)
            : (Origin.Y, Origin.Y);
        return Rect2f.CreateUnbounded(new(minX, minY), new(maxX, maxY));
    }

    public (Vector2f Center, float Radius) GetBoundingCircle()
    {
        Validate();
        return (Origin, float.PositiveInfinity);
    }
}
