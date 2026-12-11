using App2d.Core.Animation;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Characters;

/// <summary>
/// Keeps planted limbs where they landed while the character moves. A clip plants a limb for a stretch of time; the first
/// sample of that stretch records where that puts it in the world, and later samples hold it there. A limb the clip lets go
/// is forgotten. Flipping handedness lets go of everything. It samples into a pose its caller keeps, and allocates nothing
/// once it has seen the skeleton.
/// </summary>
public sealed class PlantedLimbs
{
    // By limb: where it is planted in the world, and whether the latest sample still planted it.
    private Vector2f?[] _anchors = [];
    private bool[] _held = [];
    private readonly Func<LimbId, Vector2f, Vector2f> _plant;
    private Similarity2D _transform = Similarity2D.Identity;

    public PlantedLimbs() => _plant = Plant;

    public void Clear() => Array.Clear(_anchors);

    /// <summary>The ground moved, as a platform does: everything planted moves with it.</summary>
    public void Shift(Vector2f delta)
    {
        for (var limb = 0; limb < _anchors.Length; limb++)
        {
            if (_anchors[limb] is { } anchor) _anchors[limb] = anchor + delta;
        }
    }

    /// <summary>
    /// Samples a clip into <paramref name="pose"/>, in place, and places the pose at <paramref name="transform"/>. With
    /// <paramref name="hold"/> false nothing is held and limbs follow the clip.
    /// </summary>
    public CharacterPose Sample(CharacterPose pose, SkeletonClip2D clip, double seconds, bool repeat, Similarity2D transform,
        PoseOverlay? overlay = null, bool reversed = false, bool hold = true, PoseTransition? transition = null, PoseOverlay? secondOverlay = null)
    {
        transform.Validate();
        var limbs = pose.Skeleton.Limbs.Length;
        if (_anchors.Length != limbs)
        {
            _anchors = new Vector2f?[limbs];
            _held = new bool[limbs];
        }
        var flipped = transform.IsMirrored != _transform.IsMirrored;
        if (flipped || !hold)
        {
            if (flipped) transition?.Clear();
            Clear();
        }
        _transform = transform;
        if (!hold) return pose.Resample(clip, seconds, repeat, overlay, null, reversed, transition, secondOverlay).At(transform);

        Array.Clear(_held);
        pose.Resample(clip, seconds, repeat, overlay, _plant, reversed, transition, secondOverlay);
        for (var limb = 0; limb < limbs; limb++)
        {
            if (!_held[limb]) _anchors[limb] = null;
        }
        return pose.At(transform);
    }

    /// <summary>Samples a clip into <paramref name="pose"/>, in place, at <paramref name="position"/> and X-mirror.</summary>
    public CharacterPose Sample(CharacterPose pose, SkeletonClip2D clip, double seconds, bool repeat, Vector2f position, bool mirror,
        PoseOverlay? overlay = null, bool reversed = false, bool hold = true, PoseTransition? transition = null, PoseOverlay? secondOverlay = null) =>
        Sample(pose, clip, seconds, repeat, Similarity2D.FromTranslation(position, mirror), overlay, reversed, hold, transition, secondOverlay);

    /// <summary>Where a limb the clip plants stays: where it first landed, in the character's own space as it stands now.</summary>
    private Vector2f Plant(LimbId limb, Vector2f planted)
    {
        var index = (int)limb;
        _held[index] = true;
        if (_anchors[index] is { } anchor) return _transform.InverseTransformPoint(anchor);
        _anchors[index] = _transform.TransformPoint(planted);
        return planted;
    }
}
