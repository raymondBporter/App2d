using App2d.Core;
using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Spatial;
using App2d.Core.Validation;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Enemies;

/// <summary>One character's own copy of one of its colliders, registered in the collision system. It is made once and then only moved.</summary>
public sealed class PlacedCollider
{
    internal PlacedCollider(CharacterCollider definition, int index, Collider2D collider)
    {
        Definition = definition;
        Index = index;
        Collider = collider;
    }

    public CharacterCollider Definition { get; }
    /// <summary>Its place in the character's list of colliders.</summary>
    public int Index { get; }
    public Collider2D Collider { get; }
    /// <summary>What it does to what it touches, when it is an attack collider.</summary>
    public Attack? Attack => Collider.UserData as Attack;
    public SpatialObject2D Object => Collider.WorldObject;
    public string Name => Definition.Name;
    public ColliderUse Use => Definition.Use;
    public bool Enabled => Collider.IsEnabled;
    public Rect2f Bounds => Object.WorldBounds;

    internal void Place(Similarity2D pose)
    {
        var transform = Object.Transform;
        var mirrored = pose.IsMirrored;
        var rotation = (mirrored ? -pose.XAxis : pose.XAxis).AngleRadians;
        var scale = new Vector2f(mirrored ? -pose.Scale : pose.Scale, pose.Scale);
        if (transform.Position != pose.Translation) transform.Position = pose.Translation;
        if (transform.Rotation != rotation) transform.Rotation = rotation;
        if (transform.Scale != scale) transform.Scale = scale;
    }

    internal void SetEnabled(bool enabled) => Collider.IsEnabled = enabled;
}

/// <summary>
/// The colliders of one enemy character in the world. They are registered once when the character appears, and
/// <see cref="Sync"/> moves and enables them from its pose every step. Each is a sensor on the layer its use gives it: where
/// it can be hurt and its guard on the layers the other side's attacks meet, its attack colliders on its own side's attack
/// layer, each carrying the <see cref="Attack"/> that <see cref="Combat"/> lands. A trigger is on no layer and meets nothing.
/// </summary>
public sealed class CharacterColliders
{
    private readonly List<PlacedCollider> _all = [];
    private bool _active = true;

    /// <param name="scale">Turns the skeleton's units into the collision system's.</param>
    /// <param name="prepare">Fills in what every attack of this character shares: its knockback and what happens when it lands.</param>
    public CharacterColliders(Combatant character, CollisionSystem2D system, EntityId2D owner, float scale = 1, Action<Attack>? prepare = null)
    {
        Ensure.Positive(scale);
        Character = character;
        Owner = owner;
        Scale = scale;
        foreach (var definition in character.Colliders)
        {
            var collider = system.AddCollider(new SpatialObject2D(definition.Shape), ColliderMobility2D.Dynamic);
            collider.IsSensor = true;
            collider.EntityId = owner;
            collider.IsEnabled = false;
            (collider.CollisionLayer, collider.CollisionMask) = definition.Use switch
            {
                ColliderUse.Hurt => (Layers.EnemyHurt, Layers.PlayerAttack),
                ColliderUse.Guard => (Layers.EnemyGuard, Layers.PlayerAttack),
                ColliderUse.Attack => (Layers.EnemyAttack, Layers.Targets(Faction.Enemy)),
                _ => (CollisionMask.None, CollisionMask.None),
            };
            if (definition.Use == ColliderUse.Attack)
            {
                // One ledger for the whole character: an action's hit group lands once however many of its colliders carry it.
                var attack = new Attack(owner, Faction.Enemy, Ledger);
                prepare?.Invoke(attack);
                collider.UserData = attack;
            }

            _all.Add(new(definition, _all.Count, collider));
        }
    }

    public Combatant Character { get; }
    public EntityId2D Owner { get; }
    public float Scale { get; }
    public HitLedger Ledger { get; } = new();

    public PlacedCollider? Find(string name) => _all.FirstOrDefault(c => c.Name == name);
    /// <summary>The placed copy of the character's collider at an index.</summary>
    public PlacedCollider At(int index) => _all[index];

    /// <summary>
    /// Places every collider from the pose and sets which are on for this step: an attack collider while one of the action's
    /// hits is open on it, carrying that hit; the guard by <paramref name="guardUp"/>; the rest by the character being alive.
    /// </summary>
    /// <param name="sequence">Which play of the action the open hits belong to.</param>
    /// <param name="from">Where the character's blows come from, for a guard deciding whether it faces them.</param>
    public void Sync(CharacterPose pose, List<HitWindow>? activeHits, int sequence, Vector2f from, bool alive, bool guardUp = true)
    {
        foreach (var placed in _all)
        {
            placed.Place(placed.Definition.Place(pose, Scale));
            // Every enemy does this every tick, so the hit is looked up without a query that would allocate.
            HitWindow? hit = null;
            if (placed.Use == ColliderUse.Attack && alive && activeHits is not null)
            {
                foreach (var open in activeHits)
                {
                    if (open.Collider == placed.Index)
                    {
                        hit = open;
                        break;
                    }
                }
            }

            if (hit is not null && placed.Attack is { } attack)
            {
                attack.Sequence = sequence;
                attack.Group = hit.Group;
                attack.Damage = hit.Strike.Damage;
                attack.Sound = hit.Strike.Sound;
                attack.From = from;
            }

            placed.SetEnabled(_active && placed.Use switch
            {
                ColliderUse.Attack => hit is not null,
                ColliderUse.Guard => alive && guardUp,
                _ => alive,
            });
        }
    }

    /// <summary>Off, the colliders stay registered but disabled until the next <see cref="Sync"/>.</summary>
    public void SetActive(bool active)
    {
        _active = active;
        if (!active)
        {
            foreach (var placed in _all) placed.SetEnabled(false);
        }
    }
}
