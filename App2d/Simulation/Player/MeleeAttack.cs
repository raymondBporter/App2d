using App2d.Core;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Spatial;
using App2d.Core.Validation;

namespace App2d.Simulation.Player;

/// <summary>
/// A timed melee overlap placed directly in front of its owner.
/// </summary>
internal sealed class MeleeAttack(SpatialObject2D worldObject, MeleeAttackProfile profile)
{
    // One placed hit box per shape, so a swing that comes round again uses the box it had before.
    private readonly Dictionary<IShape2D, SpatialObject2D> _hitboxes = new(ReferenceEqualityComparer.Instance) { [worldObject.Shape] = worldObject };
    private float _elapsedSeconds;
    private float _inputBufferSeconds;

    /// <summary>The timing of the current swing.</summary>
    public MeleeAttackProfile Profile { get; private set; } = profile;
    /// <summary>A timing for the next swing to start, taken up when it starts (immediately or from the input buffer).</summary>
    public MeleeAttackProfile? NextProfile { get; set; }

    /// <summary>The hit box; a profile with its own <see cref="MeleeAttackProfile.Shape"/> swaps it in when its swing starts.</summary>
    public SpatialObject2D WorldObject { get; private set; } = worldObject;
    /// <summary>Which swing this is: one more each time one starts.</summary>
    public int AttackId { get; private set; }
    public float DurationSeconds => Profile.DurationSeconds;
    public float ElapsedSeconds => _elapsedSeconds;
    public bool IsInProgress { get; private set; }
    public bool IsDamageActive { get; private set; }
    public bool IsVisible => IsDamageActive;

    /// <summary>
    /// Starts immediately when available; otherwise buffers the request briefly.
    /// </summary>
    public bool TryStart()
    {
        if (IsInProgress)
        {
            _inputBufferSeconds = Profile.InputBufferSeconds;
            return false;
        }

        Start();
        return true;
    }

    /// <summary>
    /// Advances the attack and reports whether a buffered swing began.
    /// </summary>
    public bool Update(float deltaSeconds, Vector2f ownerPosition, float facing)
    {
        Ensure.NonNegative(deltaSeconds);
        Ensure.Finite(ownerPosition);
        Ensure.Finite(facing);

        _inputBufferSeconds = Math.Max(0f, _inputBufferSeconds - deltaSeconds);
        IsDamageActive = false;

        if (IsInProgress)
        {
            var previousElapsedSeconds = _elapsedSeconds;
            _elapsedSeconds = Math.Min(Profile.DurationSeconds, _elapsedSeconds + deltaSeconds);
            IsDamageActive = previousElapsedSeconds < Profile.DamageEndSeconds && _elapsedSeconds >= Profile.DamageStartSeconds;

            PositionHitbox(ownerPosition, facing);
            if (_elapsedSeconds >= Profile.DurationSeconds)
            {
                IsInProgress = false;
            }
        }

        if (IsInProgress || _inputBufferSeconds <= 0f)
        {
            return false;
        }

        Start();
        PositionHitbox(ownerPosition, facing);
        return true;
    }

    public void Cancel()
    {
        _elapsedSeconds = 0f;
        _inputBufferSeconds = 0f;
        IsInProgress = false;
        IsDamageActive = false;
    }

    private void Start()
    {
        if (NextProfile is { } next)
        {
            Take(next);
            NextProfile = null;
        }
        AttackId++;
        _elapsedSeconds = 0f;
        _inputBufferSeconds = 0f;
        IsInProgress = true;
        IsDamageActive = false;
    }

    private void Take(MeleeAttackProfile profile)
    {
        Profile = profile;
        if (profile.Shape is { } shape && !ReferenceEquals(shape, WorldObject.Shape))
        {
            if (!_hitboxes.TryGetValue(shape, out var hitbox))
            {
                _hitboxes.Add(shape, hitbox = new(shape));
            }

            WorldObject = hitbox;
        }
    }

    private void PositionHitbox(Vector2f ownerPosition, float facing)
    {
        WorldObject.Position = ownerPosition + new Vector2f(facing * Profile.ForwardOffset, Profile.VerticalOffset);
        WorldObject.Rotation = 0f;
    }
}

internal readonly record struct MeleeAttackProfile
{
    public MeleeAttackProfile(float durationSeconds, float damageStartSeconds, float damageEndSeconds, float inputBufferSeconds, float forwardOffset, float verticalOffset = 0f)
    {
        Ensure.Positive(durationSeconds);
        Ensure.NonNegative(damageStartSeconds);
        Ensure.LessThan(damageStartSeconds, durationSeconds);
        Ensure.GreaterThan(damageEndSeconds, damageStartSeconds);
        Ensure.LessThanOrEqual(damageEndSeconds, durationSeconds);
        Ensure.NonNegative(inputBufferSeconds);
        Ensure.Finite(forwardOffset);
        Ensure.Finite(verticalOffset);

        DurationSeconds = durationSeconds;
        DamageStartSeconds = damageStartSeconds;
        DamageEndSeconds = damageEndSeconds;
        InputBufferSeconds = inputBufferSeconds;
        ForwardOffset = forwardOffset;
        VerticalOffset = verticalOffset;
    }

    public float DurationSeconds { get; }
    public float DamageStartSeconds { get; }
    public float DamageEndSeconds { get; }
    public float InputBufferSeconds { get; }
    public float ForwardOffset { get; }
    public float VerticalOffset { get; }
    /// <summary>The swing's own hit box, when it differs from the attack's.</summary>
    public IShape2D? Shape { get; init; }
}
