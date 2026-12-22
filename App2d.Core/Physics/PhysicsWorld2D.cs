using App2d.Core.Collision;
using App2d.Core.Collision.Filtering;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics.Filtering;
using App2d.Core.Physics.Integration;
using App2d.Core.Physics.Solvers;
using App2d.Core.Validation;

namespace App2d.Core.Physics;

public sealed class PhysicsWorld2D
{
    private readonly List<RigidBody2D> _bodies = [];
    private readonly List<PhysicsContact2D> _lastContacts = [];
    private readonly List<IPhysicsConstraint2D> _constraints = [];
    // Contacts keep first-seen order explicitly so solver order never depends on
    // dictionary enumeration; a pair seen again in a later iteration is updated in place.
    private readonly ContactSet _frameContacts = new();
    private readonly ContactSet _substepContacts = new();
    private readonly List<CollisionPair2D> _collisionContacts = [];
    private readonly PhysicsColliderPairFilter _physicsColliderPairFilter;
    private bool _isStepping;

    /// <summary>Reused by the raycast queries.</summary>
    internal List<Collider2D> RayColliders { get; } = [];

    public PhysicsWorld2D()
        : this(new CollisionSystem2D())
    {
    }

    public PhysicsWorld2D(CollisionSystem2D collisionSystem)
    {
        CollisionSystem = Ensure.RequireNotNull(collisionSystem);
        _physicsColliderPairFilter = new PhysicsColliderPairFilter(this);
    }

    public Vector2f Gravity { get; set; }
    public int PositionIterations { get; set; } = 4;
    public int VelocityIterations { get; set; } = 1;
    public float MaxSubstepSeconds { get; set; } = 1f / 60f;
    public IPhysicsIntegrator2D Integrator { get; set; } = new SemiImplicitEulerIntegrator2D();
    public IPairFilter2D<RigidBody2D> PairFilter { get; set; } = new DefaultPhysicsPairFilter2D();
    public IPhysicsCollisionCallbacks2D? CollisionCallbacks { get; set; }
    public event Action<RigidBody2D>? BodyRemoved;
    public IPhysicsPositionSolver2D PositionSolver { get; set; } = new MassWeightedPositionSolver2D();
    public IPhysicsVelocitySolver2D VelocitySolver { get; set; } = new ImpulseVelocitySolver2D();
    public CollisionSystem2D CollisionSystem { get; }
    public IReadOnlyList<RigidBody2D> Bodies => _bodies;
    public IReadOnlyList<PhysicsContact2D> LastContacts => _lastContacts;
    /// <summary>The pairs the broad phases handed the last contact pass of a step, after filtering.</summary>
    public int LastCandidatePairCount { get; private set; }
    public IList<IPhysicsConstraint2D> Constraints => _constraints;

    public RigidBody2D AddBody(Shape2D shape, BodyMotionType2D motionType, int? restoredColliderId = null) =>
        AddBody(shape, Similarity2D.Identity, motionType, restoredColliderId);

    public RigidBody2D AddBody(Shape2D shape, Similarity2D pose, BodyMotionType2D motionType, int? restoredColliderId = null)
    {
        var collider = CollisionSystem.AddCollider(
            shape,
            pose,
            motionType == BodyMotionType2D.Static
                ? ColliderMobility2D.Static
                : ColliderMobility2D.Dynamic, restoredColliderId);
        var body = new RigidBody2D(collider, motionType);
        collider.UserData = body;
        _bodies.Add(body);
        return body;
    }

    public bool RemoveBody(RigidBody2D body)
    {
        Ensure.NotNull(body);
        // From the end, where the terrain that comes and goes is. Before it is every enemy of the world, asleep or not.
        var index = _bodies.LastIndexOf(body);
        if (index < 0)
        {
            return false;
        }

        _bodies.RemoveAt(index);
        CollisionSystem.RemoveCollider(body.Collider);
        _lastContacts.RemoveAll(c => ReferenceEquals(c.First, body) || ReferenceEquals(c.Second, body));
        BodyRemoved?.Invoke(body);
        return true;
    }

