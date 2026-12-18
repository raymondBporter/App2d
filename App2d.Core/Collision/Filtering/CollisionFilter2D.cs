using App2d.Core.Validation;

namespace App2d.Core.Collision.Filtering;

/// <summary>
/// Composable collider filter combining layer masks, filter flags, and optional per-collider, initiator, and pair callbacks.
/// Works both as an <see cref="IPairFilter2D{T}"/> for contact passes and as a spatial query filter.
/// </summary>
public sealed record CollisionFilter2D : IPairFilter2D<Collider2D>
{
    public static CollisionFilter2D All { get; } = new();

    /// <summary>Layers an eligible collider must belong to (at least one shared bit).</summary>
    public CollisionMask LayerMask { get; init; } = CollisionMask.All;

    /// <summary>Optional target layers that an eligible collider's <see cref="Collider2D.CollisionMask"/> must accept.</summary>
    public CollisionMask? QueryLayer { get; init; }

    /// <summary>In contact passes, at least one collider in each pair must belong to one of these layers.</summary>
    public CollisionMask InitiatorLayers { get; init; } = CollisionMask.All;

    /// <summary>Declarative exclusions (sensors, solids, static/dynamic mobility, or same-entity pairs).</summary>
    public CollisionFilterFlags2D Flags { get; init; }

    /// <summary>Whether contact pair tests also enforce <see cref="Collider2D.CanCollideWith"/> mutual layer/mask matching.</summary>
    public bool UseColliderMasks { get; init; } = true;

    /// <summary>Optional single collider excluded from results.</summary>
    public Collider2D? Excluded { get; init; }

    /// <summary>Optional per-collider eligibility callback evaluated before broad-phase queries.</summary>
    public Func<Collider2D, bool>? Include { get; init; }

    /// <summary>Optional initiator callback: at least one collider in each contact pair must satisfy it.</summary>
    public Func<Collider2D, bool>? Initiator { get; init; }

    /// <summary>Optional symmetric pair predicate evaluated before narrow-phase contact tests.</summary>
    public Func<Collider2D, Collider2D, bool>? Pair { get; init; }

    /// <summary>Whether <paramref name="collider"/> passes all single-collider query criteria.</summary>
    public bool MatchesQuery(Collider2D collider)
    {
        Ensure.NotNull(collider);
        return MatchesCore(collider);
    }

    public bool ShouldInclude(Collider2D item) =>
        MatchesCore(item) && (!UseColliderMasks || (!item.CollisionLayer.IsEmpty && !item.CollisionMask.IsEmpty));

    public bool CanInitiate(Collider2D item) =>
        InitiatorLayers.Overlaps(item.CollisionLayer) && (Initiator?.Invoke(item) != false);

    public bool ShouldTest(Collider2D first, Collider2D second) =>
        ShouldInclude(first) &&
        ShouldInclude(second) &&
        (CanInitiate(first) || CanInitiate(second)) &&
        (!UseColliderMasks || first.CanCollideWith(second)) &&
        ((Flags & CollisionFilterFlags2D.IgnoreSameEntity) == 0 || !first.EntityId.IsValid || first.EntityId != second.EntityId) &&
        (Pair?.Invoke(first, second) != false);

    private bool MatchesCore(Collider2D item) =>
        item.IsEnabled &&
        !ReferenceEquals(item, Excluded) &&
        LayerMask.Overlaps(item.CollisionLayer) &&
        (QueryLayer is not { } queryLayer || item.CollisionMask.Overlaps(queryLayer)) &&
        ((Flags & CollisionFilterFlags2D.ExcludeSensors) == 0 || !item.IsSensor) &&
        ((Flags & CollisionFilterFlags2D.ExcludeSolids) == 0 || item.IsSensor) &&
        ((Flags & CollisionFilterFlags2D.ExcludeStatic) == 0 || item.Mobility != ColliderMobility2D.Static) &&
        ((Flags & CollisionFilterFlags2D.ExcludeDynamic) == 0 || item.Mobility != ColliderMobility2D.Dynamic) &&
        (Include?.Invoke(item) != false);
}
