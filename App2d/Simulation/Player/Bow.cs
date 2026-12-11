namespace App2d.Simulation.Player;

/// <summary>Hold to draw one arrow, let go as soon as the draw completes. <paramref name="shoot"/> launches it from a point, the way the player faces.</summary>
internal sealed class Bow(Action<Vector2f, float> shoot, Func<float, Vector2f> launchOffset, Func<Vector2f> ownerPosition,
    float chargeSeconds, float recoverySeconds, Func<bool> spendEnergy, Action shotStarted, Action<WeaponEvent> publish)
{
    private float _chargeTime;
    private float _direction = 1f;
    private float _recoverySeconds;
    private float? _secondsSinceShot;
    private bool _canCharge;
    private bool _needsRelease;

    public BowState CaptureState() => new(IsCharging, ChargeProgress, LaunchPoint);

    public AttackState CaptureActionState() => _secondsSinceShot is { } elapsed
        ? new(AttackKind.Shot, elapsed, recoverySeconds, null, WeaponId.Bow) : default;

    public bool IsCharging { get; private set; }
    public float ChargeProgress => Realf.Clamp01(_chargeTime / chargeSeconds);

    public void SetInput(bool held, bool canCharge)
    {
        if (!held)
        {
            _needsRelease = false;
        }

        _canCharge = held && canCharge;
        if (!_canCharge)
        {
            CancelCharge();
        }
    }

    public float Use(float facing)
    {
        if (_needsRelease)
        {
            return facing;
        }

        _needsRelease = true;
        if (!_canCharge || _recoverySeconds > 0f)
        {
            return facing;
        }

        _direction = facing;
        _chargeTime = 0f;
        IsCharging = true;
        _secondsSinceShot = null;
        publish(new ChargeStarted(LaunchPoint));
        return facing;
    }

    public void BeginFrame(float deltaSeconds)
    {
        if (_secondsSinceShot.HasValue)
        {
            _secondsSinceShot += deltaSeconds;
        }

        _recoverySeconds = Math.Max(0f, _recoverySeconds - deltaSeconds);
    }

    public void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        if (IsCharging)
        {
            _direction = facing;
        }

        if (IsCharging)
        {
            _chargeTime += deltaSeconds;
            if (_chargeTime + 0.000001f >= chargeSeconds)
            {
                Release();
            }
        }
    }

    private Vector2f LaunchPoint => ownerPosition() + launchOffset(_direction);

    private void Release()
    {
        if (!spendEnergy())
        {
            CancelCharge();
            return;
        }
        IsCharging = false;
        _chargeTime = 0f;
        var from = LaunchPoint;
        _recoverySeconds = recoverySeconds;
        _secondsSinceShot = 0f;
        shotStarted();
        publish(new ArrowShot(from));
        shoot(from, _direction);
    }

    public void CancelCharge()
    {
        _canCharge = false;
        if (!IsCharging)
        {
            return;
        }

        var progress = ChargeProgress;
        IsCharging = false;
        _chargeTime = 0f;
        publish(new ChargeCancelled(LaunchPoint, progress));
    }

    public void Reset()
    {
        CancelCharge();
        _recoverySeconds = 0f;
        _secondsSinceShot = null;
        _needsRelease = true;
    }
}
