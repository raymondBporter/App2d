namespace App2d.Simulation.Player;

/// <summary>
/// Drives any <see cref="RangedMode.Draw"/> ranged weapon (bows, crossbows, slingshots) in either hand.
/// Hold to draw when <see cref="WeaponRanged.DrawSeconds"/> &gt; 0 (auto-releasing on completion), or fire immediately when 0.
/// </summary>
internal sealed class Bow(
    Action<WeaponId, Projectile, Vector2f, float> shoot,
    Func<WeaponId, float, Vector2f> launchOffset,
    Func<Vector2f> ownerPosition,
    Action shotStarted,
    Action<WeaponEvent> publish)
{
    private WeaponId _chargingWeapon;
    private WeaponHand _chargingHand;
    private WeaponRanged? _chargingSpec;
    private WeaponId _shotWeapon;
    private float _shotRecoverySeconds;
    private float _chargeTime;
    private float _direction = 1f;
    private float? _secondsSinceShot;
    private bool _leftCanCharge, _rightCanCharge;
    private bool _leftNeedsRelease, _rightNeedsRelease;

    public BowState CaptureState() => IsCharging
        ? new(true, ChargeProgress, LaunchPoint(_chargingWeapon)) { Weapon = _chargingWeapon }
        : BowState.Empty;

    public AttackState CaptureActionState() => _secondsSinceShot is { } elapsed
        ? new(AttackKind.Shot, elapsed, _shotRecoverySeconds, null, _shotWeapon) : default;

    public bool IsCharging { get; private set; }
    public WeaponId ChargingWeapon => IsCharging ? _chargingWeapon : WeaponId.None;
    public float ChargeProgress => IsCharging && _chargingSpec is { DrawSeconds: > 0f } spec
        ? Realf.Clamp01(_chargeTime / spec.DrawSeconds)
        : 0f;

    public void SetInput(WeaponLoadout weapons, PlayerCommand command, bool canShoot)
    {
        if (!command.LeftWeaponHeld) _leftNeedsRelease = false;
        if (!command.RightWeaponHeld) _rightNeedsRelease = false;

        _leftCanCharge = CanHandCharge(weapons.Left, command.LeftWeaponHeld, canShoot);
        _rightCanCharge = CanHandCharge(weapons.Right, command.RightWeaponHeld, canShoot);

        if (!IsCharging) return;
        var stillValid = _chargingHand == WeaponHand.Left
            ? _leftCanCharge && weapons.Left == _chargingWeapon
            : _rightCanCharge && weapons.Right == _chargingWeapon;
        if (!stillValid) CancelCharge();
    }

    private static bool CanHandCharge(WeaponId weapon, bool held, bool canShoot) =>
        held && canShoot && WeaponCatalog.Get(weapon).IsDrawRanged;

    public void Use(WeaponId weapon, WeaponHand hand, WeaponRanged spec, float facing)
    {
        ref var needsRelease = ref (hand == WeaponHand.Left ? ref _leftNeedsRelease : ref _rightNeedsRelease);
        if (needsRelease) return;

        needsRelease = true;
        var canCharge = hand == WeaponHand.Left ? _leftCanCharge : _rightCanCharge;
        if (!canCharge || IsCharging || CaptureActionState().IsActive) return;

        _direction = facing;
        _chargingWeapon = weapon;
        _chargingHand = hand;
        _chargingSpec = spec;
        _chargeTime = 0f;
        _secondsSinceShot = null;
        if (spec.DrawSeconds <= 0f)
        {
            Release();
            return;
        }
        IsCharging = true;
        publish(new ChargeStarted(LaunchPoint(weapon)) { Weapon = weapon });
    }

    public void BeginFrame(float deltaSeconds) => _secondsSinceShot += deltaSeconds;

    public void UpdateAfterPhysics(float deltaSeconds, float facing)
    {
        if (!IsCharging || _chargingSpec is not { } spec) return;
        _direction = facing;
        _chargeTime += deltaSeconds;
        if (_chargeTime + 0.000001f >= spec.DrawSeconds) Release();
    }

    private Vector2f LaunchPoint(WeaponId weapon) => ownerPosition() + launchOffset(weapon, _direction);

    private void Release()
    {
        var weapon = _chargingWeapon;
        var spec = _chargingSpec;
        if (spec is null)
        {
            CancelCharge();
            return;
        }
        IsCharging = false;
        _chargeTime = 0f;
        _chargingSpec = null;
        var from = LaunchPoint(weapon);
        _shotWeapon = weapon;
        _shotRecoverySeconds = spec.RecoverySeconds;
        _secondsSinceShot = 0f;
        shotStarted();
        publish(new ArrowShot(from) { Weapon = weapon });
        shoot(weapon, spec.Projectile, from, _direction);
    }

    public void CancelCharge()
    {
        _leftCanCharge = _rightCanCharge = false;
        if (!IsCharging)
        {
            _chargingSpec = null;
            return;
        }

        var weapon = _chargingWeapon;
        var progress = ChargeProgress;
        IsCharging = false;
        _chargeTime = 0f;
        _chargingSpec = null;
        publish(new ChargeCancelled(LaunchPoint(weapon), progress) { Weapon = weapon });
    }

    public void Reset()
    {
        CancelCharge();
        _secondsSinceShot = null;
        _shotWeapon = WeaponId.None;
        _shotRecoverySeconds = 0f;
        _leftNeedsRelease = _rightNeedsRelease = true;
    }
}
