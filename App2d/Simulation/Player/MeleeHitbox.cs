using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Physics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

/// <summary>Places the contact from this step on a reusable collider, even when the next action has begun.</summary>
internal sealed class MeleeHitbox
{
    private readonly CollisionSystem2D _collision;
    private readonly RigidBody2D _ownerBody;
    private Vector2f _knockback;
    private readonly Attack _strike;
    // One collider per hit box shape a swing can have, made the first time that swing does damage.
    private readonly Dictionary<Shape2D, Collider2D> _hitboxes = [with(ReferenceEqualityComparer.Instance)];
    public Collider2D? Active { get; private set; }

    public MeleeHitbox(CollisionSystem2D collision, RigidBody2D ownerBody, Faction faction, Action landed)
    {
        _collision = Ensure.RequireNotNull(collision);
        _ownerBody = Ensure.RequireNotNull(ownerBody);
        _strike = new(ownerBody.EntityId, faction, new HitLedger())
        {
            Knockback = _ => _knockback,
            Landed = _ => landed()
        };
    }

    public void Sync(AttackPlayback.Contact? contact)
    {
        if (contact is not { } hit)
        {
            if (Active is not null) Active.IsEnabled = false;
            Active = null;
            return;
        }

        var profile = hit.Profile;
        if (!_hitboxes.TryGetValue(profile.Shape, out var live))
        {
            live = _collision.AddCollider(profile.Shape, ColliderMobility2D.Dynamic);
            live.IsSensor = true;
            live.EntityId = _strike.Attacker;
            live.CollisionLayer = Layers.Attack(_strike.Faction);
            live.CollisionMask = Layers.Targets(_strike.Faction);
            live.UserData = _strike;
            _hitboxes.Add(profile.Shape, live);
        }
        var owner = Similarity2D.FromTranslation(_ownerBody.Position, hit.Facing < 0);
        live.Pose = owner.WithTranslation(owner.TransformPoint(profile.Offset));
        _strike.Sequence = hit.Sequence;
        _strike.Group = profile.Group;
        _strike.Damage = WeaponCatalog.Get(profile.Weapon).Damage;
        _strike.Impact = profile.Impact;
        _strike.From = _ownerBody.Position;
        var down = profile.Kind == AttackKind.Downward;
        _knockback = down ? new(0, -285f) : new(hit.Facing * 520f, 285f);
        _strike.Direction = down ? new(0, -1) : new(hit.Facing, 0);
        if (Active is not null && Active != live) Active.IsEnabled = false;
        live.IsEnabled = true;
        Active = live;
    }
}
