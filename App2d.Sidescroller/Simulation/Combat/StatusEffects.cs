using App2d.Core;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Validation;

namespace App2d.Simulation.Combat;

public enum StatusEffectKind
{
    Poison,
    Curse
}

/// <summary>
/// A timed gameplay effect attached to a combatant. Subclasses drive per-tick behavior
/// (damage over time, stat multipliers, etc.) while presentation receives snapshots of active effects.
/// </summary>
public abstract class StatusEffect
{
    protected StatusEffect(StatusEffectKind kind, ICombatant target, EntityId2D source, Faction sourceFaction)
    {
        Ensure.NotNull(target);
        Ensure.ThrowIf(!source.IsValid, "A status effect needs a valid source entity.", nameof(source));
        Kind = kind;
        Target = target;
        Source = source;
        SourceFaction = sourceFaction;
    }

    public StatusEffectKind Kind { get; }
    public ICombatant Target { get; }
    public EntityId2D TargetId => Target.Id;
    public EntityId2D Source { get; }
    public Faction SourceFaction { get; }
    public bool IsExpired { get; protected set; }
    public abstract float RemainingFraction { get; }

    public virtual float MoveSpeedMultiplier => 1f;
    public virtual float DamageDealtMultiplier => 1f;
    public virtual float DamageTakenMultiplier => 1f;

    public virtual void OnApplied()
    {
    }

    public abstract void Update(float dt, Combat combat, List<WorldEvent> events);

    public virtual void OnExpired()
    {
    }

    public virtual bool TryRefresh(StatusEffect incoming) => false;
}

/// <summary>Reapplying replaces the timer. Only health above the new cap is clipped.</summary>
public sealed class CurseStatusEffect(ICombatant target, EntityId2D source, Faction faction, float duration, float reduction)
    : StatusEffect(StatusEffectKind.Curse, target, source, faction)
{
    private double _remaining = duration;
    public override float RemainingFraction => Realf.Clamp01((float)(_remaining / duration));
    public override void OnApplied() => Target.Health.SetMaximumReduction(reduction);
    public override void OnExpired() => Target.Health.SetMaximumReduction(0);

    public override void Update(float dt, Combat combat, List<WorldEvent> events)
    {
        _remaining -= dt;
        IsExpired = _remaining <= 1e-6;
    }
}

/// <summary>Deals periodic poison damage after waiting one full interval per tick.</summary>
public sealed class PoisonStatusEffect : StatusEffect
{
    private readonly Attack _attack;
    private int _tickDamage;
    private bool _greater;
    private double _intervalSeconds;
    private int _totalTicks;
    private int _remainingTicks;
    private double _elapsedSinceTick;

    public PoisonStatusEffect(
        ICombatant target,
        EntityId2D source,
        Faction sourceFaction,
        int tickDamage,
        float tickIntervalSeconds,
        int totalTicks,
        bool greater = false)
        : base(StatusEffectKind.Poison, target, source, sourceFaction)
    {
        Ensure.Positive(tickDamage);
        Ensure.Positive(tickIntervalSeconds);
        Ensure.Positive(totalTicks);

        _tickDamage = tickDamage;
        _greater = greater;
        _intervalSeconds = tickIntervalSeconds;
        _totalTicks = totalTicks;
        _remainingTicks = totalTicks;
        _attack = new(source, sourceFaction)
        {
            Damage = tickDamage,
            Knockback = static _ => Vector2f.Zero
        };
    }

    public int RemainingTicks => _remainingTicks;
    public int TotalTicks => _totalTicks;
    public float IntervalSeconds => (float)_intervalSeconds;

    public override float RemainingFraction
    {
        get
        {
            var total = _totalTicks * _intervalSeconds;
            if (total <= 0) return 0f;
            var remaining = _remainingTicks * _intervalSeconds - _elapsedSinceTick;
            return Realf.Clamp01((float)(remaining / total));
        }
    }

    public override void Update(float dt, Combat combat, List<WorldEvent> events)
    {
        if (IsExpired || !Target.IsAlive)
        {
            IsExpired = true;
            return;
        }

        _elapsedSinceTick += dt;
        if (_elapsedSinceTick + 1e-6 < _intervalSeconds)
        {
            return;
        }

        _elapsedSinceTick = Math.Max(0, _elapsedSinceTick - _intervalSeconds);
        _remainingTicks--;

        // Carry half points to the next tick so 1.5x a one-point poison alternates 1, 2.
        if (_greater)
        {
            var evenTick = (_totalTicks - _remainingTicks) % 2 == 0;
            _attack.Damage = _tickDamage + _tickDamage / 2 + (evenTick ? _tickDamage % 2 : 0);
        }

        var position = Target.Position;
        _attack.From = position;
        _attack.Sequence++;
        combat.DetonateOn(Target, _attack, position);
        events.Add(new StatusEffectTicked(Target.Id, position, Kind));

        if (_remainingTicks <= 0 || !Target.IsAlive)
        {
            IsExpired = true;
        }
    }