    /// <summary>Pair eligibility using the same collider and physics filters as detection; contact callbacks run later.</summary>
    public bool CanCollide(RigidBody2D first, RigidBody2D second)
    {
        Ensure.NotNull(first);
        Ensure.NotNull(second);
        return !ReferenceEquals(first, second) && first.IsCollider && second.IsCollider &&
            CollisionSystem.PairFilter.ShouldTest(first.Collider, second.Collider) &&
            PairFilter.ShouldTest(first, second);
    }

    public void Step(float deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        if (deltaSeconds == 0f)
        {
            return;
        }

        Ensure.ThrowIf(_isStepping, "A physics world cannot be stepped recursively from a collision callback.");
        _isStepping = true;
        try
        {
            StepCore(deltaSeconds);
        }
        finally
        {
            _isStepping = false;
        }
    }

    private void StepCore(float deltaSeconds)
    {
        Ensure.Positive(MaxSubstepSeconds);
        Ensure.GreaterThanOrEqual(PositionIterations, 1);
        Ensure.GreaterThanOrEqual(VelocityIterations, 1);

        TransferContactMotion(deltaSeconds);
        foreach (var body in _bodies)
        {
            body.PreviousPose = body.Pose;
        }

        _lastContacts.Clear();
        _frameContacts.Clear();
        var substepCount = Math.Max(1, (int)MathF.Ceiling(deltaSeconds / MaxSubstepSeconds));
        var substepSeconds = deltaSeconds / substepCount;

        for (var substep = 0; substep < substepCount; substep++)
        {
            StepOnce(substepSeconds);
        }

        _lastContacts.AddRange(_frameContacts.Contacts);
        foreach (var body in _bodies)
        {
            body.LastStepLinearVelocity = body.LinearVelocity;
            body.ClearAccumulators();
        }

        if (CollisionCallbacks is { } callbacks)
        {
            // This list stays stable when an after-callback removes a body from LastContacts.
            foreach (var contact in _frameContacts.Contacts)
            {
                callbacks.OnAfterCollision(contact);
            }
        }
    }

    private void TransferContactMotion(float deltaSeconds)
    {
        foreach (var contact in _lastContacts)
        {
            RigidBody2D surface;
            RigidBody2D rider;
            Vector2f normal;
            if (contact.First.MotionType == BodyMotionType2D.Kinematic && contact.First.TransfersContactMotion)
            {
                surface = contact.First;
                rider = contact.Second;
                normal = -contact.Geometry.Normal;
            }
            else if (contact.Second.MotionType == BodyMotionType2D.Kinematic && contact.Second.TransfersContactMotion)
            {
                surface = contact.Second;
                rider = contact.First;
                normal = contact.Geometry.Normal;
            }
            else
            {
                continue;
            }

            if (rider.MotionType != BodyMotionType2D.Dynamic || rider.IsSensor || surface.IsSensor || !CanCollide(rider, surface))
            {
                continue;
            }

            const float separationSpeedTolerance = 0.0001f;
            var previousRelativeSpeed = Vector2f.Dot(
                rider.LastStepLinearVelocity - surface.LastStepLinearVelocity, normal);
            var riderVelocityChange = Vector2f.Dot(
                rider.LinearVelocity - rider.LastStepLinearVelocity, normal);
            if (previousRelativeSpeed > separationSpeedTolerance ||
                riderVelocityChange > separationSpeedTolerance)
            {
                continue; // Preserve a rebound or jump applied after the last contact.
            }

            var displacement = surface.LinearVelocity * deltaSeconds;
            rider.Position += displacement - normal * Vector2f.Dot(displacement, normal);
            var relativeNormalSpeed = Vector2f.Dot(rider.LinearVelocity - surface.LinearVelocity, normal);
            rider.LinearVelocity -= normal * relativeNormalSpeed;
        }
    }

    public bool IsTouching(RigidBody2D body)
    {
        foreach (var contact in _lastContacts)
        {
            if (contact.First == body || contact.Second == body)
            {
                return true;
            }
        }

        return false;
    }

    public bool IsTouching(RigidBody2D body, Vector2f direction, float minimumDot = 0.5f)
    {
        if (direction.LengthSquared() <= float.Epsilon)
        {
            return false;
        }

        direction = Vector2f.Normalize(direction);
        foreach (var contact in _lastContacts)
        {
            if (contact.First == body && Vector2f.Dot(contact.Geometry.Normal, direction) >= minimumDot)
            {
                return true;
            }

            if (contact.Second == body && Vector2f.Dot(-contact.Geometry.Normal, direction) >= minimumDot)
            {
                return true;
            }
        }

        return false;
    }

