using System.Collections.Immutable;

namespace App2d.Core.Kinematics;

/// <summary>
/// The number of a joint in <see cref="Skeleton2D.Joints"/>. It has no named members beyond <see cref="None"/>: any number a
/// skeleton has is a value, so a skeleton made in code names its joints as constants and one that is loaded or grafted looks
/// them up. Being its own type keeps a joint from being passed where a limb or a mount is wanted.
/// </summary>
public enum JointId
{
    /// <summary>No joint: the parent of a root, a limb with no frame, or a joint a graft cut off.</summary>
    None = -1,
}

/// <summary>The number of a limb in <see cref="Skeleton2D.Limbs"/>. See <see cref="JointId"/>.</summary>
public enum LimbId
{
    /// <summary>No limb, or a limb a graft cut off.</summary>
    None = -1,
}

/// <summary>The number of a mount in <see cref="Skeleton2D.Mounts"/>. See <see cref="JointId"/>.</summary>
public enum MountId
{
    /// <summary>No mount, or a mount a graft cut off.</summary>
    None = -1,
}

/// <summary>
/// Where one skeleton's joints, limbs and mounts are in another that numbers them differently, as a
/// <see cref="SkeletonGraft2D"/> does. Each list is indexed by the old number and holds the new one, or <c>None</c> for what
/// is gone. Clips, masks and drawn pieces made for the old skeleton are renumbered with it.
/// </summary>
public sealed record SkeletonMap2D(ImmutableArray<JointId> Joints, ImmutableArray<LimbId> Limbs, ImmutableArray<MountId> Mounts)
{
    public JointId this[JointId joint] => Joints[(int)joint];
    public LimbId this[LimbId limb] => Limbs[(int)limb];
    public MountId this[MountId mount] => Mounts[(int)mount];
}
