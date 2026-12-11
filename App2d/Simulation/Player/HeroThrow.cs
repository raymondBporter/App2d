namespace App2d.Simulation.Player;

/// <summary>
/// The hero's throw: a press plays the throw action at the weapon's speed, and what is thrown leaves the hand at the
/// action's launch cue, the way the hero faces then. A press during a throw is kept for its end.
/// </summary>
internal sealed class HeroThrow(HeroCombat hero, Action<float> started, Action<WeaponId, float> released)
{
    private float _elapsed, _duration, _release;
    private WeaponId _weapon;
    private WeaponId? _queued;

    public bool IsActive => _elapsed < _duration;
    public AttackState CaptureActionState() => IsActive ? new(AttackKind.Throw, _elapsed, _duration, HeroCombat.Throw, _weapon) : default;

    public void Use(WeaponId weapon)
    {
        if (IsActive) _queued = weapon;
        else Start(weapon);
    }

    public void Update(float deltaSeconds, float facing)
    {
        if (!IsActive) return;
        var before = _elapsed;
        _elapsed = MathF.Min(_duration, _elapsed + deltaSeconds);
        if (before < _release && _elapsed >= _release) released(_weapon, facing);
        if (!IsActive && _queued is { } next) Start(next);
    }

    public void Cancel()
    {
        _elapsed = _duration = 0;
        _queued = null;
    }

    private void Start(WeaponId weapon)
    {
        _weapon = weapon;
        _queued = null;
        var profile = hero.ThrowProfile(weapon);
        (_duration, _release) = (profile.Duration, profile.Release);
        _elapsed = 0;
        started(_duration);
    }
}
