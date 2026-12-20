using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

public sealed partial class Arsenal
{
    private const int AllSpellSlotsMask = (1 << SpellLoadout.SlotCount) - 1;
    private const float GroundProbeMaxDistance = 240f;

    private readonly Health _spellHealth;
    private readonly SpellTuning _spellTuning;
    private readonly Func<Vector2f> _spellPosition;
    private readonly PlayerShots _energyBolts;
    private readonly PlayerShots _fireballs;
    private readonly StickyBlasts _explodes;
    private readonly MeteorSwarm _meteors;
    private readonly Projectile _energyBoltProjectile;
    private readonly Projectile _fireballProjectile;
    private readonly Attack _lightningAttack;
    private readonly Attack _flamestrikeAttack;
    private readonly List<Collider2D> _rayCandidates = [];
    private readonly List<Collider2D> _wallCandidates = [];
    private readonly HashSet<EntityId2D> _seenTargets = [];
    private readonly Vector2f _blastLaunchPoint;
    private int _energy;
    private double _energyRecharge;
    private SpellId _castSpell;
    private int _castSlot = -1;
    private float _castElapsed;
    private bool _spellReady;
    private bool _castButtonReleased;
    private int _healNeedsReleaseMask;

    public SpellLoadout Spells { get; private set; } = SpellLoadout.Starting;
    internal bool IsCasting => _castSpell != SpellId.None && !_spellReady;
    private bool RangedBusy => _ranged.IsCharging || _ranged.CaptureActionState().IsActive;

    public void EquipSpells(SpellLoadout spells)
    {
        if (Spells == spells) return;
        CancelCast();
        Spells = spells;
    }

    public SpellState CaptureSpellState()
    {
        var duration = _castSpell != SpellId.None ? _spellTuning.CastSecondsOf(_castSpell) : 0f;
        var progress = _castSpell == SpellId.None ? 0f
            : _spellReady ? 1f
            : duration > 0f ? Realf.Clamp01(_castElapsed / duration) : 0f;

        return new(_energy, _spellTuning.MaximumEnergy)
        {
            Equipped = Spells,
            ActiveSpell = _castSpell,
            ActiveSlot = _castSlot,
            IsCasting = IsCasting,
            IsSpellReady = _spellReady,
            CastProgress = progress,
            Slot1Cost = _spellTuning.CostOf(Spells.Slot1),
            Slot2Cost = _spellTuning.CostOf(Spells.Slot2),
            Slot3Cost = _spellTuning.CostOf(Spells.Slot3),
            Slot4Cost = _spellTuning.CostOf(Spells.Slot4),
            EnergyBolts = _energyBolts.Capture(),
            Fireballs = _fireballs.Capture(),
            ExplodeShots = _explodes.Shots.Capture(),
            ExplodeCharges = _explodes.Capture(),
            Meteors = _meteors.Capture()
        };
    }

    internal void SetSpellInput(PlayerCommand command, PlayerCommand previous, bool canStartCast)
    {
        for (var slot = 0; slot < SpellLoadout.SlotCount; slot++)
        {
            if (!command.IsSpellHeld(slot))
            {
                _healNeedsReleaseMask &= ~(1 << slot);
            }
        }

        if (_castSpell != SpellId.None)
        {
            // Only the original press can hold an offensive spell. A tap commits to firing at completion.
            if (!SpellCatalog.IsSelfCast(_castSpell))
            {
                _castButtonReleased |= !command.IsSpellHeld(_castSlot);
            }
            return;
        }

        if (!canStartCast || RangedBusy || IsMeleeAttackActive || !_spellHealth.IsAlive) return;

        for (var slot = 0; slot < SpellLoadout.SlotCount; slot++)
        {
            var spell = Spells[slot];
            if (spell == SpellId.None) continue;
            var cost = _spellTuning.CostOf(spell);
            var held = command.IsSpellHeld(slot);
            if (!held || _energy < cost) continue;

            if (SpellCatalog.IsSelfCast(spell))
            {
                if ((_healNeedsReleaseMask & (1 << slot)) == 0 && _spellHealth.Current < _spellHealth.Maximum)
                {
                    _castSpell = spell;
                    _castSlot = slot;
                    Publish(new HealStarted(_spellPosition()) { Spell = spell });
                    return;
                }
            }
            else if (!previous.IsSpellHeld(slot))
            {
                _castSpell = spell;
                _castSlot = slot;
                return;
            }
        }
    }

    private void CancelCast()
    {
        if (SpellCatalog.IsSelfCast(_castSpell))
        {
            Publish(new HealCancelled(_spellPosition()) { Spell = _castSpell });
        }
        ClearSpell();
    }

    private void ClearSpell()
    {
        _castSpell = SpellId.None;
        _castSlot = -1;
        _castElapsed = 0;
        _spellReady = _castButtonReleased = false;
    }

