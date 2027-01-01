using App2d.Animation;
using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Collision.Queries;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Core.Physics.Queries;
using App2d.Simulation.Combat;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Simulation.Spells;

namespace App2d.Simulation.Enemies;

/// <summary>
/// One enemy in the level: a character of some <see cref="EnemyType"/> with a physics body, driven toward the player. Its
/// <see cref="CharacterAnimator"/> produces one pose per tick; its hurt, attack and guard colliders follow that pose and the
/// view draws the same pose. The body does the moving and the gait follows the ground the body actually covered. The
/// colliders are synchronized at the end of every <see cref="SyncAfterPhysics"/> and on the tick it takes damage, before
/// <see cref="Combat"/> reads what touches what. An action's "release" cue launches its projectile from the launch point of what the
/// enemy holds, unless terrain is in the way.
/// </summary>
public sealed partial class Enemy : ICombatant
{
    private const float Scale = WorldUnits.WorldUnitsPerAuthoredUnit;
    private const float MinimumArrowForwardSpeed = 3f * Scale;
    private readonly CharacterAnimator _animator;
    private readonly List<WorldEvent> _events = [];
    private readonly List<CharacterEvent> _scratch = [];
    private readonly Shots _shots;
    private readonly List<CollisionOverlap2D> _overlaps = [];
    private readonly List<Collider2D> _queryColliders = [];
    private readonly List<HitWindow> _openHits = [];
    private readonly CollisionSystem2D _collision;
    private readonly PhysicsWorld2D _physics;
    private readonly PlatformRules _platformRules;
    private readonly TerrainSampler _terrain;
    private readonly QuadrupedGrounding? _grounding;
    private static readonly Shape2D GroundProbe = AxisAlignedRectangle2D.FromSize(4, 8);
    private readonly CollisionMask _worldLayer;
    private bool _enabled;
    private bool _followingSlope;
    private float _cooldown, _dt;
    private readonly CharacterReaction _reaction;
    private int _facing = -1;
    private Vector2f _rootBefore;
    private Vector2f _attackTarget;
    private readonly bool _shootsArrows;
    // Asked every tick; made once so the question allocates nothing.
    private readonly Func<RigidBody2D, bool> _canStandOn;
    private readonly Func<Vector2f, float> _recoveryAltitude;
    private float _retreatRemaining;
    private bool _retreatUsed;
    private bool _chargeBlocked;
    private readonly Dictionary<string, ResolvedAction> _resolved = [];
    private string? _nextAction;
    private bool _castOnApproach;
    private int _comboStep;
    private bool IsChargeAction => _animator.Action?.Name == CharacterAnimator.Charge;
    private float ChargeStart => _animator.Action?.Cue("rush")?.Seconds ?? Type.Control.ChargeStartSeconds;
    private float ChargeEnd => _animator.Action?.Cue("brake")?.Seconds ?? Type.Control.ChargeEndSeconds;
    private readonly FlightController? _flight;
    private readonly Random? _flightRandom;
    /// <summary>The movement shape's local bounds: feet at the origin, +X toward facing, authored units.</summary>
    private readonly Rect2f _movement;

    private readonly Random? _spellRandom;
    private readonly SpellTuning? _tuning;
    private SpellDefinition? _casting;
    private bool _release;
    internal SpellProjectiles? Magic { get; }
    internal Vector2f CastingHand => Pose.Place(Pose.MountPoint(Type.CastMount, default)) * Scale;
    internal bool FacingLeft => _facing < 0;
    internal SpellState Spells => Magic?.Capture(SpellState.Empty with
    {
        ActiveSpell = _casting?.Id ?? SpellId.None,
        IsCasting = _casting is not null,
        CastProgress = _casting is not null && _animator.Action is { } action ? (float)ActionSeconds / action.Clip.Duration : 0,
    }) ?? SpellState.Empty;

