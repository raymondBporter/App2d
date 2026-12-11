using App2d.Core.Kinematics;

namespace App2d.Cast.Skeletons;

/// <summary>A flying pterosaur seen from the side, facing +X. Every joint is keyed; nothing is placed by IK.</summary>
public static class PterosaurSkeleton
{
    public const JointId
        Body = (JointId)0, BodyUp = (JointId)1, Head = (JointId)2, HeadUp = (JointId)3, Jaw = (JointId)4, JawUp = (JointId)5, NearShoulder = (JointId)6, NearBend = (JointId)7, NearTip = (JointId)8, NearLeg = (JointId)9, NearFoot = (JointId)10,
        NearToe0 = (JointId)11, NearToe1 = (JointId)12, NearToe2 = (JointId)13, FarShoulder = (JointId)14, FarBend = (JointId)15, FarTip = (JointId)16, FarLeg = (JointId)17, FarFoot = (JointId)18, FarToe0 = (JointId)19,
        FarToe1 = (JointId)20, FarToe2 = (JointId)21;
    /// <summary>Indices into the skeleton's mounts.</summary>
    public const MountId
        HeadArt = (MountId)0, BodyArt = (MountId)1, BodyToBodyUp = (MountId)2, FarShoulderUpright = (MountId)3, FarShoulderToFarBend = (MountId)4, FarBendToFarTip = (MountId)5, FarTipToFarBend = (MountId)6,
        FarTipUpright = (MountId)7, FarBendUpright = (MountId)8, NearShoulderUpright = (MountId)9, NearShoulderToNearBend = (MountId)10, NearBendToNearTip = (MountId)11, NearTipToNearBend = (MountId)12,
        NearTipUpright = (MountId)13, NearBendUpright = (MountId)14, HeadToHeadUp = (MountId)15, JawToJawUp = (MountId)16;

    /// <summary>The pterosaur at rest, wings spread.</summary>
    public static Skeleton2D Skeleton { get; } = new(
        new("body", Skeleton2D.NoParent, new(new(0f, 0.7f))),
        new("body-up", Body, new(new(0f, 0.5f))),
        new("head", Body, new(new(0.3f, 0.05f))),
        new("head-up", Head, new(new(0f, 0.5f))),
        new("jaw", Head, new(new(0.14f, -0.07f))),
        new("jaw-up", Jaw, new(new(0f, 0.5f))),
        new("near-shoulder", Body, new(new(-0.1f, 0.12f))) { Layer = -0.02f },
        new("near-bend", NearShoulder, new(new(-0.38f, 0.48f))),
        new("near-tip", NearBend, new(new(-0.6f, 0.25f))),
        new("near-leg", Body, new(new(-0.08f, -0.19f))) { Layer = -0.02f },
        new("near-foot", NearLeg, new(new(-0.01f, -0.19f))),
        new("near-toe-0", NearFoot, new(new(-0.045f, -0.05f))),
        new("near-toe-1", NearFoot, new(new(0f, -0.065f))),
        new("near-toe-2", NearFoot, new(new(0.045f, -0.05f))),
        new("far-shoulder", Body, new(new(0.1f, 0.12f))) { Layer = 0.12f },
        new("far-bend", FarShoulder, new(new(0.38f, 0.48f))),
        new("far-tip", FarBend, new(new(0.6f, 0.25f))),
        new("far-leg", Body, new(new(0.08f, -0.19f))) { Layer = 0.12f },
        new("far-foot", FarLeg, new(new(0.01f, -0.19f))),
        new("far-toe-0", FarFoot, new(new(-0.045f, -0.05f))),
        new("far-toe-1", FarFoot, new(new(0f, -0.065f))),
        new("far-toe-2", FarFoot, new(new(0.045f, -0.05f))))
    {
        Mounts = [
            Mount2D.Aimed("head-art", Head, HeadUp), Mount2D.Aimed("body-art", Body, BodyUp), Mount2D.Aimed("body-to-body-up", Body, BodyUp),
            Mount2D.Upright("far-shoulder-upright", FarShoulder), Mount2D.Aimed("far-shoulder-to-far-bend", FarShoulder, FarBend),
            Mount2D.Aimed("far-bend-to-far-tip", FarBend, FarTip), Mount2D.Aimed("far-tip-to-far-bend", FarTip, FarBend),
            Mount2D.Upright("far-tip-upright", FarTip), Mount2D.Upright("far-bend-upright", FarBend),
            Mount2D.Upright("near-shoulder-upright", NearShoulder), Mount2D.Aimed("near-shoulder-to-near-bend", NearShoulder, NearBend),
            Mount2D.Aimed("near-bend-to-near-tip", NearBend, NearTip), Mount2D.Aimed("near-tip-to-near-bend", NearTip, NearBend),
            Mount2D.Upright("near-tip-upright", NearTip), Mount2D.Upright("near-bend-upright", NearBend),
            Mount2D.Aimed("head-to-head-up", Head, HeadUp), Mount2D.Aimed("jaw-to-jaw-up", Jaw, JawUp)],
    };
}
