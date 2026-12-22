using App2d.Core.Collision.BroadPhase;
using App2d.Core.Collision.Filtering;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Contacts;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Collision;

/// <summary>
/// The colliders of a world, and the questions asked of them: what a rectangle, shape or ray reaches, and which colliders
/// touch each other this step.
/// <para>
/// Colliders are kept in two sets by <see cref="Collider2D.Mobility"/>, each in a broad phase of its own, so each set can
/// use the structure that suits how it behaves and either can be swapped for another to compare. Contacts are found
/// between a dynamic collider and a static one and between two dynamic ones; two static colliders never make a pair. A
/// disabled collider is in neither set.
/// </para>
/// <para>
/// The broad phases only narrow things down by rectangle. Layers, masks, sensors and the pair filter are applied here, and
/// everything handed back is in collider ID order, so the outcome is the same whichever broad phases are plugged in.
/// </para>
/// </summary>
public sealed class CollisionSystem2D(IBroadPhase2D<Collider2D> staticBroadPhase, IBroadPhase2D<Collider2D> dynamicBroadPhase)
{
    private static readonly Comparison<Collider2D> ById = static (first, second) => first.Id.CompareTo(second.Id);
    private static readonly Comparison<BroadPhasePair2D<Collider2D>> ByIds = static (first, second) =>
        first.First.Id != second.First.Id ? first.First.Id.CompareTo(second.First.Id) : first.Second.Id.CompareTo(second.Second.Id);

    private readonly List<Collider2D> _colliders = [];
    private readonly List<Collider2D> _dynamicColliders = [];
    private readonly List<Collider2D> _pending = [];
    private readonly List<Collider2D> _eligibleDynamics = [];
    private readonly List<Collider2D> _mutualDynamics = [];
    private readonly List<Collider2D> _dynamicInitiators = [];
    private readonly List<BroadPhasePair2D<Collider2D>> _broadPairs = [];
    private readonly List<BroadPhasePair2D<Collider2D>> _candidatePairs = [];
    private readonly List<Collider2D> _queryCandidates = [];
    private readonly CombinedPairFilter _combinedFilter = new();
    private IBroadPhase2D<Collider2D> _staticBroadPhase = RequireUnused(staticBroadPhase, null);
    private IBroadPhase2D<Collider2D> _dynamicBroadPhase = RequireUnused(dynamicBroadPhase, staticBroadPhase);
    private CollisionMask _staticLayers, _staticMasks, _dynamicLayers, _dynamicMasks;
    private bool _layersDirty = true;
    private int _filterStamp;
    private int _nextColliderId = 1;

    /// <summary>A grid for each set: quick to query, and cheap for the things that barely move.</summary>
    public CollisionSystem2D() : this(new GridBroadPhase2D<Collider2D>(), new GridBroadPhase2D<Collider2D>())
    {
    }

    public IReadOnlyList<Collider2D> Colliders => _colliders;
    public IPairFilter2D<Collider2D> PairFilter { get; set; } = new DefaultColliderPairFilter2D();
    public ICollisionContactProvider2D ContactProvider { get; set; } = new ShapeCollisionContactProvider2D();
    public int LastCandidatePairCount { get; private set; }
    public int LastNarrowPhaseTestCount { get; private set; }
    public int LastBoundsQueryCandidateCount { get; private set; }

    /// <summary>Where the static colliders are kept. Setting it moves them all into the new one, which must be empty.</summary>
    public IBroadPhase2D<Collider2D> StaticBroadPhase
    {
        get => _staticBroadPhase;
        set => Replace(ref _staticBroadPhase, RequireUnused(value, _dynamicBroadPhase), ColliderMobility2D.Static);
    }

    /// <summary>Where the dynamic colliders are kept. Setting it moves them all into the new one, which must be empty.</summary>
    public IBroadPhase2D<Collider2D> DynamicBroadPhase
    {
        get => _dynamicBroadPhase;
        set => Replace(ref _dynamicBroadPhase, RequireUnused(value, _staticBroadPhase), ColliderMobility2D.Dynamic);
    }

    public Collider2D AddCollider(Shape2D shape, ColliderMobility2D mobility = ColliderMobility2D.Static, int? restoredId = null) =>
        AddCollider(shape, Similarity2D.Identity, mobility, restoredId);

