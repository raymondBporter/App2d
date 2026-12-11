using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Combat;
using System.Collections.Immutable;

namespace App2d.Simulation.Player;

/// <summary>One kind of thing the player shoots: what a shot is, the barrel it leaves by and the name each one flies under.</summary>
internal sealed class PlayerProjectiles
{
    internal readonly record struct Shot(Vector2f Size, float Speed, float Lifetime, int Damage, float Gravity = 0, float Loft = 0);
    private readonly Shot _shot;
    private readonly CollisionSystem2D _collision;
    private readonly CollisionMask _worldLayer;
    private readonly Action<Vector2f, EntityId2D> _impact;
    private readonly EntityIdSequence2D _projectileIds;
    private readonly Bullets _bullets;
    private readonly List<CollisionOverlap2D> _overlaps = [];

    public PlayerProjectiles(EntityIdAllocator2D ids, CollisionSystem2D collision, EntityId2D owner, CollisionMask worldLayer, Shot shot, Action<Vector2f, EntityId2D> impact)
    {
        _projectileIds = new(ids, 1 << 20);
        _collision = collision;
        _worldLayer = worldLayer;
        _shot = shot;
        _impact = impact;
        _bullets = new(collision, owner, Faction.Player, static (bullet, _) => new(bullet.Velocity.X < 0 ? -450f : 450f, 140f), (bullet, _) => _impact(bullet.Position, bullet.Id));
    }

    /// <summary>The shots in flight, oldest first.</summary>
    public IReadOnlyList<Bullet> Flying => _bullets.Flying;

    /// <summary>The shots in flight, for drawing them. Asked every tick, so with none in flight it allocates nothing.</summary>
    public ImmutableArray<BulletState> Capture()
    {
        var flying = _bullets.Flying;
        if (flying.Count == 0)
        {
            return [];
        }

        var states = ImmutableArray.CreateBuilder<BulletState>(flying.Count);
        for (var i = 0; i < flying.Count; i++)
        {
            var bullet = flying[i];
            states.Add(new(bullet.Id, bullet.Position, bullet.Velocity, bullet.Origin));
        }

        return states.MoveToImmutable();
    }

    /// <summary>Adds the hit box of every shot in flight.</summary>
    public void AppendActiveHitboxes(List<Collider2D> hitboxes)
    {
        var flying = _bullets.Flying;
        for (var i = 0; i < flying.Count; i++) hitboxes.Add(flying[i].Collider);
    }

    public void Update(float deltaSeconds) => _bullets.Advance(deltaSeconds);

    public void Launch(Vector2f owner, Vector2f origin, float direction)
    {
        // Never spawn a projectile beyond a thin wall intersecting the barrel.
        var offset = origin - owner;
        var barrelShape = AxisAlignedRectangle2D.FromSize(Math.Abs(offset.X) + _shot.Size.X, 4);
        var barrelPose = Similarity2D.FromTranslation(owner + new Vector2f(offset.X * .5f, offset.Y));
        if (_collision.Overlap(barrelShape, barrelPose, _overlaps, _worldLayer, includeSensors: false) > 0)
        {
            _impact(origin, EntityId2D.None);
            return;
        }

        _bullets.Launch(origin + new Vector2f(direction * _shot.Size.X * 0.5f, 0f), new Vector2f(direction * _shot.Speed, _shot.Loft), _shot.Size, _shot.Lifetime, _shot.Damage, _shot.Gravity, origin, _projectileIds.Next());
    }

    public void Reset() => _bullets.Clear();
}
