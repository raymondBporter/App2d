using App2d.Core;
using App2d.Core.Collision;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;

namespace App2d.Simulation.Spells;

/// <summary>Owner is the body position. Origin includes the saddle lift. Hand is the release point.</summary>
internal readonly record struct SpellLaunch(Vector2f Owner, Vector2f Origin, Vector2f Hand, float Facing);

/// <summary>Delivers offensive spells for either faction. Fuses and meteor impacts have separate combat phases.</summary>
internal sealed class SpellProjectiles
{
    private sealed record Flight(Projectile Projectile, PlayerShots Shots, Func<Vector2f, WeaponEvent> Fired);

    private readonly Dictionary<SpellId, Flight> _flights = [];
    private readonly StickyBlasts _explodes;
    private readonly TargetedSpells _targeted;
    private readonly MeteorSwarm _meteors;
    private readonly Action<WeaponEvent> _publish;
    private readonly Func<ICombatant, StatusEffect> _curse;
    private readonly Random _dartRoll;
    private readonly float _interruptChance;

    public SpellProjectiles(CollisionSystem2D collision, EntityId2D owner, Faction faction, CollisionMask worldLayer,
        HeroCombat hero, SpellTuning tuning, Action<WeaponEvent> publish)
    {
        _publish = publish;
        _curse = target => new CurseStatusEffect(target, owner, faction, tuning.CurseDuration, tuning.CurseReduction);
        _dartRoll = new(owner.Value.GetHashCode());
        _interruptChance = tuning.MagicDartInterruptChance;
        _targeted = new(collision, owner, faction, worldLayer, tuning, publish);
        var blast = hero.BlastProjectile;
        Register(SpellId.Curse, blast with { Size = new(.34f), Speed = 12f, Lifetime = 1.5f },
            static point => new CurseFired(point), static point => new CurseImpact(point));
        Register(SpellId.MagicDart, blast with { Size = new(.28f, .14f), Speed = 26f, Lifetime = .8f },
            static point => new MagicDartFired(point), static point => new MagicDartImpact(point));
        Register(SpellId.EnergyBolt, blast,
            static point => new EnergyBoltFired(point), static point => new EnergyBoltImpact(point));
        Register(SpellId.Fireball, blast with { Size = new(.36f, .36f), Speed = 23f, Lifetime = 1f },
            static point => new FireballFired(point), static point => new FireballImpact(point));
        var scale = hero.WorldUnitsPerModelUnit;
        Register(SpellId.Telekinesis, blast with
        {
            Size = new(Telekinesis.Radius * 2 / scale), Speed = Telekinesis.Speed / scale,
            Gravity = HeldRockState.Gravity / scale, Lifetime = 2
        }, static point => new RockThrown(point), static point => new RockShattered(point));
        _explodes = new(collision, owner, faction, worldLayer, hero, tuning, publish);
        _meteors = new(collision, owner, faction, worldLayer, tuning, publish);

        void Register(SpellId id, Projectile projectile, Func<Vector2f, WeaponEvent> fired, Func<Vector2f, WeaponEvent> impact)
        {
            var shots = new PlayerShots(collision, owner, worldLayer, hero.WorldUnitsPerModelUnit,
                (point, _, _) => publish(impact(point)), faction);
            _flights.Add(id, new(projectile with { Strike = new(tuning.DamageOf(id)) }, shots, fired));
        }
    }

    public void ThrowRock(HeldRockState rock)
    {
        var flight = _flights[SpellId.Telekinesis];
        _publish(flight.Fired(rock.Position));
        flight.Shots.Launch(flight.Projectile, rock.Position, rock.Velocity);
    }

    public void Launch(SpellDefinition spell, SpellLaunch launch, Combat.Combat? combat = null)
    {
        switch (spell.Delivery)
        {
            case SpellDelivery.RaycastSky or SpellDelivery.RaycastGround or SpellDelivery.RaycastStatus:
                _targeted.Resolve(spell.Delivery, launch, combat);
                break;
            // Mages throw straight from their casting hand. The player releases a guided stone via ThrowRock.
            case SpellDelivery.Projectile or SpellDelivery.ThrowRock:
                var flight = _flights[spell.Id];
                _publish(flight.Fired(launch.Hand));
                var shot = flight.Shots.Launch(flight.Projectile, launch.Owner, launch.Hand, launch.Facing);
                if (shot is null) break;
                if (spell.Id == SpellId.Curse) shot.Attack.StatusOnHit = _curse;
                if (spell.Id == SpellId.MagicDart) shot.Attack.PreserveCast = _dartRoll.NextSingle() >= _interruptChance;
                break;
            case SpellDelivery.StickyExplode:
                _explodes.Launch(launch.Owner, launch.Hand, launch.Facing);
                break;
            case SpellDelivery.SkyBarrage:
                _meteors.Launch(launch.Origin, launch.Facing);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(spell));
        }
    }

    public void Advance(float dt)
    {
        foreach (var flight in _flights.Values) flight.Shots.Update(dt);
        _explodes.Shots.Update(dt);
    }

    public void ResolveStickyBlasts(Combat.Combat combat, float dt) => _explodes.DetonateDueCharges(combat, dt);
    public void ResolveMeteors(Combat.Combat combat, float dt) => _meteors.Update(combat, dt);

    public void AppendActiveHitboxes(List<Collider2D> hitboxes)
    {
        foreach (var flight in _flights.Values) flight.Shots.AppendActiveHitboxes(hitboxes);
        _explodes.Shots.AppendActiveHitboxes(hitboxes);
    }

    public SpellState Capture(SpellState casting) => casting with
    {
        EnergyBolts = _flights[SpellId.EnergyBolt].Shots.Capture(),
        Curses = _flights[SpellId.Curse].Shots.Capture(),
        MagicDarts = _flights[SpellId.MagicDart].Shots.Capture(),
        Fireballs = _flights[SpellId.Fireball].Shots.Capture(),
        ThrownRocks = _flights[SpellId.Telekinesis].Shots.Capture(),
        ExplodeShots = _explodes.Shots.Capture(),
        ExplodeCharges = _explodes.Capture(),
        Meteors = _meteors.Capture()
    };

    public void Reset()
    {
        foreach (var flight in _flights.Values) flight.Shots.Reset();
        _explodes.Reset();
        _meteors.Reset();
    }
}