    public Collider2D AddCollider(Shape2D shape, Similarity2D pose, ColliderMobility2D mobility = ColliderMobility2D.Static, int? restoredId = null)
    {
        Ensure.NotNull(shape);
        pose.Validate();
        var id = restoredId ?? _nextColliderId;
        Ensure.ThrowIf(id <= 0 || id == int.MaxValue || (restoredId.HasValue && _colliders.Any(c => c.Id == id)), "Invalid or duplicate collider ID.");
        _nextColliderId = Math.Max(_nextColliderId, id + 1);
        var collider = new Collider2D(this, id, shape, pose, mobility);
        _colliders.Add(collider);
        if (mobility == ColliderMobility2D.Dynamic)
        {
            _dynamicColliders.Add(collider);
        }

        _layersDirty = true;
        OnChanged(collider);
        return collider;
    }

    public bool RemoveCollider(Collider2D collider)
    {
        RequireOwned(collider);
        // From the end, where the terrain that comes and goes is. Before it are the colliders of every enemy of the world, which are thousands.
        var index = _colliders.LastIndexOf(collider);
        if (index < 0)
        {
            return false;
        }

        _colliders.RemoveAt(index);
        if (collider.Mobility == ColliderMobility2D.Dynamic)
        {
            _dynamicColliders.Remove(collider);
        }

        _layersDirty = true;
        Withdraw(collider, collider.Mobility);
        collider.Detach();
        return true;
    }

    /// <summary>
    /// Every pair of touching colliders the filters allow, with its contact: each dynamic collider against the static ones
    /// it reaches, then the dynamic ones against each other. A dynamic collider comes first in a pair with a static one;
    /// of two dynamic ones the lower ID comes first.
    /// </summary>
    public void CollectContacts(List<CollisionPair2D> contacts, IPairFilter2D<Collider2D>? additionalFilter = null)
    {
        Ensure.NotNull(contacts);
        contacts.Clear();
        _candidatePairs.Clear();
        Synchronize();
        EnsureLayerUnions();
        _combinedFilter.Primary = PairFilter;
        _combinedFilter.Additional = additionalFilter;

        var usesLayerMasks = EnforcesColliderMasks(PairFilter) || EnforcesColliderMasks(additionalFilter);
        var checkStatic = _staticBroadPhase.Count > 0 &&
            !ExcludesMobility(PairFilter, ColliderMobility2D.Static) &&
            !ExcludesMobility(additionalFilter, ColliderMobility2D.Static) &&
            (!usesLayerMasks || (!_staticLayers.IsEmpty && !_staticMasks.IsEmpty));
        var staticMayInitiatePrimary = !_staticLayers.IsEmpty && _staticLayers.Overlaps(InitiatorLayersOf(PairFilter));
        var staticMayInitiateAdditional = additionalFilter is null || (!_staticLayers.IsEmpty && _staticLayers.Overlaps(InitiatorLayersOf(additionalFilter)));

        _eligibleDynamics.Clear();
        var dynLayers = CollisionMask.None;
        var dynMasks = CollisionMask.None;

        foreach (var first in _dynamicColliders)
        {
            if (!first.IsEnabled || !_combinedFilter.ShouldInclude(first))
            {
                continue;
            }

            _eligibleDynamics.Add(first);
            dynLayers |= first.CollisionLayer;
            dynMasks |= first.CollisionMask;

            if (!checkStatic ||
                (usesLayerMasks && (!first.CollisionMask.Overlaps(_staticLayers) || !first.CollisionLayer.Overlaps(_staticMasks))) ||
                (!staticMayInitiatePrimary && !PairFilter.CanInitiate(first)) ||
                (additionalFilter is not null && !staticMayInitiateAdditional && !additionalFilter.CanInitiate(first)))
            {
                continue;
            }

            _queryCandidates.Clear();
            _staticBroadPhase.Query(first.WorldBounds, _queryCandidates);
            foreach (var second in _queryCandidates)
            {
                if (_combinedFilter.ShouldTest(first, second))
                {
                    _candidatePairs.Add(new(first, second));
                }
            }
        }

        CollectDynamicCandidatePairs(additionalFilter, usesLayerMasks, dynLayers, dynMasks);

        // Whoever resolves the contacts does it in this order, so it must not depend on how a broad phase walks its items.
        _candidatePairs.Sort(ByIds);
        LastCandidatePairCount = _candidatePairs.Count;
        LastNarrowPhaseTestCount = 0;
        foreach (var pair in _candidatePairs)
        {
            LastNarrowPhaseTestCount++;
            if (ContactProvider.TryGetContact(pair.First.Shape, pair.First.Pose, pair.Second.Shape, pair.Second.Pose, out var contact))
            {
                contacts.Add(new CollisionPair2D(pair.First, pair.Second, contact));
            }
        }
    }

