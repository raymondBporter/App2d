using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Primitives;

/// <summary>
/// An infinite line through <see cref="Origin"/> in both directions along a unit <see cref="Direction"/>.
/// Construct via <see cref="Create"/> or <see cref="FromDirection"/>: the default value has no direction and is rejected by every query.
/// </summary>
public readonly record struct Line2D : IGeometry2D, IValidatable, ITransformable2D<Line2D>
{
    [JsonConstructor]
    public Line2D(Vector2f origin, Vector2f direction)
    {
        Origin = origin;
        Direction = direction;
    }

    /// <summary>A point on the line.</summary>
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

    /// <summary>Creates a line from a point and any finite, nonzero direction; the direction is normalized.</summary>
    public static Line2D Create(Vector2f origin, Vector2f direction)
    {
        Ensure.Finite(origin);
        return new Line2D(origin, new Direction2D(direction).Vector).Validated();
    }

    /// <summary>Creates a line from a point and an already-normalized direction.</summary>
    public static Line2D FromDirection(Vector2f pointOnLine, Direction2D direction)
    {
        Ensure.Finite(pointOnLine);
        direction.Validate();
        return new Line2D(pointOnLine, direction.Vector).Validated();
    }

    /// <summary>Creates the line through two distinct finite points, directed from the first toward the second.</summary>
    public static Line2D FromPoints(Vector2f first, Vector2f second) => FromDirection(first, Direction2D.FromPoints(first, second));

    /// <summary>The axis-aligned line y = <paramref name="y"/>, directed along +X.</summary>
    public static Line2D Horizontal(float y) => Create(new Vector2f(0f, y), Vector2f.UnitX);

    /// <summary>The axis-aligned line x = <paramref name="x"/>, directed along +Y.</summary>
    public static Line2D Vertical(float x) => Create(new Vector2f(x, 0f), Vector2f.UnitY);

    public Line2D Transform(Similarity2D pose)
    {
        Validate();
        pose.Validate();
        return Create(pose.TransformPoint(Origin), pose.TransformDirection(Direction));
    }

    IGeometry2D ITransformable2D<IGeometry2D>.Transform(Similarity2D pose) => Transform(pose);

    /// <summary>Returns the point at a signed distance along the line.</summary>
    public Vector2f PointAt(float t)
    {
        Validate();
        Ensure.Finite(t);
        return Origin + Direction * t;
    }

    /// <summary>Classifies which side of the line a point lies on.</summary>
    public int WhichSide(Vector2f test, float tolerance = 0f)
    {
        Validate();
        Ensure.Finite(test);
        Ensure.NonNegative(tolerance);
        var delta = test.ToVector2d() - Origin.ToVector2d();
        var determinant = delta.Cross(Direction.ToVector2d());
        return determinant > tolerance ? 1 : determinant < -tolerance ? -1 : 0;
    }

    /// <summary>The closest point on the line to a point.</summary>
    public Vector2f ClosestPoint(Vector2f point)
    {
        Validate();
        return ClosestPoint2D.OnLine(point, Origin, Direction);
    }

    /// <summary>The perpendicular distance from a point to the line.</summary>
    public float Distance(Vector2f point) => Distance2D.Distance(point, this);

    public float DistanceTo(Vector2f point) => Distance(point);

    /// <summary>Tests containment with a perpendicular distance tolerance of 0.00001 input units.</summary>
    public bool ContainsPoint(Vector2f point) => ContainsPoint(point, LinearGeometry2D.DefaultPointTolerance);

    /// <summary>Tests containment with an explicit tolerance; zero requests exact containment.</summary>
    public bool ContainsPoint(Vector2f point, float tolerance)
    {
        Validate();
        Ensure.NonNegative(tolerance);
        return LinearGeometry2D.Distance(point, Origin, Direction, forwardOnly: false) <= tolerance;
    }

    public Rect2f GetBoundingRect()
    {
        Validate();
        if (Direction.Y == 0f)
            return Rect2f.CreateUnbounded(new(float.NegativeInfinity, Origin.Y), new(float.PositiveInfinity, Origin.Y));
        if (Direction.X == 0f)
            return Rect2f.CreateUnbounded(new(Origin.X, float.NegativeInfinity), new(Origin.X, float.PositiveInfinity));

        return Rect2f.Unbounded;
    }

    public (Vector2f Center, float Radius) GetBoundingCircle()
    {
        Validate();
        return (Origin, float.PositiveInfinity);
    }
}
