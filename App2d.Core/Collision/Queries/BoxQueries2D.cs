using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Meshes.Tessellation;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Collision.Queries;

/// <summary>Strict interior overlaps in collider ID order. Boundary contact alone is allowed.</summary>
public static class BoxQueries2D
{
    /// <summary>Replaces results with colliders penetrating a world-space axis-aligned box.</summary>
    public static int QueryBoxPenetrations(this CollisionSystem2D system, Rect2f box, List<Collider2D> results,
        CollisionMask? layerMask = null, bool includeSensors = true)
    {
        box.Validate();
        Ensure.Positive(box.Size);
        if (system.QueryBounds(box, results, layerMask, includeSensors) == 0) return 0;
        Span<Vector2f> hull = stackalloc Vector2f[4];
        VertexGenerator2D.WriteRectangle(hull, box.Min, box.Max);
        return Filter(results, hull, box, axisAligned: true);
    }

    /// <summary>Tests the whole region swept as a box translates from one center to another, including both endpoints.</summary>
    public static int QuerySweptBoxPenetrations(this CollisionSystem2D system, Vector2f start, Vector2f end, Vector2f halfSize,
        List<Collider2D> results, CollisionMask? layerMask = null, bool includeSensors = true)
    {
        Ensure.Finite(start);
        Ensure.Finite(end);
        Ensure.Positive(halfSize);
        var bounds = Rect2f.Create(Vector2f.Min(start, end) - halfSize, Vector2f.Max(start, end) + halfSize);
        if (start.X == end.X || start.Y == end.Y)
            return system.QueryBoxPenetrations(bounds, results, layerMask, includeSensors);
        if (system.QueryBounds(bounds, results, layerMask, includeSensors) == 0) return 0;

        // The diagonal sweep has six corners. Order the endpoints left to right for either travel direction.
        Span<Vector2f> hull = stackalloc Vector2f[6];
        var (a, b) = end.X > start.X ? (start, end) : (end, start);
        if (b.Y > a.Y)
        {
            hull[0] = a - halfSize;
            hull[1] = new(a.X + halfSize.X, a.Y - halfSize.Y);
            hull[2] = new(b.X + halfSize.X, b.Y - halfSize.Y);
            hull[3] = b + halfSize;
            hull[4] = new(b.X - halfSize.X, b.Y + halfSize.Y);
            hull[5] = new(a.X - halfSize.X, a.Y + halfSize.Y);
        }
        else
        {
            hull[0] = a - halfSize;
            hull[1] = b - halfSize;
            hull[2] = new(b.X + halfSize.X, b.Y - halfSize.Y);
            hull[3] = b + halfSize;
            hull[4] = a + halfSize;
            hull[5] = new(a.X - halfSize.X, a.Y + halfSize.Y);
        }

        return Filter(results, hull, bounds, axisAligned: false);
    }

    private static int Filter(List<Collider2D> results, ReadOnlySpan<Vector2f> hull, Rect2f bounds, bool axisAligned)
    {
        var count = 0;
        for (var i = 0; i < results.Count; i++)
        {
            var collider = results[i];
            var other = collider.WorldBounds;
            if (other.Max.X <= bounds.Min.X || other.Min.X >= bounds.Max.X ||
                other.Max.Y <= bounds.Min.Y || other.Min.Y >= bounds.Max.Y)
            {
                continue;
            }

            if ((axisAligned && collider.Shape is AxisAlignedRectangle2D && collider.Rotation == 0f) ||
                Penetrates(hull, collider.Shape, collider.Pose))
            {
                results[count++] = collider;
            }
        }
        results.RemoveRange(count, results.Count - count);
        return count;
    }

    private static bool Penetrates(ReadOnlySpan<Vector2f> hull, Shape2D shape, Similarity2D pose)
    {
        if (shape is SimplePolygon2D polygon) shape = polygon.ConvexPieces;
        if (shape is CompositeShape2D composite)
        {
            foreach (var part in composite.Parts)
                if (Penetrates(hull, part, pose)) return true;
            return false;
        }
        if (shape is HalfSpace2D plane)
        {
            foreach (var point in hull)
                if (Vector2f.Dot(plane.Normal, pose.InverseTransformPoint(point)) < plane.Offset) return true;
            return false;
        }
        // Separation alone returns zero for overlapping polygon cores as well as for touching ones.
        return ShapeConvexQuery2D.Query(new ConvexProxy2D(hull), (ConvexShape2D)shape, pose,
            penetration: true, witnesses: false).SignedDistance < 0;
    }
}