    public Enemy(EntityId2D id, EnemyType type, PhysicsWorld2D physics, Vector2f position, CollisionMask worldLayer,
        int? seed = null, HeroCombat? hero = null, SpellTuning? spells = null)
    {
        Id = id;
        var placement = seed ?? id.Value.GetHashCode();
        type = type.Loadout?.Invoke(placement) ?? type;
        Type = type;
        _homeX = position.X;
        _rest = .85f + (placement & 15) * .04f;
        _animator = new(type.Character);
        _canStandOn = CanStandOn;
        _recoveryAltitude = RecoveryAltitude;
        _shootsArrows = type.Character.Action(CharacterAnimator.Attack)?.Projectile?.Pointed == true;
        _reaction = new(type.StaggerSeconds);
        _collision = physics.CollisionSystem;
        _physics = physics;
        _platformRules = PlatformRules.Attach(physics);
        _worldLayer = worldLayer;
        if (!type.Spells.IsEmpty)
        {
            _spellRandom = new(placement);
            _tuning = spells ?? new();
            hero ??= new(Roster.Hero, ShapeBounds2D.Calculate(Roster.Hero.Movement).Size * Scale);
            Magic = new(_collision, id, Faction, worldLayer, hero, _tuning, _events.Add);
        }
        _flight = type.Control.Flight is { } flight ? new(flight) : null;
        if (type.Control.Flight is { SwoopChance: > 0 })
        {
            _flightRandom = new(placement ^ 0x51a7);
        }
        _movement = ShapeBounds2D.Calculate(type.Character.Movement);
        Body = physics.AddBody(AxisAlignedRectangle2D.FromSize(_movement.Size * Scale), Similarity2D.FromTranslation(position), BodyMotionType2D.Dynamic);
        Body.EntityId = id;
        Body.CollisionLayer = Layers.Enemy;
        Body.CollisionMask = worldLayer;
        Body.Restitution = 0;
        Body.GravityScale = _flight is null ? 1 : 0;
        _terrain = new(physics, Body, worldLayer);
        if (_flight is null && QuadrupedGrounding.Supports(Character.Skeleton))
            _grounding = new(_animator, _terrain, Scale);
        Health = new(type.Health);
        var venom = type.VenomousBite is { PoisonChance: > 0 } ? new Random(placement) : null;
        Colliders = new(type.Character, physics.CollisionSystem, id, Scale, attack =>
        {
            attack.Knockback = target => Attack.Away(target, Body.Position.X);
            if (venom is not null && type.VenomousBite is { } bite)
            {
                var tuning = spells ?? new();
                attack.StatusOnHit = target => attack.Group == bite.Group
                    ? BitePoison(target, tuning, venom.Next(100)) : null;
            }
            attack.Landed = landing =>
            {
                if (landing.Damaged)
                {
                    _events.Add(new EnemyCue(Id, landing.Position, landing.Attack.Sound ?? "hit"));
                }
            };
        });
        _shots = new(physics.CollisionSystem, id, Faction.Enemy, (shot, target) => Attack.Away(target, shot.Position.X),
            (shot, landing) => _events.Add(new EnemyCue(Id, shot.Position, landing.Target is not null ? "hit" : shot.Pointed ? "arrow-impact" : "rock-impact")));
        _rootBefore = Root;
        Evaluate(0, true);
    }

    internal PoisonStatusEffect? BitePoison(ICombatant target, SpellTuning tuning, int roll) =>
        Type.VenomousBite is { } bite && roll < bite.PoisonChance
            ? new(target, Id, Faction, tuning.PoisonTickDamage, tuning.PoisonTickIntervalSeconds,
                tuning.PoisonTickCount, greater: roll < bite.GreaterChance)
            : null;

    /// <summary>The registered attached colliders, as the collision system holds them (world units).</summary>
    public CharacterColliders Colliders { get; }

    public EnemyType Type { get; }
    public Combatant Character => Type.Character;
    public EntityId2D Id { get; }
    public RigidBody2D Body { get; }
    public Vector2f Position => Body.Position;
    public Health Health { get; }
    public Faction Faction => Faction.Enemy;
    public bool IsAlive => Health.IsAlive;
    /// <summary>Whether it is playing: its home terrain is loaded.</summary>
    public bool IsEnabled => _enabled;
    public CharacterPose Pose => _animator.Pose;
    /// <summary>The action it is taking, or the role it is in when it is taking none.</summary>
    public string ActionName => _animator.Action?.Name ?? _animator.Role;
    /// <summary>How far through <see cref="ActionName"/> it is.</summary>
    public double ActionSeconds => _animator.Action is null ? _animator.RoleTime : _animator.ActionTime;
    public bool IsAttacking => _animator.Action?.Name is CharacterAnimator.Attack or CharacterAnimator.CloseAttack or CharacterAnimator.Pounce || IsChargeAction;
    /// <summary>What it has shot or thrown that is still in flight. They keep flying after it falls.</summary>
    public IReadOnlyList<Shot> Shots => _shots.Flying;
    /// <summary>The feet origin in world pixels; the animator works in model units from here.</summary>
    private Vector2f Root => Body.Position - new Vector2f(_movement.Center.X * _facing, _movement.Center.Y) * Scale;

