using App2d.Core.Spatial;

namespace App2d.Simulation.Player;

/// <summary>Hold to charge one shot, fired automatically as soon as charging completes.</summary>
internal sealed class Bow(PlayerProjectiles bolts, Func<float, Vector2f> muzzleOffset, Func<Vector2f> ownerPosition,
    float chargeSeconds, float recoverySeconds, Func<bool> spendEnergy, Action shotStarted, Action<WeaponEvent> publish)
{
    private float _chargeTime;
    private float _direction = 1f;
    private float _recoverySeconds;
    private float? _secondsSinceShot;
    private bool _canCharge;
    private bool _needsRelease;

    public BowState CaptureState() => new(IsCharging, ChargeProgress, MuzzlePosition, bolts.Capture());

    public AttackState CaptureActionState() => _secondsSinceShot is { } elapsed
        ? new(AttackKind.Shot, elapsed, recoverySeconds, Weapon: HeroWeapon.Bow) : default;

    public bool IsCharging { get; private set; }
    public float ChargeProgress => Realf.Clamp01(_chargeTime / chargeSeconds);
    public void AppendActiveHitboxes(List<SpatialObject2D> hitboxes) => bolts.AppendActiveHitboxes(hitboxes);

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
        publish(new ChargeStarted(MuzzlePosition));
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

        bolts.Update(deltaSeconds);
        if (IsCharging)
        {
            _chargeTime += deltaSeconds;
            if (_chargeTime + 0.000001f >= chargeSeconds)
            {
                Fire();
            }
        }
    }

    private Vector2f MuzzlePosition => ownerPosition() + muzzleOffset(_direction);

    private void Fire()
    {
        if (!spendEnergy())
        {
            CancelCharge();
            return;
        }
        IsCharging = false;
        _chargeTime = 0f;
        var muzzle = MuzzlePosition;
        _recoverySeconds = recoverySeconds;
        _secondsSinceShot = 0f;
        shotStarted();
        publish(new ArrowFired(muzzle));
        bolts.Launch(ownerPosition(), muzzle, _direction);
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
        publish(new ChargeCancelled(MuzzlePosition, progress));
    }

    public void Reset()
    {
        CancelCharge();
        _recoverySeconds = 0f;
        _secondsSinceShot = null;
        _needsRelease = true;
        bolts.Reset();
    }
}
