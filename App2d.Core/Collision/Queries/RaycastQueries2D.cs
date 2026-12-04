using App2d.Core.Geometry.Primitives;
using App2d.Core.Spatial;
using App2d.Core.Validation;

namespace App2d.Core.Collision.Queries;

public static class RaycastQueries2D
{
    public static bool Raycast<T>(
        this IEnumerable<T> worldObjects,
        Ray2D ray,
        float maxDistance,
        out RaycastHit2D<T> hit,
        RayQueryFilter2D<T>? filter = null)
        where T : SpatialObject2D =>
        Raycast(worldObjects, ray, maxDistance, out hit, filter, SelectObject);

    internal static bool Raycast<T, TState>(IEnumerable<T> worldObjects, Ray2D ray, float maxDistance,
        out RaycastHit2D<T> hit, TState state, Func<T, TState, SpatialObject2D?> select) where T : class
    {
        Ensure.ThrowIfNull(worldObjects);
        ray.Validate();
        Ensure.NonNegative(maxDistance, allowInfinity: true);

        var found = false;
        var nearestDistance = maxDistance;
        hit = default;
        foreach (var item in worldObjects)
        {
            if (select(item, state) is not { } placement ||
                !SpatialRaycast2D.TryIntersect(ray, placement, nearestDistance, out var geometry))
            {
                continue;
            }

            found = true;
            nearestDistance = geometry.Distance;
            hit = new(item, geometry);
        }

        return found;
    }

    public static int RaycastAll<T>(
        this IEnumerable<T> worldObjects,
        Ray2D ray,
        float maxDistance,
        Span<RaycastHit2D<T>> hits,
        RayQueryFilter2D<T>? filter = null)
        where T : SpatialObject2D =>
        RaycastAll(worldObjects, ray, maxDistance, hits, filter, SelectObject);

    internal static int RaycastAll<T, TState>(IEnumerable<T> worldObjects, Ray2D ray, float maxDistance,
        Span<RaycastHit2D<T>> hits, TState state, Func<T, TState, SpatialObject2D?> select) where T : class
    {
        Ensure.ThrowIfNull(worldObjects);
        ray.Validate();
        Ensure.NonNegative(maxDistance, allowInfinity: true);
        if (hits.IsEmpty)
        {
            return 0;
        }

        var hitCount = 0;
        foreach (var item in worldObjects)
        {
            if (select(item, state) is not { } placement ||
                !SpatialRaycast2D.TryIntersect(ray, placement, maxDistance, out var geometry))
            {
                continue;
            }

            InsertSorted(hits, ref hitCount, new(item, geometry));
        }

        return hitCount;
    }

    private static SpatialObject2D? SelectObject<T>(T worldObject, RayQueryFilter2D<T>? filter) where T : SpatialObject2D =>
        filter is null || filter(worldObject) ? Ensure.RequireNotNull(worldObject) : null;

    private static void InsertSorted<T>(
        Span<RaycastHit2D<T>> hits,
        ref int hitCount,
        RaycastHit2D<T> candidate)
        where T : class
    {
        if (hitCount == hits.Length && candidate.Distance >= hits[^1].Distance)
        {
            return;
        }

        if (hitCount < hits.Length)
        {
            hitCount++;
        }

        var insertionIndex = hitCount - 1;
        while (insertionIndex > 0 && candidate.Distance < hits[insertionIndex - 1].Distance)
        {
            hits[insertionIndex] = hits[insertionIndex - 1];
            insertionIndex--;
        }
        hits[insertionIndex] = candidate;
    }
}
