using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

public sealed partial class Arsenal
{
    private enum Cast { None, Heal, Blast }

    private readonly Health _spellHealth;
    private readonly SpellTuning _spellTuning;
    private readonly Func<Vector2f> _spellPosition;
    private readonly PlayerShots _blasts;
    private readonly Vector2f _blastLaunchPoint;
    private int _energy;
    private double _energyRecharge;
    private Cast _cast;
    private float _castElapsed;
    private bool _healNeedsRelease;
    private bool SpellBusy => _cast != Cast.None || _bow.IsCharging || _bow.CaptureActionState().IsActive;

    public SpellState CaptureSpellState() => new(_energy, _spellTuning.MaximumEnergy,
        _spellTuning.ShotCost, _spellTuning.HealCost, _cast == Cast.Heal,
        _cast == Cast.Heal ? _castElapsed / _spellTuning.HealSeconds : 0,
        _bow.ChargeProgress, _spellTuning.HealSeconds, _spellTuning.ShotChargeSeconds)
    {
        BlastCost = _spellTuning.BlastCost,
        IsCastingBlast = _cast == Cast.Blast,
        BlastProgress = _cast == Cast.Blast ? _castElapsed / _spellTuning.BlastSeconds : 0,
        Blasts = _blasts.Capture()
    };

    public void SetHealInput(bool healHeld, bool canHeal) => SetSpellInput(healHeld, false, canHeal);

    internal void SetSpellInput(bool healHeld, bool blastPressed, bool canCast)
    {
        if (!healHeld) _healNeedsRelease = false;
        if (!canCast || (_cast == Cast.Heal && !healHeld)) CancelCast();
        if (!canCast || SpellBusy || IsMeleeAttackActive || !_spellHealth.IsAlive) return;

        if (blastPressed && _energy >= _spellTuning.BlastCost)
        {
            _cast = Cast.Blast;
        }
        else if (healHeld && !_healNeedsRelease && _energy >= _spellTuning.HealCost && _spellHealth.Current < _spellHealth.Maximum)
        {
            _cast = Cast.Heal;
            Publish(new HealStarted(_spellPosition()));
        }
    }

    public void CancelHealing()
    {
        if (_cast == Cast.Heal) CancelCast();
    }

    internal void CancelCast()
    {
        if (_cast == Cast.Heal) Publish(new HealCancelled(_spellPosition()));
        _cast = Cast.None;
        _castElapsed = 0;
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

    // Resolve incoming damage first so a hit on the release tick can still interrupt the spell.
    internal void ResolveCast(float facing)
    {
        if (_cast == Cast.None) return;
        var healing = _cast == Cast.Heal;
        var duration = healing ? _spellTuning.HealSeconds : _spellTuning.BlastSeconds;
        if (_castElapsed + .000001f < duration) return;
        if (!_spellHealth.IsAlive || (healing && _spellHealth.Current >= _spellHealth.Maximum) ||
            !SpendEnergy(healing ? _spellTuning.HealCost : _spellTuning.BlastCost))
        {
            CancelCast();
            return;
        }

        _cast = Cast.None;
        _castElapsed = 0;
        var owner = _spellPosition();
        if (healing)
        {
            var amount = _spellHealth.Heal(Math.Max(1, (int)MathF.Round(_spellHealth.Maximum * _spellTuning.HealFraction)));
            Publish(new HealCompleted(owner, amount));
        }
        else
        {
            var from = owner + new Vector2f(facing * _blastLaunchPoint.X, _blastLaunchPoint.Y);
            Publish(new EnergyBlastFired(from));
            _blasts.Launch(_hero.BlastProjectile, owner, from, facing);
        }
    }
}