    private bool SpendEnergy(int amount)
    {
        if (_energy < amount)
        {
            return false;
        }

        _energy -= amount;
        return true;
    }

    private void RechargeEnergy(float deltaSeconds)
    {
        // Retain fractional points across fixed ticks, but never bank recharge at full capacity.
        _energyRecharge = Math.Min(_spellTuning.MaximumEnergy - _energy,
            _energyRecharge + (double)deltaSeconds * _spellTuning.EnergyPerSecond);
        var restored = (int)_energyRecharge;
        _energy += restored;
        _energyRecharge -= restored;
    }

    internal void ResolveStickyBlasts(Combat.Combat combat, float dt) => _explodes.DetonateDueCharges(combat, dt);

    internal void ResolveMeteors(Combat.Combat combat, float dt) => _meteors.Update(combat, dt);

    // Damage on the last casting tick can still interrupt. Once ready, only release is required.
    internal void ResolveCast(float facing, Combat.Combat? combat = null)
    {
        if (_castSpell == SpellId.None || (_spellReady && !_castButtonReleased)) return;
        var spell = _castSpell;
        var isSelfCast = SpellCatalog.IsSelfCast(spell);
        var duration = _spellTuning.CastSecondsOf(spell);
        var cost = _spellTuning.CostOf(spell);

        if (_castElapsed + .000001f < duration) return;
        if (!isSelfCast && !_castButtonReleased)
        {
            _spellReady = true;
            return;
        }
        if (!_spellHealth.IsAlive || (isSelfCast && _spellHealth.Current >= _spellHealth.Maximum) || !SpendEnergy(cost))
        {
            CancelCast();
            return;
        }

        ClearSpell();
        var owner = _spellPosition();
        if (isSelfCast)
        {
            var amount = _spellHealth.Heal(Math.Max(1, (int)MathF.Round(_spellHealth.Maximum * _spellTuning.HealFractionOf(spell))));
            Publish(new HealCompleted(owner, amount) { Spell = spell });
            return;
        }

        var from = owner + new Vector2f(facing * _blastLaunchPoint.X, _blastLaunchPoint.Y) + SeatLift();
        switch (spell)
        {
            case SpellId.EnergyBolt:
                Publish(new EnergyBoltFired(from));
                _energyBolts.Launch(_energyBoltProjectile, owner, from, facing);
                break;
            case SpellId.Fireball:
                Publish(new FireballFired(from));
                _fireballs.Launch(_fireballProjectile, owner, from, facing);
                break;
            case SpellId.Explode:
                _explodes.Launch(owner, from, facing);
                break;
            case SpellId.Lightning:
                ResolveLightning(owner, from, facing, combat);
                break;
            case SpellId.Flamestrike:
                ResolveFlamestrike(owner, from, facing, combat);
                break;
            case SpellId.Poison:
                ResolvePoison(owner, from, facing, combat);
                break;
            case SpellId.MeteorSwarm:
                _meteors.Launch(owner + SeatLift(), facing);
                break;
        }
    }

    private void ResolvePoison(Vector2f owner, Vector2f from, float facing, Combat.Combat? combat)
    {
        var rayOrigin = owner + SeatLift();
        CastSpellSlab(rayOrigin, facing, combat, out var target, out _, out var wallHit);
        if (target is not null && combat is not null)
        {
            combat.Statuses.Apply(new PoisonStatusEffect(
                target,
                _ownerBody.EntityId,
                _ownerFaction,
                _spellTuning.PoisonTickDamage,
                _spellTuning.PoisonTickIntervalSeconds,
                _spellTuning.PoisonTickCount));
            Publish(new PoisonCast(target.Position, target.Id, from));
        }
        else
        {
            var missPoint = wallHit ?? (rayOrigin + new Vector2f(facing * MathF.Min(_spellTuning.RayRange, 220f), 0f));
            Publish(new PoisonCast(missPoint, default, from));
        }
    }

    private void ResolveLightning(Vector2f owner, Vector2f from, float facing, Combat.Combat? combat)
    {
        var rayOrigin = owner + SeatLift();
        CastSpellSlab(rayOrigin, facing, combat, out var target, out var hitPoint, out var wallHit);
        if (target is not null && combat is not null)
        {
            _lightningAttack.From = owner;
            _lightningAttack.Sequence++;
            _lightningAttack.Knockback = t => Attack.Away(t, owner.X, 180f, 220f);
            combat.DetonateOn(target, _lightningAttack, hitPoint);
            Publish(new LightningStruck(target.Position, target.Id, from));
        }
        else
        {
            var missPoint = wallHit ?? (rayOrigin + new Vector2f(facing * MathF.Min(_spellTuning.RayRange, 220f), 0f));
            Publish(new LightningStruck(missPoint, default, from));
        }
    }

