using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using System.Numerics;

namespace App2d.Core.Characters.Attachments;

/// <summary>
/// A skeleton in a pose, as painting needs it: every joint's transform in the skeleton's own space, and optionally each
/// joint's place in the drawing order and how far each mount is turned out of the plane. Leave either of those out and the
/// joints keep their resting layers and the mounts lie flat.
/// </summary>
public readonly ref struct PosedSkeleton2D(Skeleton2D skeleton, ReadOnlySpan<RigidTransform2D> world,
    ReadOnlySpan<float> layers = default, ReadOnlySpan<Vector3f> turns = default, ReadOnlySpan<Quaternion> mountRotations = default)
{
    public Skeleton2D Skeleton { get; } = skeleton;
    public ReadOnlySpan<RigidTransform2D> World { get; } = world;
    public ReadOnlySpan<float> Layers { get; } = layers;
    public ReadOnlySpan<Vector3f> Turns { get; } = turns;
    public ReadOnlySpan<Quaternion> MountRotations { get; } = mountRotations;

    /// <summary>A joint's place in the drawing order; smaller is nearer the viewer.</summary>
    public float LayerOf(JointId joint) => Layers.IsEmpty ? Skeleton.RestLayers[(int)joint] : Layers[(int)joint];

    /// <summary>A mount's place in the drawing order: its joint's, plus the mount's own offset.</summary>
    public float MountLayer(MountId mount) => LayerOf(Skeleton.Mounts[(int)mount].At) + Skeleton.Mounts[(int)mount].Layer;

    /// <summary>A mount's 2D frame in the skeleton's plane.</summary>
    public Frame2D MountFrame2D(MountId mount) => Skeleton.Mounts[(int)mount].World(World).ToFrame();

    /// <summary>Whether a mount lies flat in the skeleton's plane rather than being turned out into 3D.</summary>
    public bool IsMountPlanar(MountId mount) => !MountRotations.IsEmpty
        ? MountRotations[(int)mount] == Quaternion.Identity
        : Turns.IsEmpty || (Turns[(int)mount].X == 0 && Turns[(int)mount].Y == 0 && Turns[(int)mount].Z == 0);

    /// <summary>
    /// A mount's frame for drawing: flat in the skeleton's plane, unless its turn tips it out. This is the only place a pose
    /// becomes 3D, and only for what is drawn on that mount.
    /// </summary>
    public Frame3D MountFrame(MountId mount)
    {
        var flat = Frame3D.FromPlanar(MountFrame2D(mount));
        var index = (int)mount;
        if (!MountRotations.IsEmpty)
        {
            return MountRotations[index] == Quaternion.Identity ? flat : Frame3D.FromQuaternion(MountRotations[index]).Then(flat);
        }
        return Turns.IsEmpty || Turns[index] == Vector3f.Zero ? flat : Frame3D.FromRotation(Turns[index]).Then(flat);
    }
}
