using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Spatial;
using App2d.Core.Validation;

namespace App2d.Simulation.Combat;

/// <summary>
/// Something shot or thrown, in flight: an arrow, a rock, a spell. It is an attack collider like any other, so
/// <see cref="Combat"/> lands it on whatever it touches; all it adds is that it flies and that it ends when it lands.
/// </summary>
public sealed class Bullet
{
    internal Bullet(Collider2D collider, Vector2f size)
    {
        Collider = collider;
        Size = size;
    }

    internal Collider2D Collider { get; }
    public Attack Attack => (Attack)Collider.UserData!;
    public SpatialObject2D WorldObject => Collider.WorldObject;
    public Vector2f Size { get; }
    public EntityId2D Id { get; internal set; }
    public Vector2f Position => WorldObject.Position;
    /// <summary>Where it was shot from.</summary>
    public Vector2f Origin { get; internal set; }
    public Vector2f Velocity { get; internal set; }
    /// <summary>How fast it falls, in units per second squared.</summary>
    public float Gravity { get; internal set; }
    public float RemainingLifetime { get; internal set; }
    /// <summary>Drawn pointing the way it flies.</summary>
    public bool IsArrow { get; internal set; }
    public bool IsActive => Collider.IsEnabled;
}

/// <summary>
/// The shots of one shooter: launches them, flies them and tells the shooter where each one ended. A shot stops at the
/// first thing it lands on, an enemy of its side or the world; one that lands on nothing ends when its time runs out.
/// </summary>
public sealed class Bullets(CollisionSystem2D collision, EntityId2D owner, Faction side, Func<Bullet, ICombatant, Vector2f> knockback, Action<Bullet, AttackLanding> landed)
{
    private readonly List<Bullet> _all = [];
    private readonly List<Bullet> _flying = [];

    /// <summary>The shots in flight, oldest first.</summary>
    public IReadOnlyList<Bullet> Flying => _flying;

    public Bullet Launch(Vector2f position, Vector2f velocity, Vector2f size, float lifetime, int damage, float gravity = 0, Vector2f? origin = null, EntityId2D id = default, bool isArrow = false)
    {
        Ensure.Positive(lifetime);
        var bullet = _all.FirstOrDefault(spare => !spare.IsActive && spare.Size == size) ?? Create(size);
        bullet.WorldObject.Position = position;
        bullet.Id = id;
        bullet.Origin = origin ?? position;
        bullet.Velocity = velocity;
        bullet.Gravity = gravity;
        bullet.RemainingLifetime = lifetime;
        bullet.IsArrow = isArrow;
        bullet.Attack.Sequence++;
        bullet.Attack.Damage = damage;
        bullet.Attack.From = bullet.Origin;
        bullet.Collider.IsEnabled = true;
        _flying.Add(bullet);
        return bullet;
    }

    /// <summary>Flies every shot one step and ends those whose time has run out.</summary>
    public void Advance(float deltaSeconds)
    {
        foreach (var bullet in _flying)
        {
            var drop = new Vector2f(0, bullet.Gravity * deltaSeconds);
            bullet.WorldObject.Position += (bullet.Velocity - drop * .5f) * deltaSeconds;
            bullet.Velocity -= drop;
            bullet.RemainingLifetime -= deltaSeconds;
            if (bullet.RemainingLifetime <= 0f)
            {
                bullet.Collider.IsEnabled = false;
            }
        }

        _flying.RemoveAll(static bullet => !bullet.IsActive);
    }

    /// <summary>Ends every shot in flight without it landing on anything.</summary>
    public void Clear()
    {
        foreach (var bullet in _flying)
        {
            bullet.Collider.IsEnabled = false;
        }

        _flying.Clear();
    }

    private Bullet Create(Vector2f size)
    {
        var collider = collision.AddCollider(new SpatialObject2D(AxisAlignedRectangle2D.Builder.CreateFromSize(size)), ColliderMobility2D.Dynamic);
        collider.IsSensor = true;
        collider.IsEnabled = false;
        collider.EntityId = owner;
        collider.CollisionLayer = Layers.Attack(side);
        collider.CollisionMask = Layers.Targets(side).With(Layers.World);
        var bullet = new Bullet(collider, size);
        collider.UserData = new Attack(owner, side)
        {
            Knockback = target => knockback(bullet, target),
            Landed = landing =>
            {
                collider.IsEnabled = false;
                _flying.Remove(bullet);
                landed(bullet, landing);
            }
        };
        _all.Add(bullet);
        return bullet;
    }
}
