using App2d.Core.Animation;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Player;

namespace App2d.Animation;

/// <summary>A base motion and an optional masked action, sampled at independent times.
/// Equipment reads the action's markers when it plays over the base motion.</summary>
public readonly record struct CharacterFrame(
    string Key, SkeletonClip2D Clip, double Seconds, bool Repeat,
    PoseOverlay? Overlay = null, WeaponId Gear = default, bool Planted = true, bool ReverseMotion = false)
{
    public SkeletonClip2D PropClip => Overlay?.Clip ?? Clip;
    public double PropSeconds => Overlay?.Seconds ?? Seconds;

    /// <summary>An authored mask takes priority. Otherwise the controller can free the legs
    /// for movement, or leave the mask out to give the action the whole body.</summary>
    public CharacterFrame WithAction(CharacterAction action, double seconds, SkeletonMask2D? movingMask = null)
    {
        var mask = action.Mask ?? movingMask;
        return mask is null
            ? new(action.Clip.Name, action.Clip, seconds, Repeat: false, Gear: Gear, Planted: Planted)
            : this with { Overlay = new(action.Clip, seconds, mask, action.Weight(seconds)) };
    }
}

/// <summary>Turns controller or AI decisions into the live pose used by drawing and collision.
/// Times and layers come from the caller. This owns pose continuity, including world-space foot anchors.</summary>
internal sealed class CharacterPlayback(Skeleton2D skeleton)
{
    private readonly PlantedLimbs _planted = new();
    private readonly PoseTransition _transition = new(skeleton);
    // The first layer is the action. Extra equipment layers follow in the order supplied.
    private PoseOverlay?[] _layers = new PoseOverlay?[2];
    private int _count;

    public CharacterPose Pose { get; } = CharacterPose.Rest(skeleton);
    public CharacterFrame Frame { get; private set; }

    // Short clips need to show their motion before the transition consumes most of the clip.
    public static float BlendTime(SkeletonClip2D clip) => clip.Duration <= .3f ? .04f : .085f;

    public bool IsPlanted(LimbId limb) => _planted.IsPlanted(limb);
    public void Carry(Vector2f delta) => _planted.Shift(delta);
    public void Lift() => _planted.Clear();
    public void Blend(float seconds) => _transition.Begin(seconds);

    public void Reset()
    {
        Frame = default;
        Lift();
        _transition.Clear();
        Array.Clear(_layers);
        _count = 0;
    }

    public void Sample(CharacterFrame frame, float dt, double clock, Vector2f position, bool mirror,
        ReadOnlySpan<PoseOverlay?> equipment = default, float blendSeconds = 0, float rotation = 0)
    {
        var changed = Frame.Key != frame.Key || Frame.Clip != frame.Clip;
        if (changed) Lift();
        var layersChanged = SetLayers(frame.Overlay, equipment);
        if (blendSeconds > 0 && (changed || layersChanged)) Blend(blendSeconds);
        _transition.Advance(dt);
        var transform = rotation == 0f
            ? Similarity2D.FromTranslation(position, mirror)
            : Similarity2D.FromTranslation(position, mirror).WithRotation(rotation);
        _planted.Sample(Pose, frame.Clip, frame.Seconds, frame.Repeat, transform,
            _layers.AsSpan(0, _count), reversed: frame.ReverseMotion, hold: frame.Planted, transition: _transition);
        Pose.Clock = clock;
        Frame = frame;
    }

    private bool SetLayers(PoseOverlay? action, ReadOnlySpan<PoseOverlay?> equipment)
    {
        var count = equipment.Length + 1;
        if (count > _layers.Length) Array.Resize(ref _layers, count);
        var changed = _count != count || _layers[0]?.Clip != action?.Clip;
        _layers[0] = action;
        for (var i = 0; i < equipment.Length; i++)
        {
            changed |= _layers[i + 1]?.Clip != equipment[i]?.Clip;
            _layers[i + 1] = equipment[i];
        }
        if (_count > count) Array.Clear(_layers, count, _count - count);
        _count = count;
        return changed;
    }
}