    private void CollectDynamicCandidatePairs(
        IPairFilter2D<Collider2D>? additionalFilter,
        bool usesLayerMasks,
        CollisionMask dynLayers,
        CollisionMask dynMasks)
    {
        if (_eligibleDynamics.Count < 2 || _dynamicBroadPhase.Count < 2)
        {
            return;
        }

        _mutualDynamics.Clear();
        var primaryInitiators = 0;
        var additionalInitiators = 0;
        foreach (var candidate in _eligibleDynamics)
        {
            if (usesLayerMasks && (!candidate.CollisionMask.Overlaps(dynLayers) || !candidate.CollisionLayer.Overlaps(dynMasks)))
            {
                continue;
            }

            _mutualDynamics.Add(candidate);
            if (PairFilter.CanInitiate(candidate))
            {
                primaryInitiators++;
            }

            if (additionalFilter?.CanInitiate(candidate) != false)
            {
                additionalInitiators++;
            }
        }

        if (_mutualDynamics.Count < 2 || primaryInitiators == 0 || additionalInitiators == 0)
        {
            return;
        }

        var useAdditional = additionalFilter is not null && additionalInitiators <= primaryInitiators;
        var initiatorCount = useAdditional ? additionalInitiators : primaryInitiators;
        if (initiatorCount * 4 <= _dynamicBroadPhase.Count)
        {
            _dynamicInitiators.Clear();
            var stamp = NextFilterStamp();
            foreach (var candidate in _mutualDynamics)
            {
                if (useAdditional ? additionalFilter!.CanInitiate(candidate) : PairFilter.CanInitiate(candidate))
                {
                    candidate.FilterStamp = stamp;
                    _dynamicInitiators.Add(candidate);
                }
            }

            foreach (var initiator in _dynamicInitiators)
            {
                _queryCandidates.Clear();
                _dynamicBroadPhase.Query(initiator.WorldBounds, _queryCandidates);
                foreach (var other in _queryCandidates)
                {
                    if (other.FilterStamp == stamp)
                    {
                        if (initiator.Id >= other.Id)
                        {
                            continue;
                        }
                    }

                    var (first, second) = initiator.Id < other.Id ? (initiator, other) : (other, initiator);
                    if (_combinedFilter.ShouldTest(first, second))
                    {
                        _candidatePairs.Add(new(first, second));
                    }
                }
            }

            return;
        }

        _broadPairs.Clear();
        _dynamicBroadPhase.CollectPairs(_broadPairs);
        foreach (var pair in _broadPairs)
        {
            var (first, second) = pair.First.Id < pair.Second.Id ? (pair.First, pair.Second) : (pair.Second, pair.First);
            if (_combinedFilter.ShouldTest(first, second))
            {
                _candidatePairs.Add(new(first, second));
            }
        }
    }

    public bool TryGetContact(Collider2D first, Collider2D second, out CollisionContact2D contact)
    {
        RequireOwned(first);
        RequireOwned(second);
        if (!PairFilter.ShouldTest(first, second) || !first.WorldBounds.Intersects(second.WorldBounds))
        {
            contact = default;
            return false;
        }

        return ContactProvider.TryGetContact(first.Shape, first.Pose, second.Shape, second.Pose, out contact);
    }

    public bool TryGetContact(Shape2D queryShape, Similarity2D queryPose, Collider2D collider, out CollisionContact2D contact)
    {
        Ensure.NotNull(queryShape);
        queryPose.Validate();
        RequireOwned(collider);
        var queryBounds = ShapeBounds2D.CalculateTransformed(queryShape, queryPose);
        if (!collider.IsEnabled || !queryBounds.Intersects(collider.WorldBounds))
        {
            contact = default;
            return false;
        }

        return ContactProvider.TryGetContact(queryShape, queryPose, collider.Shape, collider.Pose, out contact);
    }

    /// <summary>
    /// Enabled colliders whose bounds meet <paramref name="bounds"/>, in ID order. Each collider must belong to at
    /// least one layer in <paramref name="layerMask"/> (all layers by default). If the caller supplies a
    /// <paramref name="queryLayer"/>, the collider's mask must overlap it too, as in <see cref="Collider2D.CanCollideWith"/>.
    /// Omitting the query layer lets terrain probes find colliders even when their own mask is empty.
    /// </summary>
    public int QueryBounds(Rect2f bounds, List<Collider2D> results, CollisionMask? layerMask = null, bool includeSensors = true, Collider2D? excluded = null, CollisionMask? queryLayer = null) =>
        QueryBoundsCore(bounds, results, layerMask ?? CollisionMask.All, queryLayer, includeSensors ? CollisionFilterFlags2D.None : CollisionFilterFlags2D.ExcludeSensors, excluded, null);

