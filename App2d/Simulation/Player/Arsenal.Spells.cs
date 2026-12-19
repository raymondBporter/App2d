using App2d.Simulation.Combat;

namespace App2d.Simulation.Player;

public sealed partial class Arsenal
{
    private enum Cast { None, Heal, Blast, StickyBlast }

    private readonly Health _spellHealth;
    private readonly SpellTuning _spellTuning;
    private readonly Func<Vector2f> _spellPosition;
    private readonly PlayerShots _blasts;
    private readonly StickyBlasts _stickyBlasts;
    private readonly Vector2f _blastLaunchPoint;
    private int _energy;
    private double _energyRecharge;
    private Cast _cast;
    private float _castElapsed;
    private bool _blastReady;
    private bool _castButtonReleased;
    private bool _healNeedsRelease;
    internal bool IsCasting => _cast != Cast.None && !_blastReady;
    private bool RangedBusy => _ranged.IsCharging || _ranged.CaptureActionState().IsActive;

    public SpellState CaptureSpellState() => new(_energy, _spellTuning.MaximumEnergy,
        _spellTuning.HealCost, _cast == Cast.Heal,
        _cast == Cast.Heal ? _castElapsed / _spellTuning.HealSeconds : 0)
    {
        BlastCost = _spellTuning.BlastCost,
        IsCastingBlast = _cast == Cast.Blast && !_blastReady,
        BlastProgress = BlastProgress(Cast.Blast, _spellTuning.BlastSeconds),
        Blasts = _blasts.Capture(),
        StickyBlastCost = _spellTuning.StickyBlastCost,
        IsCastingStickyBlast = _cast == Cast.StickyBlast && !_blastReady,
        StickyBlastProgress = BlastProgress(Cast.StickyBlast, _spellTuning.StickyBlastCastSeconds),
        StickyBlasts = _stickyBlasts.Shots.Capture(),
        StickyCharges = _stickyBlasts.Capture()
    };

    private float BlastProgress(Cast blast, float duration)
    {
        if (_cast != blast) return 0;
        return _blastReady ? 1f : Realf.Clamp01(_castElapsed / duration);
    }

    internal void SetSpellInput(PlayerCommand command, PlayerCommand previous, bool canStartCast)
    {
        if (!command.HealHeld) _healNeedsRelease = false;
        if (_cast is Cast.Blast or Cast.StickyBlast)
        {
            // Only the original press can hold this spell. A tap commits to firing at completion.
            _castButtonReleased |= _cast == Cast.Blast ? !command.BlastHeld : !command.StickyBlastHeld;
            return;
        }
        if (!canStartCast || _cast != Cast.None || RangedBusy || IsMeleeAttackActive || !_spellHealth.IsAlive) return;

        if (command.BlastHeld && !previous.BlastHeld && _energy >= _spellTuning.BlastCost)
        {
            _cast = Cast.Blast;
        }
        else if (command.StickyBlastHeld && !previous.StickyBlastHeld && _energy >= _spellTuning.StickyBlastCost)
        {
            _cast = Cast.StickyBlast;
        }
        else if (command.HealHeld && !_healNeedsRelease && _energy >= _spellTuning.HealCost && _spellHealth.Current < _spellHealth.Maximum)
        {
            _cast = Cast.Heal;
            Publish(new HealStarted(_spellPosition()));
        }
    }

    private void CancelCast()
    {
        if (_cast == Cast.Heal) Publish(new HealCancelled(_spellPosition()));
        ClearSpell();
    }

    private void ClearSpell()
    {
        _cast = Cast.None;
        _castElapsed = 0;
        _blastReady = _castButtonReleased = false;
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

    internal void ResolveStickyBlasts(Combat.Combat combat, float dt) => _stickyBlasts.DetonateDueCharges(combat, dt);

    // Damage on the last casting tick can still interrupt. Once ready, only release is required.
    internal void ResolveCast(float facing)
    {
        if (_cast == Cast.None || (_blastReady && !_castButtonReleased)) return;
        var cast = _cast;
        var (duration, cost) = cast switch
        {
            Cast.Heal => (_spellTuning.HealSeconds, _spellTuning.HealCost),
            Cast.Blast => (_spellTuning.BlastSeconds, _spellTuning.BlastCost),
            _ => (_spellTuning.StickyBlastCastSeconds, _spellTuning.StickyBlastCost)
        };
        if (_castElapsed + .000001f < duration) return;
        if (cast != Cast.Heal && !_castButtonReleased)
        {
            _blastReady = true;
            return;
        }
        if (!_spellHealth.IsAlive || (cast == Cast.Heal && _spellHealth.Current >= _spellHealth.Maximum) || !SpendEnergy(cost))
        {
            CancelCast();
            return;
        }

        ClearSpell();
        var owner = _spellPosition();
        if (cast == Cast.Heal)
        {
            var amount = _spellHealth.Heal(Math.Max(1, (int)MathF.Round(_spellHealth.Maximum * _spellTuning.HealFraction)));
            Publish(new HealCompleted(owner, amount));
        }
        else
        {
            var from = owner + new Vector2f(facing * _blastLaunchPoint.X, _blastLaunchPoint.Y) + SeatLift();
            if (cast == Cast.Blast)
            {
                Publish(new EnergyBlastFired(from));
                _blasts.Launch(_hero.BlastProjectile, owner, from, facing);
            }
            else
            {
                _stickyBlasts.Launch(owner, from, facing);
            }
        }
    }
}
