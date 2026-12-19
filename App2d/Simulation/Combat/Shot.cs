using App2d.Core;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Validation;

namespace App2d.Simulation.Combat;

/// <summary>
/// Something shot or thrown, in flight: an arrow, a rock, a spell. It is an attack collider like any other, so
/// <see cref="Combat"/> lands it on whatever it touches; all it adds is that it flies and that it ends when it lands.
/// </summary>
public sealed class Shot
{
    internal Shot(Collider2D collider, Vector2f size)
    {
        Collider = collider;
        Size = size;
    }

    public Collider2D Collider { get; }
    public Attack Attack => (Attack)Collider.UserData!;
    public Vector2f Size { get; }
    public EntityId2D Id { get; internal set; }
    public Vector2f Position => Collider.Position;
    /// <summary>Where it was shot from.</summary>
    public Vector2f Origin { get; internal set; }
    public Vector2f Velocity { get; internal set; }
    /// <summary>How fast it falls, in units per second squared.</summary>
    public float Gravity { get; internal set; }
    public float RemainingLifetime { get; internal set; }
    /// <summary>It flies point first, turned the way it goes.</summary>
    public bool Pointed { get; internal set; }
    /// <summary>The thing itself, drawn as it flies, and the world units it is drawn at per unit of its own.</summary>
    public CharacterPart? Part { get; internal set; }
    public float Scale { get; internal set; } = 1;
    public Player.WeaponId Weapon { get; internal set; }
    public bool IsActive => Collider.IsEnabled;
}

/// <summary>
/// The shots of one shooter: launches them, flies them and tells the shooter where each one ended. A shot stops at the
/// first thing it lands on, an enemy of its side or the world; one that lands on nothing ends when its time runs out.
/// </summary>
public sealed class Shots(CollisionSystem2D collision, EntityId2D owner, Faction side, Func<Shot, ICombatant, Vector2f> knockback, Action<Shot, AttackLanding> landed)
{
    private readonly List<Shot> _all = [];
    private readonly List<Shot> _flying = [];

    /// <summary>The shots in flight, oldest first.</summary>
    public IReadOnlyList<Shot> Flying => _flying;

    /// <summary>Launches a projectile whose lengths are <paramref name="scale"/> world units each. The velocity is in world units.</summary>
    public Shot Launch(Projectile projectile, float scale, Vector2f position, Vector2f velocity, Vector2f? origin = null, EntityId2D id = default, Player.WeaponId weapon = default)
    {
        var shot = Launch(position, velocity, projectile.Size * scale, projectile.Lifetime, projectile.Strike.Damage, projectile.Gravity * scale, origin, id, projectile.Pointed);
        shot.Part = projectile.Part;
        shot.Scale = scale;
        shot.Weapon = weapon;
        shot.Attack.Weapon = weapon;
        return shot;
    }

    public Shot Launch(Vector2f position, Vector2f velocity, Vector2f size, float lifetime, int damage, float gravity = 0, Vector2f? origin = null, EntityId2D id = default, bool pointed = false)
    {
        Ensure.Positive(lifetime);
        var shot = _all.FirstOrDefault(spare => !spare.IsActive && spare.Size == size) ?? Create(size);
        shot.Collider.Position = position;
        shot.Id = id;
        shot.Origin = origin ?? position;
        shot.Velocity = velocity;
        shot.Gravity = gravity;
        shot.RemainingLifetime = lifetime;
        shot.Pointed = pointed;
        shot.Part = null;
        shot.Scale = 1;
        shot.Weapon = default;
        shot.Attack.Sequence++;
        shot.Attack.Damage = damage;
        shot.Attack.Weapon = default;
        shot.Attack.From = shot.Origin;
        shot.Collider.IsEnabled = true;
        _flying.Add(shot);
        return shot;
    }

    /// <summary>Flies every shot one step and ends those whose time has run out.</summary>
    public void Advance(float deltaSeconds)
    {
        foreach (var shot in _flying)
        {
            var drop = new Vector2f(0, shot.Gravity * deltaSeconds);
            shot.Collider.Position += (shot.Velocity - drop * .5f) * deltaSeconds;
            shot.Velocity -= drop;
            shot.RemainingLifetime -= deltaSeconds;
            if (shot.RemainingLifetime <= 0f)
            {
                shot.Collider.IsEnabled = false;
            }
        }

        _flying.RemoveAll(static shot => !shot.IsActive);
    }

    /// <summary>Ends every shot in flight without it landing on anything.</summary>
    public void Clear()
    {
        foreach (var shot in _flying)
        {
            shot.Collider.IsEnabled = false;
        }

        _flying.Clear();
    }

    private Shot Create(Vector2f size)
    {
        var collider = collision.AddCollider(AxisAlignedRectangle2D.FromSize(size), ColliderMobility2D.Dynamic);
        collider.IsSensor = true;
        collider.IsEnabled = false;
        collider.EntityId = owner;
        collider.CollisionLayer = Layers.Attack(side);
        collider.CollisionMask = Layers.Targets(side).With(Layers.World);
        var shot = new Shot(collider, size);
        collider.UserData = new Attack(owner, side)
        {
            Knockback = target => knockback(shot, target),
            Landed = landing =>
            {
                collider.IsEnabled = false;
                _flying.Remove(shot);
                landed(shot, landing);
            }
        };
        _all.Add(shot);
        return shot;
    }
}
