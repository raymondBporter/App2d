using App2d.Core.Collision;
using App2d.Core.Collision.Queries;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Spatial;
using App2d.Core.Validation;

namespace App2d.Core.Physics.Queries;

public static class PhysicsRaycastQueries2D
{
    extension(PhysicsWorld2D world)
    {
        public bool Raycast(Ray2D ray, float maxDistance, out RaycastHit2D<RigidBody2D> hit, CollisionMask? layerMask = null, bool includeSensors = true, RayQueryFilter2D<RigidBody2D>? filter = null)
        {
            Ensure.ThrowIfNull(world);
            ray.Validate();
            Ensure.NonNegative(maxDistance, allowInfinity: true);
            var acceptedLayers = layerMask ?? CollisionMask.All;
            world.CollisionSystem.QueryRay(ray, maxDistance, world.RayColliders, acceptedLayers, includeSensors);

            var found = false;
            var nearestDistance = maxDistance;
            hit = default;
            foreach (var collider in world.RayColliders)
            {
                if (collider.UserData is not RigidBody2D body || !IsEligible(body, acceptedLayers, includeSensors, filter) ||
                    !SpatialRaycast2D.TryIntersect(ray, body.WorldObject, nearestDistance, out var geometry))
                {
                    continue;
                }

                found = true;
                nearestDistance = geometry.Distance;
                hit = new(body, geometry);
            }

            return found;
        }

        public int RaycastAll(Ray2D ray, float maxDistance, Span<RaycastHit2D<RigidBody2D>> hits, CollisionMask? layerMask = null, bool includeSensors = true, RayQueryFilter2D<RigidBody2D>? filter = null)
        {
            Ensure.ThrowIfNull(world);
            ray.Validate();
            Ensure.NonNegative(maxDistance, allowInfinity: true);
            if (hits.IsEmpty)
            {
                return 0;
            }

            var acceptedLayers = layerMask ?? CollisionMask.All;
            world.CollisionSystem.QueryRay(ray, maxDistance, world.RayColliders, acceptedLayers, includeSensors);

            var hitCount = 0;
            foreach (var collider in world.RayColliders)
            {
                if (collider.UserData is not RigidBody2D body || !IsEligible(body, acceptedLayers, includeSensors, filter) ||
                    !SpatialRaycast2D.TryIntersect(ray, body.WorldObject, maxDistance, out var geometry))
                {
                    continue;
                }

                InsertSorted(hits, ref hitCount, new(body, geometry));
            }

            return hitCount;
        }
    }

    private static bool IsEligible(RigidBody2D body, CollisionMask acceptedLayers, bool includeSensors, RayQueryFilter2D<RigidBody2D>? filter) =>
        body.IsCollider && acceptedLayers.Overlaps(body.CollisionLayer) && (includeSensors || !body.IsSensor) && (filter is null || filter(body));

    private static void InsertSorted(Span<RaycastHit2D<RigidBody2D>> hits, ref int hitCount, RaycastHit2D<RigidBody2D> candidate)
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
