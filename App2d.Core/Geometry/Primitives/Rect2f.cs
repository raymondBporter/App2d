using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Primitives;

/// <summary>
/// An axis-aligned rectangle holding only Min and Max, independent of the shape hierarchy.
/// Zero-width/height rectangles (including default) are valid and edges are inclusive.
/// Infinite bounds are allowed (see <see cref="Unbounded"/>); centers and edge midpoints are then undefined.
/// Dimensions, anchors, containment, distance and transform queries use the shared rectangle extension members.
/// </summary>
public readonly record struct Rect2f : IRect2f, IUnboundedValidatable, ITransformable2D<Rect2f>
{
    /// <summary>The rectangle covering the whole plane, used for half-spaces and other unbounded geometry.</summary>
    public static Rect2f Unbounded { get; } = CreateUnbounded(new Vector2f(float.NegativeInfinity), new Vector2f(float.PositiveInfinity));

    /// <summary>Stores corners for deserialization. Use <see cref="Create"/> for validated finite bounds.</summary>
    [JsonConstructor]
    public Rect2f(Vector2f min, Vector2f max)
    {
        Min = min;
        Max = max;
    }

    /// <summary>The lower-left corner.</summary>
    public Vector2f Min { get; }

    /// <summary>The upper-right corner.</summary>
    public Vector2f Max { get; }

    public void Validate() => Rect2<Vector2f, float>.Validate(Min, Max, allowUnbounded: false);

    public void Validate(bool allowUnbounded) => Rect2<Vector2f, float>.Validate(Min, Max, allowUnbounded);

    public static Rect2f Create(Vector2f min, Vector2f max)
    {
        Rect2<Vector2f, float>.Validate(min, max, allowUnbounded: false);
        return new(min, max);
    }

    public static Rect2f CreateUnbounded(Vector2f min, Vector2f max)
    {
        Rect2<Vector2f, float>.Validate(min, max, allowUnbounded: true);
        return new(min, max);
    }

    /// <summary>Accumulates extrema when the caller validates the completed bounds.</summary>
    internal static Rect2f UnionUnchecked<TLeft, TRight>(TLeft left, TRight right)
        where TLeft : IRect2f where TRight : IRect2f =>
        new(Vector2f.Min(left.Min, right.Min), Vector2f.Max(left.Max, right.Max));

    /// <summary>Creates a rectangle of a given size around a center.</summary>
    /// <param name="size">Finite, nonnegative width and height.</param>
    /// <param name="center">The finite center point.</param>
    /// <returns>The rectangle spanning half the size on each side of the center.</returns>
    public static Rect2f FromSize(Vector2f size, Vector2f center = default)
    {
        Ensure.NonNegative(size);
        Ensure.Finite(center);
        var halfSize = size / 2f;
        return Create(center - halfSize, center + halfSize);
    }

    /// <summary>Creates a rectangle of positive size around a center.</summary>
    public static Rect2f FromSize(Size2D size, Vector2f center = default)
    {
        Ensure.ThrowIf(!size.IsValid, "Size must have positive finite dimensions.", nameof(size));
        return FromSize(size.ToVector2(), center);
    }

    /// <summary>Creates a rectangle from its minimum corner and positive size.</summary>
    public static Rect2f FromMinAndSize(Vector2f min, Size2D size)
    {
        Ensure.Finite(min);
        Ensure.ThrowIf(!size.IsValid, "Size must have positive finite dimensions.", nameof(size));
        var max = min + size.ToVector2();
        Ensure.Finite(max);
        return Create(min, max);
    }

    /// <summary>Orders any two finite points into opposite corners.</summary>
    /// <param name="first">One corner.</param>
    /// <param name="second">The opposite corner, in any order relative to <paramref name="first"/>.</param>
    /// <returns>The smallest rectangle containing both points.</returns>
    public static Rect2f FromPoints(Vector2f first, Vector2f second)
    {
        Ensure.Finite(first);
        Ensure.Finite(second);
        return Create(Vector2f.Min(first, second), Vector2f.Max(first, second));
    }

    /// <summary>The smallest rectangle containing three finite points.</summary>
    public static Rect2f FromPoints(Vector2f first, Vector2f second, Vector2f third) =>
        Create(Vector2f.Min(Vector2f.Min(first, second), third), Vector2f.Max(Vector2f.Max(first, second), third));

    /// <summary>The smallest rectangle containing every point.</summary>
    /// <param name="points">At least one finite point.</param>
    /// <returns>The bounding box of the points.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The span is empty.</exception>
    public static Rect2f FromPoints(ReadOnlySpan<Vector2f> points)
    {
        var (min, max) = PointExtrema(points);
        return Create(min, max);
    }

    /// <summary>Bounds of a finite point set padded on all four sides. The expanded corners must remain finite.</summary>
    public static Rect2f FromPoints(ReadOnlySpan<Vector2f> points, float padding)
    {
        Ensure.NonNegative(padding);
        var (min, max) = PointExtrema(points);
        var extent = new Vector2f(padding);
        return Create(min - extent, max + extent);
    }

    private static (Vector2f Min, Vector2f Max) PointExtrema(ReadOnlySpan<Vector2f> points)
    {
        if (points.IsEmpty) Ensure.ThrowOutOfRange(points.Length, "At least one point is required.", nameof(points));
        var min = points[0];
        var max = points[0];
        foreach (var point in points[1..])
        {
            min = Vector2f.Min(min, point);
            max = Vector2f.Max(max, point);
        }
        return (min, max);
    }

    /// <summary>The finite XY bounds of a nonempty list of 3D vertices. Z does not affect the rectangle.</summary>
    public static Rect2f FromProjectedXY(IReadOnlyList<Vector3f> vertices)
    {
        Ensure.NotNull(vertices);
        var count = vertices.Count;
        if (count == 0) Ensure.ThrowOutOfRange(count, "At least one vertex is required.", nameof(vertices));
        var min = vertices[0].XY;
        var max = min;
        for (var i = 1; i < count; i++)
        {
            var point = vertices[i].XY;
            min = Vector2f.Min(min, point);
            max = Vector2f.Max(max, point);
        }
        return Create(min, max);
    }

    /// <summary>The bounding box of a nonempty point sequence, read once without copying it.</summary>
    public static Rect2f FromPoints(IEnumerable<Vector2f> points)
    {
        Ensure.NotNull(points);
        using var enumerator = points.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            Ensure.ThrowInvalid("At least one point is required.", nameof(points));
        }
        var min = enumerator.Current;
        var max = min;
        while (enumerator.MoveNext())
        {
            min = Vector2f.Min(min, enumerator.Current);
            max = Vector2f.Max(max, enumerator.Current);
        }
        return Create(min, max);
    }

    /// <summary>Bounds of projected items. A static selector and explicit state avoid iterator and closure allocations.</summary>
    public static Rect2f FromPoints<T, TState>(IReadOnlyList<T> items, TState state, Func<T, TState, Vector2f> pointOf)
    {
        Ensure.NotNull(items);
        Ensure.NotNull(pointOf);
        Ensure.ThrowIf(items.Count == 0, "At least one point is required.", nameof(items));
        var min = pointOf(items[0], state);
        var max = min;
        for (var i = 1; i < items.Count; i++)
        {
            var point = pointOf(items[i], state);
            min = Vector2f.Min(min, point);
            max = Vector2f.Max(max, point);
        }
        return Create(min, max);
    }

    /// <summary>The bounding box of a circle.</summary>
    /// <param name="center">The finite circle center.</param>
    /// <param name="radius">The finite, nonnegative radius.</param>
    /// <returns>The square of side 2 * radius around the center.</returns>
    public static Rect2f FromCircle(Vector2f center, float radius)
    {
        Ensure.Finite(center);
        Ensure.NonNegative(radius);
        var extent = new Vector2f(radius);
        return Create(center - extent, center + extent);
    }

    /// <summary>The bounding box of a capsule, in either endpoint order.</summary>
    /// <param name="start">One finite spine endpoint.</param>
    /// <param name="end">The other finite spine endpoint.</param>
    /// <param name="radius">The finite, nonnegative radius.</param>
    /// <returns>The box around the spine expanded by the radius on every side.</returns>
    public static Rect2f FromCapsule(Vector2f start, Vector2f end, float radius)
    {
        Ensure.Finite(start);
        Ensure.Finite(end);
        Ensure.NonNegative(radius);
        var extent = new Vector2f(radius);
        return Create(Vector2f.Min(start, end) - extent, Vector2f.Max(start, end) + extent);
    }

    /// <summary>The enclosing bounds after a similarity. Axis-preserving transforms retain the exact box.</summary>
    public Rect2f Transform(Similarity2D pose)
    {
        var bounds = Rect2<Vector2f, float>.From(this, allowUnbounded: true).Transform(pose);
        return new(bounds.Min, bounds.Max);
    }

    public Rect2f GetBoundingRect() => this;

    public (Vector2f Center, float Radius) GetBoundingCircle() => CurveBounds2D.BoundingCircleFromBox(this);

    public float Distance(Vector2f point) => Distance2D.Distance(point, this);

    public float SignedDistance(Vector2f point) => Distance2D.SignedDistance(point, this);

    public float Distance(Rect2f other) => Distance2D.Distance(this, other);

    public float SignedDistance(Rect2f other) => Distance2D.SignedDistance(this, other);
}
