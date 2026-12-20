using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Simulation.Spells;

/// <summary>Spawns a staggered fan of falling meteors high above and splashes an area ahead of the caster.</summary>
internal sealed class MeteorSwarm
{
    private const float SkySpawnHeight = 440f;
    private const float SpawnClusterHalfWidth = 28f;
    private const float MeteorSpeed = 860f;
    private const float StaggerSeconds = 0.06f;
    private const float MaxLifetimeSeconds = 1.8f;
    private const float DirectHitHalfExtent = 12f;

    private static readonly int[] FiveMeteorOrder = [2, 0, 4, 1, 3];

    private struct Meteor
    {
        public Vector2f Origin;
        public Vector2f Position;
        public Vector2f Velocity;
        public float Delay;
        public float RemainingLifetime;
        public bool ArmedForWorld;
    }

    private readonly CollisionSystem2D _collision;
    private readonly Faction _ownerFaction;
    private readonly CollisionMask _worldLayer;
    private readonly SpellTuning _tuning;
    private readonly Action<WeaponEvent> _publish;
    private readonly Attack _attack;
    private readonly List<Meteor> _meteors = [];
    private readonly List<Collider2D> _candidates = [];
    private readonly HashSet<EntityId2D> _seenTargets = [];
    private int _castSequence;

    public MeteorSwarm(
        CollisionSystem2D collision,
        EntityId2D owner,
        Faction ownerFaction,
        CollisionMask worldLayer,
        SpellTuning tuning,
        Action<WeaponEvent> publish)
    {
        _collision = collision;
        _ownerFaction = ownerFaction;
        _worldLayer = worldLayer;
        _tuning = tuning;
        _publish = publish;
        _attack = new(owner, ownerFaction) { Damage = tuning.DamageOf(SpellId.MeteorSwarm) };
    }

    public void Launch(Vector2f owner, float facing)
    {
        var count = _tuning.MeteorSwarmCount;
        var spawnCenter = new Vector2f(owner.X + facing * (_tuning.MeteorSwarmRange * 0.35f), owner.Y + SkySpawnHeight);
        var targetCenter = new Vector2f(owner.X + facing * _tuning.MeteorSwarmRange, owner.Y);
        _publish(new MeteorSwarmCast(owner, spawnCenter));

        var castIndex = _castSequence++;
        for (var i = 0; i < count; i++)
        {
            var u = count == 1 ? 0f : -1f + 2f * i / (count - 1);
            var spawnPos = new Vector2f(
                spawnCenter.X + facing * (u * SpawnClusterHalfWidth),
                spawnCenter.Y + (i % 2 == 0 ? 16f : -16f));
            var targetPos = new Vector2f(
                targetCenter.X + facing * (u * _tuning.MeteorSwarmSpread),
                targetCenter.Y);
            var delta = targetPos - spawnPos;
            var velocity = delta.LengthSquared() > 0.0001f
                ? Vector2f.Normalize(delta) * MeteorSpeed
                : new Vector2f(0f, -MeteorSpeed);
            var delaySlot = StaggerSlot(i, count, castIndex);

            _meteors.Add(new Meteor
            {
                Origin = spawnPos,
                Position = spawnPos,
                Velocity = velocity,
                Delay = delaySlot * StaggerSeconds,
                RemainingLifetime = MaxLifetimeSeconds,
                ArmedForWorld = !IsInsideWorld(spawnPos)
            });
        }
    }

