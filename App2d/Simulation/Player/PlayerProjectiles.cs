using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Spatial;
using System.Collections.Immutable;

namespace App2d.Simulation;

/// <summary>One kind of player projectile, with reusable hitboxes and collision against actors and terrain.</summary>
internal sealed class PlayerProjectiles
{
    internal readonly record struct Shot(Vector2f Size, float Speed, float Lifetime, int Damage, float Gravity = 0);
    private readonly Shot _shot;
    private readonly CollisionSystem2D _collision;
    private readonly uint _worldLayer, _targetLayer;
    private readonly Faction _ownerFaction;
    private readonly Combat _combat;
    private readonly Action<Vector2f, EntityId2D> _impact;
    private readonly EntityIdSequence2D _projectileIds;
    private readonly List<Bullet> _bullets = [];
    private readonly List<CollisionOverlap2D> _overlaps = [];

    public PlayerProjectiles(EntityIdAllocator2D ids, CollisionSystem2D collision, uint worldLayer, uint targetLayer,
        Faction ownerFaction, Combat combat, Shot shot, Action<Vector2f, EntityId2D> impact)
    {
        _projectileIds = new(ids, 1 << 20);
        _collision = collision;
        _worldLayer = worldLayer;
        _targetLayer = targetLayer;
        _ownerFaction = ownerFaction;
        _combat = combat;
        _shot = shot;
        _impact = impact;
        for (var index = 0; index < 16; index++)
        {
            _bullets.Add(new Bullet(new SpatialObject2D(
                AxisAlignedRectangle2D.Builder.CreateFromSize(_shot.Size))));
        }
    }

    public ImmutableArray<BulletState> Capture()
    {
        var flying = ImmutableArray<BulletState>.Empty;
        foreach (var bullet in _bullets)
        {
            if (bullet.IsActive)
            {
                flying = flying.Add(new(bullet.Id, bullet.WorldObject.Position, bullet.Velocity, bullet.Origin));
            }
        }

        return flying;
    }

    public IEnumerable<SpatialObject2D> ActiveHitboxes
    {
        get
        {
            foreach (var bullet in _bullets)
            {
                if (bullet.IsActive)
                {
                    yield return bullet.WorldObject;
                }
            }
        }
    }

    public void Update(float deltaSeconds)
    {
        foreach (var projectile in _bullets)
        {
            projectile.Update(deltaSeconds, _shot.Gravity);
            if (projectile.IsActive)
            {
                ResolveHit(projectile);
            }
        }
    }

    public void Launch(Vector2f owner, Vector2f origin, float direction)
    {
        // Never spawn a projectile beyond a thin wall intersecting the barrel.
        var offset = origin - owner;
        var barrel = new SpatialObject2D(AxisAlignedRectangle2D.Builder.CreateFromSize(Math.Abs(offset.X) + _shot.Size.X, 4))
        {
            Position = owner + new Vector2f(offset.X * .5f, offset.Y)
        };
        if (_collision.Overlap(barrel, _overlaps, _worldLayer, includeSensors: false) > 0)
        {
            _impact(origin, EntityId2D.None);
            return;
        }
        foreach (var projectile in _bullets)
        {
            // Availability is simulation state; a fading client trail cannot delay a shot.
            if (projectile.IsActive)
            {
                continue;
            }

            projectile.Launch(origin + new Vector2f(direction * _shot.Size.X * 0.5f, 0f),
                new Vector2f(direction * _shot.Speed, 0f), lifetime: _shot.Lifetime, origin: origin, id: _projectileIds.Next());
            ResolveHit(projectile);
            break;
        }
    }

    private void ResolveHit(Bullet projectile)
    {
        var direction = MathF.Sign(projectile.Velocity.X);
        var hit = _combat.TryDamageFirst(projectile.WorldObject, _ownerFaction,
            _targetLayer, damage: _shot.Damage, direction < 0 ? static _ => new(-450f, 140f) : static _ => new(450f, 140f));
        if (!hit)
        {
            hit = _collision.Overlap(projectile.WorldObject, _overlaps,
                _worldLayer, includeSensors: false) > 0;
        }

        if (hit)
        {
            projectile.Deactivate();
            _impact(projectile.WorldObject.Position, projectile.Id);
        }
    }

    public void Reset()
    {
        foreach (var projectile in _bullets) projectile.Deactivate();
    }
}
