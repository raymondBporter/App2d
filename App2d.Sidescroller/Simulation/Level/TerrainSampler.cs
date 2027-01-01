using App2d.Core.Collision;
using App2d.Core.Collision.Queries;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Physics;
using App2d.Core.Physics.Queries;

namespace App2d.Simulation.Level;

/// <summary>Terrain queries for a single actor. Movement, feet and spine all use the same support filters.</summary>
internal sealed class TerrainSampler(PhysicsWorld2D physics, RigidBody2D body, CollisionMask worldLayer)
{
    private readonly PlatformRules _platformRules = PlatformRules.Attach(physics);
    private readonly RaycastHit2D<RigidBody2D>[] _hits = new RaycastHit2D<RigidBody2D>[8];

    public bool TryProbeGround(float worldX, float referenceY, float probeUp, float probeDown, out RaycastHit2D<RigidBody2D> hit)
    {
        var ray = Ray2D.Create(new(worldX, referenceY + probeUp), -Vector2f.UnitY);
        var count = physics.RaycastAll(ray, probeUp + probeDown, _hits, worldLayer, includeSensors: false);
        for (var i = 0; i < count; i++)
        {
            var candidate = _hits[i];
            var other = candidate.Item;
            if (ReferenceEquals(other, body) || other.IsSensor || other.MotionType == BodyMotionType2D.Dynamic)
            {
                continue;
            }

            if (candidate.Normal.Y < GroundSupport.MinimumNormalY)
            {
                continue;
            }

            // Do not snap upward onto an overhead one-way platform above the actor's feet.
            if (_platformRules.Surface(other).OneWaySurfaceNormal is not null && candidate.Point.Y > referenceY + 6f)
            {
                continue;
            }

            hit = candidate;
            return true;
        }

        hit = default;
        return false;
    }

    public static bool IsPlausibleGround(RaycastHit2D<RigidBody2D> candidate, float candidateX, RaycastHit2D<RigidBody2D> center, float centerX)
    {
        var dx = MathF.Abs(candidateX - centerX);
        var dy = MathF.Abs(candidate.Point.Y - center.Point.Y);
        if (dy > dx * 1.15f + 6f)
        {
            return false;
        }

        // Ignore sheer flat block walls/steps beside flat ground when neither surface is sloped.
        if (dy > 16f && candidate.Normal.Y > 0.99f && center.Normal.Y > 0.99f)
        {
            return false;
        }

        return true;
    }
}