    public void SetSimulationEnabled(bool isEnabled)
    {
        _enabled = isEnabled;
        Body.IsCollider = isEnabled && IsAlive;
        Body.MotionType = Body.IsCollider ? BodyMotionType2D.Dynamic : BodyMotionType2D.Static;
        Colliders.SetActive(isEnabled);
        if (!isEnabled)
        {
            Body.LinearVelocity = Vector2f.Zero;
            _followingSlope = false;
            _grounding?.Reset();
            _shots.Clear();
            ResetSpells();
        }
        else
        {
            SyncColliders();
        }
    }

    private bool TryStartAction(string name, bool targetCursed = false)
    {
        if (Character.Action(name) is not { } action) return false;
        if (!_resolved.TryGetValue(name, out var resolved)) _resolved[name] = resolved = Character.Resolve(action);
        if (_spellRandom is not null && name == CharacterAnimator.Attack)
        {
            var index = Type.SpellIndex?.Invoke(_spellRandom, targetCursed) ?? _spellRandom.Next(Type.Spells.Length);
            _casting = Type.Spells[index];
            resolved = resolved with { Timing = new(action, action.Clip.Duration / _casting.Stats(_tuning!).CastSeconds) };
        }
        _animator.Start(resolved);
        _events.Add(new EnemyAttackStarted(Type.Key, Position));
        // A combo runs on without the wait until its last action.
        var chains = action.Next is not null && _comboStep + 1 < Type.Control.Combo;
        _nextAction = chains ? action.Next : null;
        _comboStep = chains ? _comboStep + 1 : 0;
        _cooldown = _animator.ActionDuration + (chains ? 0 : Type.Control.Cooldown);
        _chargeBlocked = false;
        return true;
    }

    private void EndCombo()
    {
        _nextAction = null;
        _comboStep = 0;
    }

    public void Update(float dt, Vector2f targetPosition, bool targetCursed = false, bool targetAlive = true)
    {
        if (!_enabled)
        {
            return;
        }

        _dt = dt;
        _rootBefore = Root;
        _cooldown = MathF.Max(0, _cooldown - dt);
        Body.AngularVelocity = 0;
        Body.Rotation = 0;
        if (!IsAlive)
        {
            return;
        }

        var config = Type.Control;
        if (_reaction.Tick(dt))
        {
            _cooldown = MathF.Max(_cooldown, config.Cooldown);
        }
        // Staggered: no steering, so the knockback carries.
        if (_reaction.Staggered)
        {
            _followingSlope = false;
            if (_flight is null) Body.GravityScale = 1f;
            return;
        }

        if (config.Disposition == Disposition.Defensive && !_provoked)
        {
            Roam(dt, config);
            return;
        }

        if (!targetAlive)
        {
            EndCombo();
            _retreatRemaining = 0f;
            if (_flight is not null)
            {
                Body.LinearVelocity = Vector2f.Zero;
            }
            else if (_animator.Action is null)
            {
                Body.LinearVelocity = new(0f, Body.LinearVelocity.Y);
                FollowSlope(dt);
            }
            else
            {
                Body.LinearVelocity = new(0f, Body.LinearVelocity.Y);
            }
            return;
        }

        if (_flight is not null)
        {
            UpdateFlight(dt, targetPosition, targetCursed);
            return;
        }

        UpdateGroundSteering(dt, targetPosition, targetCursed, config);
        if (_animator.Action?.Name != CharacterAnimator.Pounce)
        {
            FollowSlope(dt);
        }
        else
        {
            _followingSlope = false;
            Body.GravityScale = 1f;
        }
    }

