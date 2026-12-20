using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;

namespace App2d.Simulation.Spells;

/// <summary>Position is the visible victim's center, the blocking wall, or the end of the miss effect.</summary>
internal readonly record struct SpellTarget(ICombatant? Victim, Vector2f Position)
{
    public EntityId2D Id => Victim?.Id ?? default;
}

/// <summary>Finds the nearest visible opponent in front of a caster. Reuses collision buffers across casts.</summary>
internal sealed class SpellTargeting(CollisionSystem2D collision, CollisionMask worldLayer, Faction faction, SpellTuning tuning)
{
    private const float GroundProbeDistance = 240f;
    private const float MissDistance = 220f;
    private readonly List<Collider2D> _candidates = [];
    private readonly List<Collider2D> _walls = [];
    private readonly HashSet<EntityId2D> _seen = [];

    public SpellTarget Find(Vector2f origin, float facing, Combat.Combat? combat)
    {
        if (combat is not null && NearestVisible(origin, facing, combat) is { } target)
            return new(target, target.Position);

        var ray = Ray2D.Create(origin, new(facing, 0));
        var point = FirstWall(ray, tuning.RayRange, includeEnd: true)
            ?? origin + new Vector2f(facing * MathF.Min(tuning.RayRange, MissDistance), 0);
        return new(null, point);
    }

    private ICombatant? NearestVisible(Vector2f origin, float facing, Combat.Combat combat)
    {
        var minX = facing > 0 ? origin.X : origin.X - tuning.RayRange;
        var maxX = facing > 0 ? origin.X + tuning.RayRange : origin.X;
        var slab = Rect2f.Create(new(minX, origin.Y - tuning.RayHalfHeight), new(maxX, origin.Y + tuning.RayHalfHeight));
        var enemy = faction == Faction.Player ? Faction.Enemy : Faction.Player;
        collision.QueryBounds(slab, _candidates, Layers.Hurt(enemy), includeSensors: true);
        _seen.Clear();

        ICombatant? best = null;
        var bestSquared = float.PositiveInfinity;
        foreach (var hurtbox in _candidates)
        {
            var candidate = combat.Combatants.Find(hurtbox.EntityId);
            if (candidate is not { IsAlive: true } || candidate.Faction == faction || !_seen.Add(candidate.Id)) continue;

            var delta = candidate.Position - origin;
            var squared = delta.LengthSquared();
            if (squared >= bestSquared) continue;
            var distance = MathF.Sqrt(squared);
            if (distance > .001f && FirstWall(Ray2D.Create(origin, delta / distance), distance, includeEnd: false) is not null)
                continue;
            best = candidate;
            bestSquared = squared;
        }
        return best;
    }

    // A wall exactly at the aim point does not block sight. A miss can still end on the range boundary.
    private Vector2f? FirstWall(Ray2D ray, float distance, bool includeEnd)
    {
        collision.QueryRay(ray, distance, _walls, worldLayer, includeSensors: false);
        Vector2f? point = null;
        foreach (var wall in _walls)
        {
            if (wall.ContainsWorldPoint(ray.Origin)) return ray.Origin;
            if (wall.TryRaycast(ray, distance, out var hit) && (hit.Distance < distance || (includeEnd && hit.Distance == distance)))
            {
                if (!includeEnd) return hit.Point;
                distance = hit.Distance;
                point = hit.Point;
            }
        }
        return point;
    }

    public Vector2f GroundBeneath(ICombatant target)
    {
        var ray = Ray2D.Create(target.Position, -Vector2f.UnitY);
        var distance = GroundProbeDistance;
        Vector2f? ground = null;
        collision.QueryRay(ray, distance, _walls, worldLayer, includeSensors: false);
        foreach (var wall in _walls)
        {
            if (wall.TryRaycast(ray, distance, out var hit) && hit.Distance < distance)
            {
                distance = hit.Distance;
                ground = hit.Point;
            }
        }
        return ground ?? new Vector2f(target.Position.X, target.Body.WorldBounds.Min.Y);
    }
}
