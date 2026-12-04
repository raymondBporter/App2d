using App2d.Core.Collision.Queries;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Spatial;
using App2d.Core.Validation;

namespace App2d.Core.Physics.Queries;

public static class PhysicsRaycastQueries2D
{
    extension(PhysicsWorld2D world)
    {
        public bool Raycast(Ray2D ray, float maxDistance, out RaycastHit2D<RigidBody2D> hit, uint layerMask = uint.MaxValue, bool includeSensors = true,
            RayQueryFilter2D<RigidBody2D>? filter = null)
        {
            Ensure.ThrowIfNull(world);
            return RaycastQueries2D.Raycast(world.Bodies, ray, maxDistance, out hit,
                (layerMask, includeSensors, filter), SelectBody);
        }

        public int RaycastAll(Ray2D ray, float maxDistance, Span<RaycastHit2D<RigidBody2D>> hits, uint layerMask = uint.MaxValue, bool includeSensors = true,
            RayQueryFilter2D<RigidBody2D>? filter = null)
        {
            Ensure.ThrowIfNull(world);
            return RaycastQueries2D.RaycastAll(world.Bodies, ray, maxDistance, hits,
                (layerMask, includeSensors, filter), SelectBody);
        }
    }

    private static SpatialObject2D? SelectBody(RigidBody2D body, (uint LayerMask, bool IncludeSensors, RayQueryFilter2D<RigidBody2D>? Filter) options)
    {
        if (!body.IsCollider || (body.CollisionLayer & options.LayerMask) == 0u || (!options.IncludeSensors && body.IsSensor))
            return null;

        return options.Filter is null || options.Filter(body) ? body.WorldObject : null;
    }
}