    public override bool TryRefresh(StatusEffect incoming)
    {
        if (incoming is not PoisonStatusEffect poison)
        {
            return false;
        }

        _tickDamage = poison._tickDamage;
        _greater = poison._greater;
        _intervalSeconds = poison._intervalSeconds;
        _totalTicks = poison._totalTicks;
        _remainingTicks = poison._totalTicks;
        _elapsedSinceTick = 0;
        _attack.Damage = poison._tickDamage;
        IsExpired = false;
        return true;
    }
}

/// <summary>One active status and the space its target occupies, without a reference to the live combatant.</summary>
public readonly record struct StatusState(EntityId2D TargetId, StatusEffectKind Kind, Rect2f Bounds, float RemainingFraction);

/// <summary>Tracks all active status effects in the world and updates them once per fixed tick.</summary>
public sealed class StatusEffects
{
    private readonly List<StatusEffect> _active = [];

    public IReadOnlyList<StatusEffect> Active => _active;

    /// <summary>Copies active statuses on living, enabled targets into a reusable buffer.</summary>
    public void CaptureActive(List<StatusState> states)
    {
        states.Clear();
        foreach (var effect in _active)
        {
            if (effect.IsExpired || !effect.Target.IsAlive || effect.Target is Enemies.Enemy { IsEnabled: false }) continue;
            states.Add(new(effect.TargetId, effect.Kind, effect.Target.Body.WorldBounds, effect.RemainingFraction));
        }
    }

    public void Apply(StatusEffect effect)
    {
        Ensure.NotNull(effect);
        if (!effect.Target.IsAlive)
        {
            return;
        }

        for (var i = 0; i < _active.Count; i++)
        {
            var existing = _active[i];
            if (existing.TargetId != effect.TargetId || existing.Kind != effect.Kind)
            {
                continue;
            }

            if (existing.TryRefresh(effect))
            {
                return;
            }

            existing.OnExpired();
            _active[i] = effect;
            effect.OnApplied();
            return;
        }

        _active.Add(effect);
        effect.OnApplied();
    }

    public void Update(float dt, Combat combat, List<WorldEvent> events)
    {
        for (var i = 0; i < _active.Count;)
        {
            var effect = _active[i];
            if (effect.IsExpired || !effect.Target.IsAlive || !ReferenceEquals(combat.Combatants.Find(effect.TargetId), effect.Target))
            {
                _active.RemoveAt(i);
                effect.OnExpired();
                events.Add(new StatusEffectExpired(effect.TargetId, effect.Target.Position, effect.Kind));
                continue;
            }

            if (effect.Target is Enemies.Enemy { IsEnabled: false })
            {
                i++;
                continue;
            }

            effect.Update(dt, combat, events);
            if (effect.IsExpired || !effect.Target.IsAlive)
            {
                _active.RemoveAt(i);
                effect.OnExpired();
                events.Add(new StatusEffectExpired(effect.TargetId, effect.Target.Position, effect.Kind));
                continue;
            }

            i++;
        }
    }

    public bool Has(EntityId2D targetId, StatusEffectKind kind) => Find(targetId, kind) is not null;

    public StatusEffect? Find(EntityId2D targetId, StatusEffectKind kind)
    {
        for (var i = 0; i < _active.Count; i++)
        {
            var effect = _active[i];
            if (effect.TargetId == targetId && effect.Kind == kind)
            {
                return effect;
            }
        }
        return null;
    }

    public float MoveSpeedMultiplier(EntityId2D targetId)
    {
        var multiplier = 1f;
        for (var i = 0; i < _active.Count; i++)
        {
            if (_active[i].TargetId == targetId)
            {
                multiplier *= _active[i].MoveSpeedMultiplier;
            }
        }
        return multiplier;
    }

    public float DamageDealtMultiplier(EntityId2D targetId)
    {
        var multiplier = 1f;
        for (var i = 0; i < _active.Count; i++)
        {
            if (_active[i].TargetId == targetId)
            {
                multiplier *= _active[i].DamageDealtMultiplier;
            }
        }
        return multiplier;
    }

    public float DamageTakenMultiplier(EntityId2D targetId)
    {
        var multiplier = 1f;
        for (var i = 0; i < _active.Count; i++)
        {
            if (_active[i].TargetId == targetId)
            {
                multiplier *= _active[i].DamageTakenMultiplier;
            }
        }
        return multiplier;
    }

    public void ClearFor(EntityId2D targetId)
    {
        for (var i = _active.Count - 1; i >= 0; i--)
        {
            if (_active[i].TargetId == targetId)
            {
                var effect = _active[i];
                _active.RemoveAt(i);
                effect.OnExpired();
            }
        }
    }

    public void Clear()
    {
        for (var i = 0; i < _active.Count; i++)
        {
            _active[i].OnExpired();
        }
        _active.Clear();
    }
}
