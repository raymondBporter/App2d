using App2d.Simulation.Combat;
using App2d.Simulation.Player;

namespace App2d.Simulation.Spells;

/// <summary>Owns the player's energy and the single cast that can be charging or waiting for release.</summary>
internal sealed class SpellCaster(Health health, SpellTuning tuning, Func<Vector2f> position, Action<WeaponEvent> publish)
{
    private const int AllSlots = (1 << SpellLoadout.SlotCount) - 1;
    private int _energy = tuning.StartingEnergy;
    private double _recharge;
    private SpellDefinition? _active;
    private SpellStats _stats;
    private int _slot = -1;
    private float _elapsed;
    private bool _ready;
    private bool _released;
    private int _healNeedsReleaseMask;

    public SpellLoadout Spells { get; private set; } = SpellLoadout.Starting;
    internal Telekinesis? Rocks { get; set; }
    public bool IsCasting => _active is not null && !_ready;

    public void Equip(SpellLoadout spells)
    {
        if (Spells == spells) return;
        Cancel();
        Spells = spells;
    }

    public SpellState Capture() => new(_energy, tuning.MaximumEnergy)
    {
        Equipped = Spells,
        ActiveSpell = _active?.Id ?? SpellId.None,
        ActiveSlot = _slot,
        IsCasting = IsCasting,
        IsSpellReady = _ready,
        CastProgress = _active is null ? 0f : _ready ? 1f : Realf.Clamp01(_elapsed / _stats.CastSeconds),
        Slot1Cost = tuning.CostOf(Spells.Slot1),
        Slot2Cost = tuning.CostOf(Spells.Slot2),
        Slot3Cost = tuning.CostOf(Spells.Slot3),
        Slot4Cost = tuning.CostOf(Spells.Slot4)
    };

    public void SetInput(PlayerCommand command, PlayerCommand previous, bool canStart)
    {
        for (var slot = 0; slot < SpellLoadout.SlotCount; slot++)
            if (!command.IsSpellHeld(slot)) _healNeedsReleaseMask &= ~(1 << slot);

        if (_active is not null)
        {
            if (_active.Delivery == SpellDelivery.ThrowRock && !_released) Rocks!.Aim(command.Aim);
            // Only the original press can hold an offensive spell. A tap commits to firing at completion.
            if (!_active.IsSelfCast) _released |= !command.IsSpellHeld(_slot);
            return;
        }
        if (!canStart || !health.IsAlive) return;

        for (var slot = 0; slot < SpellLoadout.SlotCount; slot++)
        {
            if (!command.IsSpellHeld(slot)) continue;
            var spell = SpellCatalog.Get(Spells[slot]);
            if (spell.Delivery == SpellDelivery.None) continue;
            var stats = spell.Stats(tuning);
            if (_energy < stats.Cost) continue;
            if (spell.IsSelfCast)
            {
                if ((_healNeedsReleaseMask & (1 << slot)) != 0 || health.Current >= health.Maximum) continue;
            }
            else if (previous.IsSpellHeld(slot))
            {
                continue;
            }

            if (spell.Delivery == SpellDelivery.ThrowRock && Rocks?.TryGrab(command.Aim) != true)
            {
                if (Rocks is not null) publish(new RockGrabMissed(position()));
                continue;
            }
            _active = spell;
            _stats = stats;
            _slot = slot;
            if (spell.IsSelfCast) publish(new HealStarted(position()) { Spell = spell.Id });
            return;
        }
    }

    public void Advance(float dt)
    {
        // Retain fractional points across ticks, but never bank recharge at full capacity.
        _recharge = Math.Min(tuning.MaximumEnergy - _energy, _recharge + (double)dt * tuning.EnergyPerSecond);
        var restored = (int)_recharge;
        _energy += restored;
        _recharge -= restored;
        if (IsCasting) _elapsed += dt;
        if (Rocks is { } rocks)
        {
            rocks.Advance(dt, Spells.Contains(SpellId.Telekinesis));
            if (_active?.Delivery == SpellDelivery.ThrowRock && !rocks.IsHolding) Cancel();
        }
    }

    /// <summary>Called after damage for the tick. Returns spells that still need a launch point from the caller.</summary>
    public SpellDefinition? Resolve()
    {
        if (_active is not { } spell || (_ready && !_released) || _elapsed + .000001f < _stats.CastSeconds)
            return null;
        if (!spell.IsSelfCast && !_released)
        {
            _ready = true;
            return null;
        }
        if (!health.IsAlive || (spell.IsSelfCast && health.Current >= health.Maximum) || _energy < _stats.Cost)
        {
            Cancel();
            return null;
        }

        var stats = _stats;
        _energy -= stats.Cost;
        Clear();
        if (!spell.IsSelfCast) return spell;

        var amount = health.Heal(Math.Max(1, (int)MathF.Round(health.Maximum * stats.HealFraction)));
        publish(new HealCompleted(position(), amount) { Spell = spell.Id });
        return null;
    }

    public void Interrupt(bool includeReady)
    {
        if (IsCasting || includeReady || _active?.Delivery == SpellDelivery.ThrowRock) Cancel();
        _healNeedsReleaseMask = AllSlots;
    }

    public void Reset()
    {
        Interrupt(includeReady: true);
        Rocks?.Reset();
        _energy = tuning.StartingEnergy;
        _recharge = 0;
    }

    private void Cancel()
    {
        if (_active?.Delivery == SpellDelivery.ThrowRock) Rocks!.Cancel();
        if (_active is { IsSelfCast: true } spell) publish(new HealCancelled(position()) { Spell = spell.Id });
        Clear();
    }

    private void Clear()
    {
        _active = null;
        _slot = -1;
        _elapsed = 0;
        _ready = _released = false;
    }
}