    private void UpdateFlight(float dt, Vector2f targetPosition, bool targetCursed)
    {
        var velocity = _flight!.Update(dt, Body.Position, targetPosition,
            _animator.Action, (float)_animator.ActionTime, Type.Control, ref _facing, _chargeBlocked, _recoveryAltitude);
        if (_animator.Action is null && _flight.Ready && _cooldown <= 0)
        {
            var swoopGoal = new Vector2f(targetPosition.X, MathF.Max(targetPosition.Y, _recoveryAltitude(targetPosition)));
            var hasSwoop = Character.Action(CharacterAnimator.CloseAttack) is not null;
            var primaryIsSwoop = Character.Action(CharacterAnimator.Attack)?.Cue("commit") is not null;
            var wantsSwoop = hasSwoop && _flightRandom is not null && _flightRandom.NextSingle() < Type.Control.Flight!.SwoopChance;
            var chosen = wantsSwoop && CanFly(swoopGoal - Body.Position)
                ? CharacterAnimator.CloseAttack
                : (!primaryIsSwoop ? HasClearShot(targetPosition) : CanFly(swoopGoal - Body.Position))
                    ? CharacterAnimator.Attack
                    : null;
            if (chosen is not null && TryStartAction(chosen, targetCursed))
            {
                _attackTarget = targetPosition;
                _flight.Begin(Body.Position);
                velocity = Vector2f.Zero;
            }
        }
        if (!CanFly(velocity * dt))
        {
            if (_animator.Action is not null && !_chargeBlocked)
            {
                _events.Add(new EnemyCue(Id, Root, "flight-stop"));
            }

            if (_animator.Action is not null)
            {
                _chargeBlocked = true;
            }

            velocity = Vector2f.Zero;
        }
        Body.LinearVelocity = velocity;
    }

    private void UpdateGroundSteering(float dt, Vector2f targetPosition, bool targetCursed, EnemyControl config)
    {
        if (_animator.Action is not null)
        {
            var at = (float)_animator.ActionTime;
            if (_animator.Action.Name == CharacterAnimator.Pounce)
            {
                // The takeoff cue supplies a single impulse. Let gravity and walls determine the flight.
                if (at < _animator.Action.RequireCue("takeoff").Seconds || at >= _animator.Action.RequireCue("land").Seconds)
                    Body.LinearVelocity = new(0, Body.LinearVelocity.Y);
                return;
            }
            var usesChargeMotion = config.ChargeSpeed > 0 && (config.ChargeRange <= 0 || IsChargeAction);
            var speed = usesChargeMotion && at >= ChargeStart && !_chargeBlocked
                ? config.ChargeSpeed * Realf.Clamp01(1 - (at - ChargeEnd) / config.BrakeSeconds) : 0;
            if (speed > 0 && config.RespectTerrain && !CanAdvance(dt, _facing, speed))
            {
                _chargeBlocked = true;
                speed = 0;
                _events.Add(new EnemyCue(Id, Root, "charge-stop"));
            }
            Body.LinearVelocity = new(_facing * speed * Scale, Body.LinearVelocity.Y);
            return;
        }
        var delta = targetPosition - Body.Position;
        if (Math.Abs(delta.X) > 1)
        {
            _facing = Math.Sign(delta.X);
        }

        var close = config.MeleeRange > 0 && Math.Abs(delta.X) <= config.MeleeRange * Scale;
        if (close) _retreatRemaining = 0;
        if (!close && config.RetreatRange > 0 && !_retreatUsed && Math.Abs(delta.X) < config.RetreatRange * Scale)
        {
            _retreatUsed = true;
            _retreatRemaining = config.RetreatSeconds + config.RetreatPause;
        }
        if (_retreatRemaining > 0)
        {
            _retreatRemaining = MathF.Max(0, _retreatRemaining - dt);
            var retreat = _retreatRemaining > config.RetreatPause ? -_facing : 0;
            if (config.RespectTerrain && retreat != 0 && !CanAdvance(dt, retreat))
            {
                retreat = 0;
            }

            Body.LinearVelocity = new(retreat * config.WalkSpeed * Scale, Body.LinearVelocity.Y);
            return;
        }
        var horizontalDistance = MathF.Abs(delta.X);
        var inHeight = MathF.Abs(delta.Y) < config.VerticalRange * Scale;
        var canPursue = horizontalDistance <= 14 * Scale;
        if (config.Hops)
        {
            Body.LinearVelocity = new(0, Body.LinearVelocity.Y);
            if (_cooldown <= 0 && inHeight && canPursue) TryHop(horizontalDistance, delta.Y);
            return;
        }
        var inRange = horizontalDistance <= config.Range * Scale && inHeight;
        var canCharge = !inRange && _cooldown <= 0 && config.ChargeRange > 0 && horizontalDistance <= config.ChargeRange * Scale && inHeight;
        // Cast once on approach, dive to close the gap and stay on foot in sword range.
        var canCast = !inRange && _cooldown <= 0 && config.ApproachCastRange > 0 && inHeight &&
            horizontalDistance <= config.ApproachCastRange * Scale && !_castOnApproach && HasClearShot(targetPosition);
        var canPounce = !canCast && !inRange &&
            _cooldown <= 0 && config.PounceRange > 0 && horizontalDistance <= config.PounceRange * Scale &&
            inHeight && CanPounce(delta);
        if (config.RespectTerrain && inRange && AttackPathBlocked(targetPosition))
        {
            inRange = false;
        }

        // The target got away before the next swing: the combo is over.
        if (!inRange && _cooldown <= 0) EndCombo();
        var attack = canCast ? CharacterAnimator.Attack : canPounce ? CharacterAnimator.Pounce :
            inRange ? _nextAction ?? (close ? CharacterAnimator.CloseAttack : CharacterAnimator.Attack) : CharacterAnimator.Charge;
        if (_cooldown <= 0 && (inRange || canCast || canPounce || (canCharge && ChargeLaneClear(dt, delta))) &&
            TryStartAction(attack, targetCursed))
        {
            _castOnApproach = canCast;
            _attackTarget = targetPosition;
            _retreatUsed = false;
            Body.LinearVelocity = new(0, Body.LinearVelocity.Y);
            return;
        }
        var move = inRange || !canPursue ? 0 : _facing;
        if (config.RespectTerrain && move != 0 && !CanAdvance(dt, move))
        {
            move = 0;
        }

        Body.LinearVelocity = new(move * config.WalkSpeed * Scale, Body.LinearVelocity.Y);
    }