    /// <summary>Enabled colliders whose bounds meet <paramref name="bounds"/> and satisfy <paramref name="filter"/>, in ID order.</summary>
    public int QueryBounds(Rect2f bounds, List<Collider2D> results, CollisionFilter2D filter)
    {
        Ensure.NotNull(filter);
        return QueryBoundsCore(bounds, results, filter.LayerMask, filter.QueryLayer, filter.Flags, filter.Excluded, filter.Include);
    }

    private int QueryBoundsCore(
        Rect2f bounds,
        List<Collider2D> results,
        CollisionMask acceptedLayers,
        CollisionMask? queryLayer,
        CollisionFilterFlags2D flags,
        Collider2D? excluded,
        Func<Collider2D, bool>? predicate)
    {
        Ensure.NotNull(results);
        if (excluded is not null)
        {
            RequireOwned(excluded);
        }

        Synchronize();
        EnsureLayerUnions();
        results.Clear();
        if (_staticBroadPhase.Count > 0 &&
            (flags & CollisionFilterFlags2D.ExcludeStatic) == 0 &&
            acceptedLayers.Overlaps(_staticLayers) &&
            (queryLayer is not { } staticTarget || _staticMasks.Overlaps(staticTarget)))
        {
            _staticBroadPhase.Query(bounds, results);
        }

        if (_dynamicBroadPhase.Count > 0 &&
            (flags & CollisionFilterFlags2D.ExcludeDynamic) == 0 &&
            acceptedLayers.Overlaps(_dynamicLayers) &&
            (queryLayer is not { } dynamicTarget || _dynamicMasks.Overlaps(dynamicTarget)))
        {
            _dynamicBroadPhase.Query(bounds, results);
        }

        LastBoundsQueryCandidateCount = results.Count;

        for (var index = results.Count - 1; index >= 0; index--)
        {
            var collider = results[index];
            if (ReferenceEquals(collider, excluded) ||
                !acceptedLayers.Overlaps(collider.CollisionLayer) ||
                (queryLayer is { } layer && !collider.CollisionMask.Overlaps(layer)) ||
                ((flags & CollisionFilterFlags2D.ExcludeSensors) != 0 && collider.IsSensor) ||
                ((flags & CollisionFilterFlags2D.ExcludeSolids) != 0 && !collider.IsSensor) ||
                (predicate is not null && !predicate(collider)))
            {
                results.RemoveAt(index);
            }
        }

        if (results.Count > 1)
        {
            results.Sort(ById);
        }

        return results.Count;
    }

    /// <summary>
    /// The colliders a ray could reach within <paramref name="maxDistance"/>, in ID order, with the same filter as
    /// <see cref="QueryBounds(Rect2f,List{Collider2D},CollisionMask?,bool,Collider2D?,CollisionMask?)"/>: those whose bounds meet the rectangle around that stretch of the ray. The caller casts the
    /// ray against each to find out which it really hits.
    /// </summary>
    public int QueryRay(Ray2D ray, float maxDistance, List<Collider2D> results, CollisionMask? layerMask = null, bool includeSensors = true) =>
        QueryBounds(RayBounds(ray, maxDistance), results, layerMask, includeSensors);

    /// <summary>The colliders a ray could reach within <paramref name="maxDistance"/> that satisfy <paramref name="filter"/>, in ID order.</summary>
    public int QueryRay(Ray2D ray, float maxDistance, List<Collider2D> results, CollisionFilter2D filter) =>
        QueryBounds(RayBounds(ray, maxDistance), results, filter);

    private static Rect2f RayBounds(Ray2D ray, float maxDistance)
    {
        ray.Validate();
        Ensure.NonNegative(maxDistance, allowInfinity: true);
        var bounds = Rect2f.Unbounded;
        if (float.IsFinite(maxDistance))
        {
            var end = ray.Origin + ray.Direction * maxDistance;
            // A little slack, so a hit right at either end is not lost to rounding.
            var slack = new Vector2f(MathF.Max(1e-3f, maxDistance * 1e-5f));
            var (min, max) = (Vector2f.Min(ray.Origin, end) - slack, Vector2f.Max(ray.Origin, end) + slack);
            if (NumericValidation.IsFinite(min) && NumericValidation.IsFinite(max))
            {
                bounds = Rect2f.Create(min, max);
            }
        }

        return bounds;
    }

