using App2d.Core.Animation;
using App2d.Core.Validation;

namespace App2d.Core.Characters;

/// <summary>
/// Keeps planted limbs where they landed while the character moves. A clip plants a limb for a stretch of time; the first
/// sample of that stretch records where that puts it in the world, and later samples hold it there. A limb the clip lets go
/// is forgotten. Turning round lets go of everything. It samples into a pose its caller keeps, and allocates nothing once it
/// has seen the skeleton.
/// </summary>
public sealed class PlantedLimbs
{
    // By limb: where it is planted in the world, and whether the latest sample still planted it.
    private Vector2f?[] _anchors = [];
    private bool[] _held = [];
    private readonly Func<int, Vector2f, Vector2f> _plant;
    private Vector2f _position;
    private int _facing = 1;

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
    /// Samples a clip into <paramref name="pose"/>, in place, and puts the pose at a position. With <paramref name="hold"/>
    /// false nothing is held and limbs follow the clip.
    /// </summary>
    public CharacterPose Sample(CharacterPose pose, SkeletonClip2D clip, double seconds, bool repeat, Vector2f position, int facing,
        PoseOverlay? overlay = null, bool reversed = false, bool hold = true, PoseTransition? transition = null, PoseOverlay? secondOverlay = null)
    {
        if (facing is not (1 or -1)) Ensure.ThrowOutOfRange(facing, "Facing must be -1 or 1.");
        var limbs = pose.Skeleton.Limbs.Length;
        if (_anchors.Length != limbs)
        {
            _anchors = new Vector2f?[limbs];
            _held = new bool[limbs];
        }
        if (facing != _facing || !hold)
        {
            if (facing != _facing) transition?.Clear();
            _facing = facing;
            Clear();
        }
        if (!hold) return pose.Resample(clip, seconds, repeat, overlay, null, reversed, transition, secondOverlay).At(position, facing);

        Array.Clear(_held);
        _position = position;
        pose.Resample(clip, seconds, repeat, overlay, _plant, reversed, transition, secondOverlay);
        for (var limb = 0; limb < limbs; limb++)
        {
            if (!_held[limb]) _anchors[limb] = null;
        }
        return pose.At(position, facing);
    }

    /// <summary>Where a limb the clip plants stays: where it first landed, in the character's own space as it stands now.</summary>
    private Vector2f Plant(int limb, Vector2f planted)
    {
        _held[limb] = true;
        if (_anchors[limb] is { } anchor) return new((anchor.X - _position.X) * _facing, anchor.Y - _position.Y);
        _anchors[limb] = _position + new Vector2f(planted.X * _facing, planted.Y);
        return planted;
    }
}