    public void Update(Combat.Combat combat, float dt)
    {
        if (_meteors.Count == 0)
        {
            return;
        }

        var enemyFaction = _ownerFaction == Faction.Player ? Faction.Enemy : Faction.Player;
        var hurtLayer = Layers.Hurt(enemyFaction);

        for (var i = _meteors.Count - 1; i >= 0; i--)
        {
            var meteor = _meteors[i];
            if (meteor.Delay > 0f)
            {
                meteor.Delay = MathF.Max(0f, meteor.Delay - dt);
                _meteors[i] = meteor;
                continue;
            }

            var wasArmed = meteor.ArmedForWorld;
            var prevPos = meteor.Position;
            var step = meteor.Velocity * dt;
            var nextPos = prevPos + step;
            var distance = step.Length();

            var hasHit = false;
            var bestDist = distance;
            var hitPoint = nextPos;

            if (distance > 0.001f)
            {
                var ray = Ray2D.Create(prevPos, step / distance);

                // Check direct enemy hits along this tick's segment.
                var sweepMin = Vector2f.Min(prevPos, nextPos) - new Vector2f(DirectHitHalfExtent, DirectHitHalfExtent);
                var sweepMax = Vector2f.Max(prevPos, nextPos) + new Vector2f(DirectHitHalfExtent, DirectHitHalfExtent);
                _collision.QueryBounds(Rect2f.Create(sweepMin, sweepMax), _candidates, hurtLayer, includeSensors: true);
                for (var c = 0; c < _candidates.Count; c++)
                {
                    var collider = _candidates[c];
                    var candidate = combat.Combatants.Find(collider.EntityId);
                    if (candidate is not { IsAlive: true } || candidate.Faction == _ownerFaction)
                    {
                        continue;
                    }

                    if (collider.ContainsWorldPoint(prevPos) || collider.ContainsWorldPoint(nextPos))
                    {
                        var d = Vector2f.Distance(prevPos, candidate.Position);
                        if (!hasHit || d < bestDist)
                        {
                            hasHit = true;
                            bestDist = MathF.Min(d, distance);
                            hitPoint = prevPos + (step / distance) * bestDist;
                        }
                    }
                    else if (collider.TryRaycast(ray, bestDist, out var enemyHit) && enemyHit.Distance <= bestDist)
                    {
                        hasHit = true;
                        bestDist = enemyHit.Distance;
                        hitPoint = enemyHit.Point;
                    }
                }

                // Check terrain impact only if the meteor was already in open air at the start of the tick.
                if (wasArmed)
                {
                    _collision.QueryRay(ray, bestDist, _candidates, _worldLayer, includeSensors: false);
                    for (var c = 0; c < _candidates.Count; c++)
                    {
                        var collider = _candidates[c];
                        if (collider.ContainsWorldPoint(prevPos))
                        {
                            hasHit = true;
                            bestDist = 0f;
                            hitPoint = prevPos;
                            break;
                        }
                        if (collider.TryRaycast(ray, bestDist, out var worldHit) && worldHit.Distance <= bestDist)
                        {
                            hasHit = true;
                            bestDist = worldHit.Distance;
                            hitPoint = worldHit.Point;
                        }
                    }
                }
            }

            if (hasHit)
            {
                _meteors.RemoveAt(i);
                DetonateSplash(combat, hurtLayer, hitPoint);
                _publish(new MeteorImpact(hitPoint));
                continue;
            }

            if (!wasArmed && !IsInsideWorld(nextPos))
            {
                meteor.ArmedForWorld = true;
            }

            meteor.Position = nextPos;
            meteor.RemainingLifetime -= dt;
            if (meteor.RemainingLifetime <= 0f)
            {
                _meteors.RemoveAt(i);
            }
            else
            {
                _meteors[i] = meteor;
            }
        }
    }

    public ImmutableArray<ShotState> Capture()
    {
        if (_meteors.Count == 0)
        {
            return [];
        }

        var activeCount = 0;
        for (var i = 0; i < _meteors.Count; i++)
        {
            if (_meteors[i].Delay <= 0f) activeCount++;
        }
        if (activeCount == 0)
        {
            return [];
        }

        var states = ImmutableArray.CreateBuilder<ShotState>(activeCount);
        for (var i = 0; i < _meteors.Count; i++)
        {
            var meteor = _meteors[i];
            if (meteor.Delay <= 0f)
            {
                states.Add(new(meteor.Position, meteor.Velocity, meteor.Origin));
            }
        }
        return states.MoveToImmutable();
    }

    public void Reset()
    {
        _meteors.Clear();
        _castSequence = 0;
    }

    private void DetonateSplash(Combat.Combat combat, CollisionMask hurtLayer, Vector2f impactPoint)
    {
        var radius = _tuning.MeteorSwarmRadius;
        var radiusSq = radius * radius;
        var bounds = Rect2f.Create(
            impactPoint - new Vector2f(radius, radius),
            impactPoint + new Vector2f(radius, radius));

        _collision.QueryBounds(bounds, _candidates, hurtLayer, includeSensors: true);
        _seenTargets.Clear();

        _attack.From = impactPoint;
        _attack.Damage = _tuning.MeteorSwarmDamage;
        _attack.Sequence++;
        _attack.Knockback = target => Attack.Away(target, impactPoint.X, 170f, 220f);

        for (var i = 0; i < _candidates.Count; i++)
        {
            var collider = _candidates[i];
            if (DistanceSquaredToBounds(impactPoint, collider.WorldBounds) > radiusSq)
            {
                continue;
            }

            var target = combat.Combatants.Find(collider.EntityId);
            if (target is not { IsAlive: true } || target.Faction == _ownerFaction)
            {
                continue;
            }
            if (!_seenTargets.Add(target.Id))
            {
                continue;
            }

            combat.DetonateOn(target, _attack, impactPoint);
        }
    }

    private bool IsInsideWorld(Vector2f point)
    {
        var probe = Rect2f.Create(point - new Vector2f(1f, 1f), point + new Vector2f(1f, 1f));
        _collision.QueryBounds(probe, _candidates, _worldLayer, includeSensors: false);
        for (var i = 0; i < _candidates.Count; i++)
        {
            if (_candidates[i].ContainsWorldPoint(point))
            {
                return true;
            }
        }
        return false;
    }

    private static float DistanceSquaredToBounds(Vector2f point, Rect2f bounds)
    {
        var dx = point.X < bounds.Min.X ? bounds.Min.X - point.X
            : point.X > bounds.Max.X ? point.X - bounds.Max.X
            : 0f;
        var dy = point.Y < bounds.Min.Y ? bounds.Min.Y - point.Y
            : point.Y > bounds.Max.Y ? point.Y - bounds.Max.Y
            : 0f;
        return dx * dx + dy * dy;
    }

    private static int StaggerSlot(int index, int count, int castIndex)
    {
        var rotated = (index + castIndex) % count;
        if (count == FiveMeteorOrder.Length)
        {
            return FiveMeteorOrder[rotated];
        }
        return (rotated * 2) % count;
    }
}