    private bool AttackPathBlocked(Vector2f target)
    {
        // A mounted archer can see a target below its ledge. Melee needs a clear path at the target's height.
        if (!_shootsArrows) return LaunchBlocked(target);
        var aim = target - Body.Position;
        return aim.LengthSquared() > 0 && _physics.Raycast(Ray2D.Create(Body.Position, aim), aim.Length(), out _, _worldLayer, includeSensors: false);
    }

    private bool ChargeLaneClear(float dt, Vector2f toTarget) => CanAdvance(dt, _facing) &&
        !_physics.Raycast(Ray2D.Create(Body.Position, toTarget), toTarget.Length(), out _, _worldLayer, includeSensors: false);

    // Commit at crouch time. Shorten the approach if the full hop would land beyond a ledge.
    private void TryHop(float distance, float height)
    {
        var step = MathF.Min(distance, Type.Control.PounceRange * Scale);
        do
        {
            var aim = new Vector2f(_facing * step, height);
            if (CanPounce(aim))
            {
                _attackTarget = Body.Position + aim;
                TryStartAction(CharacterAnimator.Pounce);
                return;
            }
            step -= Scale;
        } while (step >= 2 * Scale);
    }

    // Stop short by the reach of the extended forepaws.
    private float PounceDistance(float deltaX) => MathF.Max(0, deltaX * _facing - .85f * Scale);