    /// <summary>Narrow-phase contacts of a placed shape against the colliders <see cref="QueryBounds(Rect2f,List{Collider2D},CollisionMask?,bool,Collider2D?,CollisionMask?)"/> accepts, with the same filter.</summary>
    public int Overlap(Shape2D queryShape, Similarity2D queryPose, List<CollisionOverlap2D> overlaps, CollisionMask? layerMask = null, bool includeSensors = true, Collider2D? excluded = null, CollisionMask? queryLayer = null) =>
        OverlapCore(queryShape, queryPose, overlaps, layerMask ?? CollisionMask.All, queryLayer, includeSensors ? CollisionFilterFlags2D.None : CollisionFilterFlags2D.ExcludeSensors, excluded, null);

    /// <summary>Narrow-phase contacts of a world-space shape against the colliders <see cref="QueryBounds(Rect2f,List{Collider2D},CollisionMask?,bool,Collider2D?,CollisionMask?)"/> accepts, with the same filter.</summary>
    public int Overlap(Shape2D worldQueryShape, List<CollisionOverlap2D> overlaps, CollisionMask? layerMask = null, bool includeSensors = true, Collider2D? excluded = null, CollisionMask? queryLayer = null) =>
        Overlap(worldQueryShape, Similarity2D.Identity, overlaps, layerMask, includeSensors, excluded, queryLayer);

    /// <summary>Narrow-phase contacts of a placed shape against the colliders <paramref name="filter"/> accepts.</summary>
    public int Overlap(Shape2D queryShape, Similarity2D queryPose, List<CollisionOverlap2D> overlaps, CollisionFilter2D filter)
    {
        Ensure.NotNull(filter);
        return OverlapCore(queryShape, queryPose, overlaps, filter.LayerMask, filter.QueryLayer, filter.Flags, filter.Excluded, filter.Include);
    }

    /// <summary>Narrow-phase contacts of a world-space shape against the colliders <paramref name="filter"/> accepts.</summary>
    public int Overlap(Shape2D worldQueryShape, List<CollisionOverlap2D> overlaps, CollisionFilter2D filter) =>
        Overlap(worldQueryShape, Similarity2D.Identity, overlaps, filter);

    private int OverlapCore(
        Shape2D queryShape,
        Similarity2D queryPose,
        List<CollisionOverlap2D> overlaps,
        CollisionMask acceptedLayers,
        CollisionMask? queryLayer,
        CollisionFilterFlags2D flags,
        Collider2D? excluded,
        Func<Collider2D, bool>? predicate)
    {
        Ensure.NotNull(queryShape);
        queryPose.Validate();
        Ensure.NotNull(overlaps);
        overlaps.Clear();
        QueryBoundsCore(ShapeBounds2D.CalculateTransformed(queryShape, queryPose), _queryCandidates, acceptedLayers, queryLayer, flags, excluded, predicate);

        foreach (var collider in _queryCandidates)
        {
            if (ContactProvider.TryGetContact(queryShape, queryPose, collider.Shape, collider.Pose, out var contact))
            {
                overlaps.Add(new CollisionOverlap2D(collider, contact));
            }
        }

        return overlaps.Count;
    }

    internal void OnFilterChanged() => _layersDirty = true;

    internal void OnMobilityChanged(Collider2D collider, ColliderMobility2D previous)
    {
        if (previous == ColliderMobility2D.Dynamic)
        {
            _dynamicColliders.Remove(collider);
        }
        else
        {
            _dynamicColliders.Add(collider);
        }

        _layersDirty = true;
        Withdraw(collider, previous);
        OnChanged(collider);
    }

    /// <summary>The collider moved or was switched on or off: its broad phase is brought up to date before the next question.</summary>
    internal void OnChanged(Collider2D collider)
    {
        if (!collider.IsSyncPending)
        {
            collider.IsSyncPending = true;
            _pending.Add(collider);
        }
    }

