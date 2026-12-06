using App2d.Core.Collision.BroadPhase;
using App2d.Core.Collision.Filtering;
using App2d.Core.Geometry.Bounds;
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
    private readonly List<Collider2D> _pending = [];
    private readonly List<BroadPhasePair2D<Collider2D>> _broadPairs = [];
    private readonly List<BroadPhasePair2D<Collider2D>> _candidatePairs = [];
    private readonly List<Collider2D> _queryCandidates = [];
    private readonly CombinedPairFilter _combinedFilter = new();
    private IBroadPhase2D<Collider2D> _staticBroadPhase = RequireUnused(staticBroadPhase, null);
    private IBroadPhase2D<Collider2D> _dynamicBroadPhase = RequireUnused(dynamicBroadPhase, staticBroadPhase);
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
        Ensure.ThrowIfNull(shape);
        pose.Validate();
        var id = restoredId ?? _nextColliderId;
        Ensure.ThrowIf(id <= 0 || id == int.MaxValue || (restoredId.HasValue && _colliders.Any(c => c.Id == id)), "Invalid or duplicate collider ID.");
        _nextColliderId = Math.Max(_nextColliderId, id + 1);
        var collider = new Collider2D(this, id, shape, pose, mobility);
        _colliders.Add(collider);
        OnChanged(collider);
        return collider;
    }

    public bool RemoveCollider(Collider2D collider)
    {
        RequireOwned(collider);
        if (!_colliders.Remove(collider))
        {
            return false;
        }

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
        Ensure.ThrowIfNull(contacts);
        contacts.Clear();
        _candidatePairs.Clear();
        Synchronize();
        _combinedFilter.Primary = PairFilter;
        _combinedFilter.Additional = additionalFilter;

        foreach (var first in _colliders)
        {
            if (!first.IsEnabled || first.Mobility != ColliderMobility2D.Dynamic)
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

    public bool TryGetContact(Collider2D first, Collider2D second, out Contacts.CollisionContact2D contact)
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

    public bool TryGetContact(Shape2D queryShape, Similarity2D queryPose, Collider2D collider, out Contacts.CollisionContact2D contact)
    {
        Ensure.ThrowIfNull(queryShape);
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
    public int QueryBounds(Rect2f bounds, List<Collider2D> results, CollisionMask? layerMask = null, bool includeSensors = true, Collider2D? excluded = null, CollisionMask? queryLayer = null)
    {
        Ensure.ThrowIfNull(results);
        if (excluded is not null)
        {
            RequireOwned(excluded);
        }

        Synchronize();
        results.Clear();
        _staticBroadPhase.Query(bounds, results);
        _dynamicBroadPhase.Query(bounds, results);
        LastBoundsQueryCandidateCount = results.Count;

        var acceptedLayers = layerMask ?? CollisionMask.All;
        for (var index = results.Count - 1; index >= 0; index--)
        {
            var collider = results[index];
            if (ReferenceEquals(collider, excluded) ||
                !acceptedLayers.Overlaps(collider.CollisionLayer) ||
                (queryLayer is { } layer && !collider.CollisionMask.Overlaps(layer)) ||
                (!includeSensors && collider.IsSensor))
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
    /// <see cref="QueryBounds"/>: those whose bounds meet the rectangle around that stretch of the ray. The caller casts the
    /// ray against each to find out which it really hits.
    /// </summary>
    public int QueryRay(Ray2D ray, float maxDistance, List<Collider2D> results, CollisionMask? layerMask = null, bool includeSensors = true)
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

        return QueryBounds(bounds, results, layerMask, includeSensors);
    }

    /// <summary>Narrow-phase contacts of a placed shape against the colliders <see cref="QueryBounds"/> accepts, with the same filter.</summary>
    public int Overlap(Shape2D queryShape, Similarity2D queryPose, List<CollisionOverlap2D> overlaps, CollisionMask? layerMask = null, bool includeSensors = true, Collider2D? excluded = null, CollisionMask? queryLayer = null)
    {
        Ensure.ThrowIfNull(queryShape);
        queryPose.Validate();
        Ensure.ThrowIfNull(overlaps);
        overlaps.Clear();
        QueryBounds(ShapeBounds2D.CalculateTransformed(queryShape, queryPose), _queryCandidates, layerMask, includeSensors, excluded, queryLayer);

        foreach (var collider in _queryCandidates)
        {
            if (ContactProvider.TryGetContact(queryShape, queryPose, collider.Shape, collider.Pose, out var contact))
            {
                overlaps.Add(new CollisionOverlap2D(collider, contact));
            }
        }

        return overlaps.Count;
    }

    /// <summary>Narrow-phase contacts of a world-space shape against the colliders <see cref="QueryBounds"/> accepts, with the same filter.</summary>
    public int Overlap(Shape2D worldQueryShape, List<CollisionOverlap2D> overlaps, CollisionMask? layerMask = null, bool includeSensors = true, Collider2D? excluded = null, CollisionMask? queryLayer = null) =>
        Overlap(worldQueryShape, Similarity2D.Identity, overlaps, layerMask, includeSensors, excluded, queryLayer);

    internal void OnMobilityChanged(Collider2D collider, ColliderMobility2D previous)
    {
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
        Ensure.ThrowIfNull(broadPhase);
        Ensure.ThrowIf(ReferenceEquals(broadPhase, other), "The static and dynamic colliders need a broad phase each.", nameof(broadPhase));
        Ensure.ThrowIf(broadPhase.Count != 0, "A broad phase must be empty when a collision system takes it.", nameof(broadPhase));
        return broadPhase;
    }

    private void RequireOwned(Collider2D collider)
    {
        Ensure.ThrowIfNull(collider);
        Ensure.ThrowIf(!ReferenceEquals(collider.System, this), "The collider belongs to a different collision system.");
    }

    private sealed class CombinedPairFilter : IPairFilter2D<Collider2D>
    {
        public IPairFilter2D<Collider2D> Primary { get; set; } = new DefaultColliderPairFilter2D();
        public IPairFilter2D<Collider2D>? Additional { get; set; }

        public bool ShouldTest(Collider2D first, Collider2D second) => Primary.ShouldTest(first, second) && (Additional?.ShouldTest(first, second) != false);
    }
}
