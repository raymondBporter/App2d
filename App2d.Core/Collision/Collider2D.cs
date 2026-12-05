using App2d.Core.Spatial;
using App2d.Core.Validation;
namespace App2d.Core.Collision;

public sealed class Collider2D
{
    private ColliderMobility2D _mobility;
    private bool _isEnabled = true;

    internal Collider2D(CollisionSystem2D system, int id, SpatialObject2D worldObject, ColliderMobility2D mobility)
    {
        System = system;
        Id = id;
        WorldObject = Ensure.RequireNotNull(worldObject);
        _mobility = mobility;
        WorldObject.Transform.Changed += HandleTransformChanged;
    }

    internal CollisionSystem2D System { get; }
    /// <summary>Its number in the broad phase its mobility puts it in, or -1 while it is in none (disabled, or not yet synchronized).</summary>
    internal int Proxy { get; set; } = -1;
    /// <summary>Whether the system already has it down to bring its broad phase up to date.</summary>
    internal bool IsSyncPending { get; set; }
    internal bool IsDetached { get; private set; }
    public int Id { get; }
    public SpatialObject2D WorldObject { get; }
    public ColliderMobility2D Mobility
    {
        get => _mobility;
        set
        {
            if (_mobility == value)
            {
                return;
            }

            var previous = _mobility;
            _mobility = value;
            System.OnMobilityChanged(this, previous);
        }
    }
    /// <summary>A disabled collider is in no broad phase: no query and no contact pass finds it.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value)
            {
                return;
            }

            _isEnabled = value;
            System.OnChanged(this);
        }
    }
    public bool IsSensor { get; set; }
    public uint CollisionLayer { get; set; } = 1u;
    public uint CollisionMask { get; set; } = uint.MaxValue;
    /// <summary>Owning gameplay entity, or None for unowned terrain/geometry.</summary>
    public EntityId2D EntityId { get; set; }
    public object? UserData { get; set; }

    public bool CanCollideWith(Collider2D other) =>
        IsEnabled && other.IsEnabled &&
        (CollisionMask & other.CollisionLayer) != 0u &&
        (other.CollisionMask & CollisionLayer) != 0u;

    internal void Detach()
    {
        IsDetached = true;
        WorldObject.Transform.Changed -= HandleTransformChanged;
    }

    private void HandleTransformChanged() => System.OnChanged(this);
}