    private void Synchronize()
    {
        if (_pending.Count == 0)
        {
            return;
        }

        foreach (var collider in _pending)
        {
            collider.IsSyncPending = false;
            if (collider.IsDetached)
            {
                continue;
            }

            if (!collider.IsEnabled)
            {
                Withdraw(collider, collider.Mobility);
            }
            else if (collider.Proxy < 0)
            {
                collider.Proxy = BroadPhaseOf(collider.Mobility).Add(collider, collider.WorldBounds);
            }
            else
            {
                BroadPhaseOf(collider.Mobility).Move(collider.Proxy, collider.WorldBounds);
            }
        }

        _pending.Clear();
    }

    private void Withdraw(Collider2D collider, ColliderMobility2D mobility)
    {
        if (collider.Proxy >= 0)
        {
            BroadPhaseOf(mobility).Remove(collider.Proxy);
            collider.Proxy = -1;
        }
    }

    private void Replace(ref IBroadPhase2D<Collider2D> current, IBroadPhase2D<Collider2D> replacement, ColliderMobility2D mobility)
    {
        if (ReferenceEquals(current, replacement))
        {
            return;
        }

        current.Clear();
        current = replacement;
        foreach (var collider in _colliders)
        {
            if (collider.Mobility == mobility)
            {
                collider.Proxy = -1;
                OnChanged(collider);
            }
        }
    }

    private IBroadPhase2D<Collider2D> BroadPhaseOf(ColliderMobility2D mobility) =>
        mobility == ColliderMobility2D.Static ? _staticBroadPhase : _dynamicBroadPhase;

    private static IBroadPhase2D<Collider2D> RequireUnused(IBroadPhase2D<Collider2D> broadPhase, IBroadPhase2D<Collider2D>? other)
    {
        Ensure.NotNull(broadPhase);
        Ensure.ThrowIf(ReferenceEquals(broadPhase, other), "The static and dynamic colliders need a broad phase each.", nameof(broadPhase));
        Ensure.ThrowIf(broadPhase.Count != 0, "A broad phase must be empty when a collision system takes it.", nameof(broadPhase));
        return broadPhase;
    }

    private void EnsureLayerUnions()
    {
        if (!_layersDirty)
        {
            return;
        }

        _staticLayers = _staticMasks = _dynamicLayers = _dynamicMasks = CollisionMask.None;
        foreach (var collider in _colliders)
        {
            if (!collider.IsEnabled)
            {
                continue;
            }

            if (collider.Mobility == ColliderMobility2D.Static)
            {
                _staticLayers |= collider.CollisionLayer;
                _staticMasks |= collider.CollisionMask;
            }
            else
            {
                _dynamicLayers |= collider.CollisionLayer;
                _dynamicMasks |= collider.CollisionMask;
            }
        }

        _layersDirty = false;
    }

    private int NextFilterStamp()
    {
        if (_filterStamp == int.MaxValue)
        {
            foreach (var collider in _colliders)
            {
                collider.FilterStamp = 0;
            }

            _filterStamp = 0;
        }

        return ++_filterStamp;
    }

    private static bool EnforcesColliderMasks(IPairFilter2D<Collider2D>? filter) => filter switch
    {
        DefaultColliderPairFilter2D => true,
        CollisionFilter2D { UseColliderMasks: true } => true,
        _ => false
    };

    private static bool ExcludesMobility(IPairFilter2D<Collider2D>? filter, ColliderMobility2D mobility) =>
        filter is CollisionFilter2D cf &&
        (mobility == ColliderMobility2D.Static
            ? (cf.Flags & CollisionFilterFlags2D.ExcludeStatic) != 0
            : (cf.Flags & CollisionFilterFlags2D.ExcludeDynamic) != 0);

    private static CollisionMask InitiatorLayersOf(IPairFilter2D<Collider2D>? filter) =>
        filter is CollisionFilter2D cf ? cf.InitiatorLayers : CollisionMask.All;

    private void RequireOwned(Collider2D collider)
    {
        Ensure.NotNull(collider);
        Ensure.ThrowIf(!ReferenceEquals(collider.System, this), "The collider belongs to a different collision system.");
    }

    private sealed class CombinedPairFilter : IPairFilter2D<Collider2D>
    {
        public IPairFilter2D<Collider2D> Primary { get; set; } = new DefaultColliderPairFilter2D();
        public IPairFilter2D<Collider2D>? Additional { get; set; }

        public bool ShouldInclude(Collider2D item) => Primary.ShouldInclude(item) && (Additional?.ShouldInclude(item) != false);
        public bool ShouldTest(Collider2D first, Collider2D second) => Primary.ShouldTest(first, second) && (Additional?.ShouldTest(first, second) != false);
    }
}