    private bool CanPounce(Vector2f delta)
    {
        if (MathF.Abs(Body.LinearVelocity.Y) > 1 || AttackPathBlocked(Body.Position + delta)) return false;
        var landing = Body.Position.X + _facing * PounceDistance(delta.X);
        var halfWidth = _movement.Width * Scale / 2 - 2;
        if (!Supported(Body.Position.X) || !Supported(landing - halfWidth) || !Supported(landing + halfWidth)) return false;

        // In a low tunnel, walk into swipe range instead of leaping into the ceiling.
        var flight = FlightSeconds(Character.Action(CharacterAnimator.Pounce)!);
        var rise = -_physics.Gravity.Y * flight * flight / 8;
        var bounds = Body.WorldBounds;
        var clearance = Rect2f.Create(new(MathF.Min(landing, Body.Position.X) - halfWidth, bounds.Min.Y + 1),
            new(MathF.Max(landing, Body.Position.X) + halfWidth, bounds.Max.Y + rise));
        return _collision.QueryBoxPenetrations(clearance, _queryColliders, _worldLayer, includeSensors: false) == 0;

        bool Supported(float x) => _collision.Overlap(GroundProbe, Similarity2D.FromTranslation(new(x, Body.WorldBounds.Min.Y - 3)),
            _overlaps, _worldLayer, includeSensors: false) > 0;
    }

    private static float FlightSeconds(CharacterAction leap) => leap.RequireCue("land").Seconds - leap.RequireCue("takeoff").Seconds;

    private float RecoveryAltitude(Vector2f target)
    {
        const float halfProbe = 2f;
        const float maxDrop = 800f;
        var columnMin = new Vector2f(target.X - halfProbe, target.Y - maxDrop - halfProbe);
        var columnMax = new Vector2f(target.X + halfProbe, target.Y + halfProbe);
        var column = Rect2f.Create(columnMin, columnMax);
        if (_collision.QueryBoxPenetrations(column, _queryColliders, _worldLayer, includeSensors: false) == 0)
            return target.Y;

        var top = float.NegativeInfinity;
        foreach (var collider in _queryColliders) top = MathF.Max(top, collider.WorldBounds.Max.Y);
        return top + MathF.Max(26f, _movement.Height * Scale * 0.5f + 4f);
    }

    private bool HasClearShot(Vector2f target)
    {
        var aim = target - Body.Position;
        return aim.LengthSquared() <= 1e-4f ||
            !_physics.Raycast(Ray2D.Create(Body.Position, aim), aim.Length(), out _, _worldLayer, includeSensors: false);
    }