    private void StepOnce(float deltaSeconds)
    {
        foreach (var body in _bodies)
        {
            Integrator.Integrate(body, Gravity, deltaSeconds);
        }

        _substepContacts.Clear();
        for (var iteration = 0; iteration < PositionIterations; iteration++)
        {
            var foundContact = false;
            CollisionSystem.CollectContacts(_collisionContacts, _physicsColliderPairFilter);
            LastCandidatePairCount = CollisionSystem.LastCandidatePairCount;
            foreach (var pair in _collisionContacts)
            {
                if (pair.First.UserData is not RigidBody2D firstBody ||
                    pair.Second.UserData is not RigidBody2D secondBody)
                {
                    continue;
                }

                var contact = new PhysicsContact2D(firstBody, secondBody, pair.Contact);
                if (CollisionCallbacks?.OnBeforeCollision(contact) == false)
                {
                    continue;
                }

                foundContact = true;
                _substepContacts.Upsert(contact);
                _frameContacts.Upsert(contact);
                if (!firstBody.IsSensor && !secondBody.IsSensor)
                {
                    PositionSolver.Solve(contact);
                }
            }

            if (iteration % 2 == 0)
            {
                foreach (var constraint in _constraints)
                {
                    foundContact |= constraint.SolvePosition(deltaSeconds);
                }
            }
            else
            {
                for (var constraintIndex = _constraints.Count - 1; constraintIndex >= 0; constraintIndex--)
                {
                    foundContact |= _constraints[constraintIndex].SolvePosition(deltaSeconds);
                }
            }

            if (!foundContact)
            {
                break;
            }
        }

        foreach (var contact in _substepContacts.Contacts)
        {
            if (!contact.First.IsSensor && !contact.Second.IsSensor)
            {
                VelocitySolver.Solve(contact);
            }
        }

        foreach (var constraint in _constraints)
        {
            constraint.PrepareVelocity(deltaSeconds);
        }

        for (var iteration = 0; iteration < VelocityIterations; iteration++)
        {
            // A joint can push a supported body back into its contact. Alternate response
            // with joint impulses so support forces propagate through connected bodies.
            if (iteration > 0)
            {
                foreach (var contact in _substepContacts.Contacts)
                {
                    if (!contact.First.IsSensor && !contact.Second.IsSensor)
                    {
                        VelocitySolver.Solve(contact);
                    }
                }
            }

            if (iteration % 2 == 0)
            {
                foreach (var constraint in _constraints)
                {
                    constraint.SolveVelocity(deltaSeconds);
                }
            }
            else
            {
                for (var constraintIndex = _constraints.Count - 1; constraintIndex >= 0; constraintIndex--)
                {
                    _constraints[constraintIndex].SolveVelocity(deltaSeconds);
                }
            }
        }
    }

    private sealed class ContactSet
    {
        private readonly Dictionary<(RigidBody2D First, RigidBody2D Second), int> _index = [];

        // The list itself: the solver walks it several times a step, and through an interface each walk would allocate an enumerator.
        public List<PhysicsContact2D> Contacts { get; } = [];

        public void Upsert(PhysicsContact2D contact)
        {
            var key = (contact.First, contact.Second);
            if (_index.TryGetValue(key, out var position))
            {
                Contacts[position] = contact;
            }
            else
            {
                _index.Add(key, Contacts.Count);
                Contacts.Add(contact);
            }
        }

        public void Clear()
        {
            Contacts.Clear();
            _index.Clear();
        }
    }

    private sealed class PhysicsColliderPairFilter(PhysicsWorld2D world) :
        IPairFilter2D<Collider2D>
    {
        public bool ShouldInclude(Collider2D item) =>
            item.UserData is RigidBody2D { IsCollider: true } body &&
            world.PairFilter.ShouldInclude(body);

        public bool CanInitiate(Collider2D item) =>
            item.UserData is RigidBody2D body &&
            world.PairFilter.CanInitiate(body);

        public bool ShouldTest(Collider2D first, Collider2D second) =>
            first.UserData is RigidBody2D firstBody &&
            second.UserData is RigidBody2D secondBody &&
            world.PairFilter.ShouldTest(firstBody, secondBody);
    }

}
