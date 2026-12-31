using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Combat;
using System.Collections.Immutable;

namespace App2d.Simulation.Player;

/// <summary>
/// Weapon shots and spell projectiles, including spells cast by enemies. A projectile's lengths are
/// <paramref name="scale"/> world units each. One that lands, or cannot leave because a wall is in the way, is reported with
/// where and whether it was pointed.
/// </summary>
internal sealed class PlayerShots(CollisionSystem2D collision, EntityId2D owner, CollisionMask worldLayer, float scale, Action<Vector2f, bool, WeaponId, AttackLanding?> landed, Faction faction)
{
    public PlayerShots(CollisionSystem2D collision, EntityId2D owner, CollisionMask worldLayer, float scale, Action<Vector2f, bool, AttackLanding?> landed, Faction faction)
        : this(collision, owner, worldLayer, scale, (position, pointed, _, contact) => landed(position, pointed, contact), faction)
    {
    }

    private readonly Shots _shots = new(collision, owner, faction, static (shot, _) => new(shot.Velocity.X < 0 ? -450f : 450f, 140f),
        (shot, contact) => landed(shot.Position, shot.Pointed, shot.Weapon, contact));
    private readonly List<CollisionOverlap2D> _overlaps = [];

    /// <summary>The shots in flight, oldest first.</summary>
    public IReadOnlyList<Shot> Flying => _shots.Flying;

    /// <summary>The shots in flight, for drawing them. Asked every tick, so with none in flight it allocates nothing.</summary>
    public ImmutableArray<ShotState> Capture()
    {
        var flying = _shots.Flying;
        if (flying.Count == 0)
        {
            return [];
        }

        var states = ImmutableArray.CreateBuilder<ShotState>(flying.Count);
        for (var i = 0; i < flying.Count; i++)
        {
            var shot = flying[i];
            states.Add(new(shot.Position, shot.Velocity, shot.Origin));
        }

        return states.MoveToImmutable();
    }

    /// <summary>Adds the hit box of every shot in flight.</summary>
    public void AppendActiveHitboxes(List<Collider2D> hitboxes)
    {
        var flying = _shots.Flying;
        for (var i = 0; i < flying.Count; i++) hitboxes.Add(flying[i].Collider);
    }

    public void Update(float deltaSeconds) => _shots.Advance(deltaSeconds);

    /// <summary>Launch from a position already checked for clearance, with a velocity in world units.</summary>
    public void Launch(Projectile projectile, Vector2f position, Vector2f velocity) =>
        _shots.Launch(projectile, scale, position, velocity);

    /// <summary>Launches a projectile from <paramref name="origin"/> the way the player faces, at its speed and rising by its loft.</summary>
    public Shot? Launch(Projectile projectile, Vector2f owner, Vector2f origin, float direction, WeaponId weapon = default)
    {
        // Nothing starts its flight beyond a thin wall the reach to the launch point crosses.
        var length = projectile.Size.X * scale;
        var offset = origin - owner;
        var reach = AxisAlignedRectangle2D.FromSize(Math.Abs(offset.X) + length, 4);
        var reachPose = Similarity2D.FromTranslation(owner + new Vector2f(offset.X * .5f, offset.Y));
        if (collision.Overlap(reach, reachPose, _overlaps, worldLayer, includeSensors: false) > 0)
        {
            landed(origin, projectile.Pointed, weapon, null);
            return null;
        }

        return _shots.Launch(projectile, scale, origin + new Vector2f(direction * length * 0.5f, 0f), new Vector2f(direction * projectile.Speed, projectile.Loft) * scale, origin, weapon);
    }

    public void Reset() => _shots.Clear();
}