    private bool CanFly(Vector2f displacement)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(displacement.Length() / 4f));
        var p0 = Body.Position + displacement * (1f / steps);
        var p1 = Body.Position + displacement;
        var half = _movement.Size * (Scale * 0.5f);
        return _collision.QuerySweptBoxPenetrations(p0, p1, half, _queryColliders, _worldLayer, includeSensors: false) == 0;
    }

    // Look beyond the leading foot by this tick's travel: do not walk off ledges or into walls, while allowing sloped ramps.
    private bool CanAdvance(float dt, int direction, float? speed = null)
    {
        var bounds = Body.WorldBounds;
        var x = Body.Position.X + direction *
            (_movement.Width * Scale / 2 + (speed ?? Type.Control.WalkSpeed) * Scale * dt + 3);
        if (CanAdvanceOnSlope(x, bounds))
        {
            return true;
        }

        if (_collision.Overlap(GroundProbe, Similarity2D.FromTranslation(new(x, bounds.Min.Y - 3)), _overlaps, _worldLayer, includeSensors: false) == 0)
        {
            return false;
        }

        return _collision.Overlap(GroundProbe, Similarity2D.FromTranslation(new(x, bounds.Min.Y + 8)), _overlaps, _worldLayer, includeSensors: false) == 0;
    }

    public void SyncAfterPhysics()
    {
        if (!_enabled)
        {
            return;
        }

        if (_followingSlope)
        {
            Body.LinearVelocity = new(Body.LinearVelocity.X, 0f);
            Body.GravityScale = 1f;
        }

        Evaluate(_dt, false);
        foreach (var e in _scratch)
        {
            if (IsAlive && e.IsCue && e.Name == "takeoff" && _animator.Action is { Name: CharacterAnimator.Pounce } leap)
            {
                var flight = FlightSeconds(leap);
                var distance = PounceDistance(_attackTarget.X - Body.Position.X);
                Body.LinearVelocity = new(_facing * distance / flight, -.5f * _physics.Gravity.Y * flight);
            }
            if (e.Sound is { } sound && !(IsChargeAction && _chargeBlocked && e.Name == "brake"))
            {
                _events.Add(new EnemyCue(Id, Root, sound));
            }

            if (IsAlive && e.IsCue && e.Name == CharacterAnimator.Launch && _animator.Action is { Projectile: { } shot } action)
            {
                var (Mount, Offset) = action.LaunchAnchor ?? throw new InvalidDataException($"'{Character.Name}' action '{action.Name}' needs a launch anchor.");
                Launch(shot, Pose.Place(Pose.MountPoint(Mount, Offset)) * Scale);
            }
        }
        if (_animator.ActionComplete)
        {
            _release = _casting is not null;
            _animator.EndAction();
        }
    }

    private void Evaluate(float dt, bool initial)
    {
        _scratch.Clear();
        // Contact counts even with vertical speed when climbing a ramp or riding a moving platform.
        // In the air nothing is held from one step to the next, so the feet plant afresh where they land. The platform
        // carried the body before _rootBefore was taken, so the distance walked is already the body's own.
        var ground = initial ? null : GroundSupport.Velocity(_physics.LastContacts, Body, _canStandOn);
        var root = Root;
        var grounded = _followingSlope || ground is not null || MathF.Abs(Body.LinearVelocity.Y) < 1;
        var airborne = _flight is not null || !initial && !grounded;
        if (!airborne && ground is { } carry && carry != Vector2f.Zero)
        {
            _animator.Carry(carry * dt / Scale);
        }

        var moved = Vector2f.Distance(root, _rootBefore) / Scale;
        var role = IsAlive && grounded && _flight is null && !Type.Control.Hops && MathF.Abs(Body.LinearVelocity.X) > 1 ? CharacterAnimator.Walk : CharacterAnimator.Idle;
        var flapping = Type.Control.Roaming == RoamingMotion.Flit && airborne;
        if (flapping) role = "flit";
        if (IsChargeAction)
        {
            var at = _animator.ActionTime;
            role = _chargeBlocked || at >= ChargeEnd ? CharacterAnimator.ChargeBrake :
                at >= ChargeStart ? CharacterAnimator.ChargeRush : CharacterAnimator.ChargeWindup;
        }
        // A reaction role wins; otherwise dead, or airborne without an action, holds the current pose as the explicit fallback.
        var reaction = _reaction.Role(Character, IsAlive);
        var hold = !initial && reaction is null && (!IsAlive || !flapping && _flight is null && !grounded && _animator.Action is null);

        // Keep the upright movement box on its uphill corner. The pose instead sits between the feet,
        // so a wide animal can lean down a ramp without its downhill paws hanging in space.
        var origin = root;
        var terrainY = root.Y;
        var pitch = 0f;
        var supported = _grounding is not null && (_followingSlope || ground is not null) &&
            _grounding.SampleTerrain(root, _facing, out terrainY, out pitch, out _);
        if (_grounding is not null)
            origin = _grounding.Orient(dt, _facing, root, supported, terrainY, pitch, velocityY: 0f);

        _animator.Step(dt, origin / Scale, _facing, reaction ?? (hold ? _animator.Role : role), grounded && _flight is null ? moved : 0, hold, _scratch,
            _reaction.Expression(IsAlive), planted: !airborne, rotation: _grounding?.Pitch ?? 0f);

        if (supported && _grounding is not null)
        {
            var walkSpeed = MathF.Max(.1f, Type.Control.WalkSpeed) * Scale;
            _grounding.ApplyPosture(true, root, terrainY, MathF.Abs(Body.LinearVelocity.X) / walkSpeed);
        }
        else if (!airborne)
        {
            ConformSnakeSpine(dt);
        }

        SyncColliders();
    }

    /// <summary>The pose/collider synchronization point: the registered colliders follow the final pose the animator just produced.</summary>
    private void SyncColliders()
    {
        _animator.ActiveHits(_openHits);
        Colliders.Sync(Pose, _chargeBlocked ? null : _openHits, _animator.ActionStep, Body.Position, IsAlive, GuardUp);
    }

    /// <summary>Whether the shield is up: alive, not staggered and the action has not passed its guard-open event.</summary>
    private bool GuardUp
    {
        get
        {
            if (!IsAlive || _reaction.Staggered || !Colliders.HasGuard)
            {
                return false;
            }

            var open = _animator.Action?.Cue(Type.GuardOpenCue);
            return open is null || _animator.ActionTime < open.Seconds;
        }
    }

    private bool CanStandOn(RigidBody2D other) => other.MotionType != BodyMotionType2D.Dynamic && !other.IsSensor && _physics.CanCollide(Body, other);

    private void Launch(Projectile projectile, Vector2f from)
    {
        if (LaunchBlocked(from))
        {
            _events.Add(new EnemyCue(Id, from, "blocked"));
            return;
        }
        // Aimed at where the target was when the action began. A set flight time lobs it; otherwise its speed says how long it takes.
        var aim = _attackTarget - from;
        var seconds = projectile.FlightSeconds > 0 ? projectile.FlightSeconds : MathF.Max(.05f, aim.Length() / (projectile.Speed * Scale));
        var velocity = aim / seconds + new Vector2f(0, projectile.Gravity * Scale * seconds / 2);
        // Up close the target can be inside the bow's reach, even behind the release point.
        if (projectile.Id == ProjectileId.Arrow && velocity.X * _facing < MinimumArrowForwardSpeed)
            velocity = new(_facing * MinimumArrowForwardSpeed, velocity.Y);
        _shots.Launch(projectile, Scale, from, velocity);
    }

    /// <summary>Terrain between the body's centre line and a point: nothing held through a wall is launched beyond it.</summary>
    private bool LaunchBlocked(Vector2f point)
    {
        const float halfProbe = 2f;
        var min = new Vector2f(MathF.Min(Body.Position.X, point.X) - halfProbe, point.Y - halfProbe);
        var max = new Vector2f(MathF.Max(Body.Position.X, point.X) + halfProbe, point.Y + halfProbe);
        return _collision.QueryBoxPenetrations(Rect2f.Create(min, max), _queryColliders, _worldLayer, includeSensors: false) > 0;
    }

    /// <summary>Flies what it has shot or thrown one step.</summary>
    public void AdvanceShots()
    {
        if (_enabled)
        {
            _shots.Advance(_dt);
            Magic?.Advance(_dt);
        }
    }

    // Like the player's cast, even the last frame can be interrupted by damage.
    internal void ResolveCast(Combat.Combat combat)
    {
        if (!_release || _casting is not { } spell) return;
        _release = false;
        _casting = null;
        Magic!.Launch(spell, new(Position, Position, CastingHand, _facing), combat);
    }

    internal void ResetSpells()
    {
        _casting = null;
        _release = false;
        Magic?.Reset();
    }

    /// <summary>Its guard faces a blow from the side it is turned to.</summary>
    public bool GuardFaces(Vector2f from) => (from.X - Body.Position.X) * _facing > 0;

    public void OnBlocked(Vector2f position)
    {
        if (Type.BlockSound is { } blockSound)
        {
            _events.Add(new EnemyCue(Id, position, blockSound));
        }
    }

    public bool TakeDamage(int damage, Vector2f knockback, bool preserveCast = false)
    {
        if (!Health.Damage(damage))
        {
            return false;
        }

        _provoked = true;
        _reaction.Wince(Type.HurtSeconds);
        if (IsAlive && preserveCast && _casting is not null) return true;
        _casting = null;
        _release = false;
        if (IsAlive && !_chargeBlocked && _animator.Action is { } action && _animator.ActionTime < action.UninterruptibleUntil)
        {
            return true;
        }

        // A hit interrupts an attack and staggers; contacts are released and re-captured from the next pose.
        EndCombo();
        if (IsAlive)
        {
            _reaction.Hit(_animator, Math.Sign(knockback.X));
        }
        else
        {
            _reaction.Die(_animator, Math.Sign(knockback.X));
        }
        // Publish the reaction pose on the damage tick; collision and rendering continue to share it.
        Evaluate(0, false);
        Body.LinearVelocity = IsAlive ? knockback / Type.KnockbackResistance : Vector2f.Zero;
        if (!IsAlive)
        {
            Body.IsCollider = false;
            Body.MotionType = BodyMotionType2D.Static;
        }
        return true;
    }

    /// <summary>Moves what happened this tick onto the end of <paramref name="events"/>.</summary>
    public void DrainEvents(List<WorldEvent> events)
    {
        events.AddRange(_events);
        _events.Clear();
    }
}
