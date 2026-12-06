using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Progress;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Characters;

/// <summary>
/// Smooths the jump when a character switches clips or interrupts an action. Each sample records the pose before IK places
/// the limbs: joint moves and turns, each limb's goal in the frame that carries it, keyed layers, and 3D mount rotations.
/// Calling <see cref="Begin"/> marks the next sample as a new clip: the jump from what was last on screen to the new sample
/// is captured as an offset and eased to zero over that duration with smoothstep, before IK runs.
/// <para>
/// Because only the jump decays, joints and limbs that did not jump (such as running legs under a changing upper-body
/// overlay) keep moving at full pace, and interrupting a blend mid-way starts cleanly from the blended pose on screen.
/// Storage is sized once for the skeleton, so stepping allocates nothing.
/// </para>
/// </summary>
public sealed class PoseTransition
{
    private readonly RigidTransform2D[] _lastLocal;
    private readonly LimbGoal2D[] _lastGoals;
    private readonly float[] _lastKeyed;
    private readonly Vector3f[] _lastTurns;
    private readonly Quaternion[] _lastMounts;

    private readonly Vector2f[] _deltaMove;
    private readonly float[] _deltaTurn;
    private readonly Vector2f[] _deltaLimbMove;
    private readonly float[] _deltaLimbTurn;
    private readonly int[] _fromBend;
    private readonly float[] _deltaKeyed;
    private readonly Vector3f[] _deltaMountEuler;
    private readonly Quaternion[] _deltaMount;

    private bool _hasPose;
    private float _pending, _duration, _elapsed, _stepSeconds;

    public PoseTransition(Skeleton2D skeleton)
    {
        Ensure.ThrowIfNull(skeleton);
        Skeleton = skeleton;
        var joints = skeleton.Count;
        var limbs = skeleton.Limbs.Length;
        var mounts = skeleton.Mounts.Length;

        _lastLocal = new RigidTransform2D[joints];
        _lastGoals = new LimbGoal2D[limbs];
        _lastKeyed = new float[joints];
        _lastTurns = new Vector3f[mounts];
        _lastMounts = new Quaternion[mounts];

        _deltaMove = new Vector2f[joints];
        _deltaTurn = new float[joints];
        _deltaLimbMove = new Vector2f[limbs];
        _deltaLimbTurn = new float[limbs];
        _fromBend = new int[limbs];
        _deltaKeyed = new float[joints];
        _deltaMountEuler = new Vector3f[mounts];
        _deltaMount = new Quaternion[mounts];
    }

    public Skeleton2D Skeleton { get; }

    /// <summary>Whether a transition is currently easing out (or waiting to capture on the next sample).</summary>
    public bool IsBlending => _pending > 0 || _elapsed < _duration;

    /// <summary>Forgets the recorded pose and cancels any active or pending blend.</summary>
    public void Clear()
    {
        _hasPose = false;
        _pending = _duration = _elapsed = _stepSeconds = 0;
    }

    /// <summary>
    /// Marks the next sampled pose as a transition of <paramref name="seconds"/> from the last pose sampled. Has no effect
    /// before a pose has been sampled; zero or negative cancels any active blend instead.
    /// </summary>
    public void Begin(float seconds)
    {
        Ensure.Finite(seconds);
        if (seconds <= 0)
        {
            _pending = _duration = _elapsed = 0;
            return;
        }
        if (_hasPose) _pending = seconds;
    }

    /// <summary>Advances the blend clock by <paramref name="deltaSeconds"/> for the next sample.</summary>
    public void Advance(float deltaSeconds)
    {
        Ensure.NonNegative(deltaSeconds);
        _stepSeconds += deltaSeconds;
    }

    internal void Apply(Span<RigidTransform2D> local, Span<LimbGoal2D> frameGoals, Span<float> keyed,
        Span<Vector3f> turns, Span<Quaternion> mounts)
    {
        if (_pending > 0 && _hasPose)
        {
            Capture(local, frameGoals, keyed, turns, mounts);
            _duration = _pending;
            _elapsed = 0;
            _pending = 0;
        }

        var dt = _stepSeconds;
        _stepSeconds = 0;
        if (_duration > 0)
        {
            _elapsed += dt;
            if (_elapsed < _duration)
            {
                var weight = Easingf.SmoothStepValue(Realf.Clamp01(_elapsed / _duration));
                Blend(local, frameGoals, keyed, turns, mounts, weight);
            }
            else
            {
                _duration = _elapsed = 0;
            }
        }

        local.CopyTo(_lastLocal);
        frameGoals.CopyTo(_lastGoals);
        keyed.CopyTo(_lastKeyed);
        turns.CopyTo(_lastTurns);
        mounts.CopyTo(_lastMounts);
        _hasPose = true;
    }

    private void Capture(ReadOnlySpan<RigidTransform2D> local, ReadOnlySpan<LimbGoal2D> frameGoals, ReadOnlySpan<float> keyed,
        ReadOnlySpan<Vector3f> turns, ReadOnlySpan<Quaternion> mounts)
    {
        for (var i = 0; i < local.Length; i++)
        {
            _deltaMove[i] = _lastLocal[i].Translation - local[i].Translation;
            _deltaTurn[i] = Angles.WrapSigned(_lastLocal[i].Rotation - local[i].Rotation);
            _deltaKeyed[i] = _lastKeyed[i] - keyed[i];
        }
        for (var i = 0; i < frameGoals.Length; i++)
        {
            _deltaLimbMove[i] = _lastGoals[i].Target.Translation - frameGoals[i].Target.Translation;
            _deltaLimbTurn[i] = Angles.WrapSigned(_lastGoals[i].Target.Rotation - frameGoals[i].Target.Rotation);
            _fromBend[i] = _lastGoals[i].Bend;
        }
        for (var i = 0; i < mounts.Length; i++)
        {
            var raw = _lastTurns[i] - turns[i];
            _deltaMountEuler[i] = new(Angles.WrapSigned(raw.X), Angles.WrapSigned(raw.Y), Angles.WrapSigned(raw.Z));
            // Concatenate(mounts[i], delta) == delta * mounts[i] == _lastMounts[i] at full residual.
            _deltaMount[i] = Quaternion.Normalize(_lastMounts[i] * Quaternion.Inverse(mounts[i]));
        }
    }

    private void Blend(Span<RigidTransform2D> local, Span<LimbGoal2D> frameGoals, Span<float> keyed,
        Span<Vector3f> turns, Span<Quaternion> mounts, float weight)
    {
        var residual = 1f - weight;
        for (var i = 0; i < local.Length; i++)
        {
            local[i] = new(local[i].Translation + _deltaMove[i] * residual, local[i].Rotation + _deltaTurn[i] * residual);
            keyed[i] += _deltaKeyed[i] * residual;
        }
        for (var i = 0; i < frameGoals.Length; i++)
        {
            var target = frameGoals[i].Target;
            frameGoals[i] = new(
                new(target.Translation + _deltaLimbMove[i] * residual, target.Rotation + _deltaLimbTurn[i] * residual),
                weight >= .5f ? frameGoals[i].Bend : _fromBend[i]);
        }
        for (var i = 0; i < mounts.Length; i++)
        {
            turns[i] += _deltaMountEuler[i] * residual;
            if (_deltaMount[i] != Quaternion.Identity)
            {
                var decay = Quaternion.Slerp(Quaternion.Identity, _deltaMount[i], residual);
                mounts[i] = Quaternion.Normalize(Quaternion.Concatenate(mounts[i], decay));
            }
        }
    }
}