    private void ResolveFlamestrike(Vector2f owner, Vector2f from, float facing, Combat.Combat? combat)
    {
        var rayOrigin = owner + SeatLift();
        CastSpellSlab(rayOrigin, facing, combat, out var target, out var hitPoint, out var wallHit);
        if (target is not null && combat is not null)
        {
            _flamestrikeAttack.From = owner;
            _flamestrikeAttack.Sequence++;
            _flamestrikeAttack.Knockback = t => Attack.Away(t, owner.X, 200f, 290f);
            combat.DetonateOn(target, _flamestrikeAttack, hitPoint);
            var groundPoint = FindGroundBeneath(target);
            Publish(new FlamestrikeHit(target.Position, groundPoint, target.Id, from));
        }
        else
        {
            var missPoint = wallHit ?? (rayOrigin + new Vector2f(facing * MathF.Min(_spellTuning.RayRange, 220f), 0f));
            Publish(new FlamestrikeHit(missPoint, missPoint, default, from));
        }
    }

    private void CastSpellSlab(
        Vector2f rayOrigin,
        float facing,
        Combat.Combat? combat,
        out ICombatant? target,
        out Vector2f hitPoint,
        out Vector2f? wallHit)
    {
        target = null;
        hitPoint = rayOrigin;
        wallHit = null;

        if (combat is not null)
        {
            var minX = facing > 0f ? rayOrigin.X : rayOrigin.X - _spellTuning.RayRange;
            var maxX = facing > 0f ? rayOrigin.X + _spellTuning.RayRange : rayOrigin.X;
            var slab = Rect2f.Create(
                new(minX, rayOrigin.Y - _spellTuning.RayHalfHeight),
                new(maxX, rayOrigin.Y + _spellTuning.RayHalfHeight));

            var enemyFaction = _ownerFaction == Faction.Player ? Faction.Enemy : Faction.Player;
            _collision.QueryBounds(slab, _rayCandidates, Layers.Hurt(enemyFaction), includeSensors: true);
            _seenTargets.Clear();

            var bestDistSq = float.PositiveInfinity;
            for (var i = 0; i < _rayCandidates.Count; i++)
            {
                var candidate = combat.Combatants.Find(_rayCandidates[i].EntityId);
                if (candidate is not { IsAlive: true } || candidate.Faction == _ownerFaction) continue;
                if (!_seenTargets.Add(candidate.Id)) continue;

                var distSq = Vector2f.DistanceSquared(rayOrigin, candidate.Position);
                if (distSq >= bestDistSq) continue;
                if (!IsLineOfSightClear(rayOrigin, candidate.Position)) continue;

                bestDistSq = distSq;
                target = candidate;
                hitPoint = candidate.Position;
            }

            if (target is not null) return;
        }

        // Fallback: snap miss/wall-blocked sparks to the nearest solid wall straight ahead.
        var ray = Ray2D.Create(rayOrigin, new Vector2f(facing, 0f));
        var wallDist = _spellTuning.RayRange;
        _collision.QueryRay(ray, wallDist, _wallCandidates, _worldLayer, includeSensors: false);
        for (var i = 0; i < _wallCandidates.Count; i++)
        {
            var collider = _wallCandidates[i];
            if (collider.ContainsWorldPoint(rayOrigin))
            {
                wallHit = rayOrigin;
                return;
            }
            if (collider.TryRaycast(ray, wallDist, out var hit) && hit.Distance <= wallDist)
            {
                wallDist = hit.Distance;
                wallHit = hit.Point;
            }
        }
    }

    private bool IsLineOfSightClear(Vector2f rayOrigin, Vector2f aimPoint)
    {
        var delta = aimPoint - rayOrigin;
        var dist = delta.Length();
        if (dist <= 0.001f) return true;

        var losRay = Ray2D.Create(rayOrigin, delta / dist);
        _collision.QueryRay(losRay, dist, _wallCandidates, _worldLayer, includeSensors: false);
        for (var i = 0; i < _wallCandidates.Count; i++)
        {
            var collider = _wallCandidates[i];
            if (collider.ContainsWorldPoint(rayOrigin)) return false;
            if (collider.TryRaycast(losRay, dist, out var wall) && wall.Distance < dist) return false;
        }
        return true;
    }

    private Vector2f FindGroundBeneath(ICombatant target)
    {
        var downRay = Ray2D.Create(target.Position, new Vector2f(0f, -1f));
        var bestDist = GroundProbeMaxDistance;
        Vector2f? ground = null;

        _collision.QueryRay(downRay, bestDist, _rayCandidates, _worldLayer, includeSensors: false);
        for (var i = 0; i < _rayCandidates.Count; i++)
        {
            var collider = _rayCandidates[i];
            if (collider.TryRaycast(downRay, bestDist, out var hit) && hit.Distance < bestDist)
            {
                bestDist = hit.Distance;
                ground = hit.Point;
            }
        }

        return ground ?? new Vector2f(target.Position.X, target.Body.WorldBounds.Min.Y);
    }
}
