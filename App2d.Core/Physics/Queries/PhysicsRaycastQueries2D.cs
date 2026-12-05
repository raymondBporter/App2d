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
            var acceptedLayers = layerMask ?? CollisionMask.All;
            return RaycastQueries2D.Raycast(Reachable(world, ray, maxDistance, acceptedLayers, includeSensors), ray, maxDistance, out hit, (acceptedLayers, includeSensors, filter), SelectBody);
        }

        public int RaycastAll(Ray2D ray, float maxDistance, Span<RaycastHit2D<RigidBody2D>> hits, CollisionMask? layerMask = null, bool includeSensors = true, RayQueryFilter2D<RigidBody2D>? filter = null)
        {
            Ensure.ThrowIfNull(world);
            var acceptedLayers = layerMask ?? CollisionMask.All;
            return RaycastQueries2D.RaycastAll(Reachable(world, ray, maxDistance, acceptedLayers, includeSensors), ray, maxDistance, hits, (acceptedLayers, includeSensors, filter), SelectBody);
        }
    }

    /// <summary>The bodies whose bounds the ray passes, from the collision system's broad phases, so a ray is not cast against every body in the world.</summary>
    private static List<RigidBody2D> Reachable(PhysicsWorld2D world, Ray2D ray, float maxDistance, CollisionMask layerMask, bool includeSensors)
    {
        world.CollisionSystem.QueryRay(ray, maxDistance, world.RayColliders, layerMask, includeSensors);
        world.RayBodies.Clear();
        foreach (var collider in world.RayColliders)
        {
            if (collider.UserData is RigidBody2D body)
            {
                world.RayBodies.Add(body);
            }
        }

        return world.RayBodies;
    }

    private static SpatialObject2D? SelectBody(RigidBody2D body, (CollisionMask LayerMask, bool IncludeSensors, RayQueryFilter2D<RigidBody2D>? Filter) options)
    {
        if (!body.IsCollider || !options.LayerMask.Overlaps(body.CollisionLayer) || (!options.IncludeSensors && body.IsSensor))
            return null;

        return options.Filter is null || options.Filter(body) ? body.WorldObject : null;
    }
}
