using App2d.Core.Kinematics;

namespace App2d.Core.Library.Actors.Spiders;

/// <summary>
/// An eight-legged spider seen from the side, facing +X: cephalothorax, bulbous abdomen, a pair of fangs,
/// and four near and four far arched legs placed by two-bone IK.
/// </summary>
public static class SpiderSkeleton
{
    public const JointId
        Thorax = (JointId)0,
        Abdomen = (JointId)1,
        FarFang = (JointId)2,
        NearFang = (JointId)3,
        FarLeg1Root = (JointId)4, FarLeg1Knee = (JointId)5, FarLeg1Foot = (JointId)6,
        FarLeg2Root = (JointId)7, FarLeg2Knee = (JointId)8, FarLeg2Foot = (JointId)9,
        FarLeg3Root = (JointId)10, FarLeg3Knee = (JointId)11, FarLeg3Foot = (JointId)12,
        FarLeg4Root = (JointId)13, FarLeg4Knee = (JointId)14, FarLeg4Foot = (JointId)15,
        NearLeg1Root = (JointId)16, NearLeg1Knee = (JointId)17, NearLeg1Foot = (JointId)18,
        NearLeg2Root = (JointId)19, NearLeg2Knee = (JointId)20, NearLeg2Foot = (JointId)21,
        NearLeg3Root = (JointId)22, NearLeg3Knee = (JointId)23, NearLeg3Foot = (JointId)24,
        NearLeg4Root = (JointId)25, NearLeg4Knee = (JointId)26, NearLeg4Foot = (JointId)27;

    /// <summary>Indices into the skeleton's eight two-bone IK legs.</summary>
    public const LimbId
        FarLeg1 = (LimbId)0, FarLeg2 = (LimbId)1, FarLeg3 = (LimbId)2, FarLeg4 = (LimbId)3,
        NearLeg1 = (LimbId)4, NearLeg2 = (LimbId)5, NearLeg3 = (LimbId)6, NearLeg4 = (LimbId)7;

    public const MountId
        ThoraxArt = (MountId)0,
        AbdomenArt = (MountId)1,
        FarFangArt = (MountId)2,
        NearFangArt = (MountId)3,
        FarLeg1Upper = (MountId)4, FarLeg1Lower = (MountId)5,
        FarLeg2Upper = (MountId)6, FarLeg2Lower = (MountId)7,
        FarLeg3Upper = (MountId)8, FarLeg3Lower = (MountId)9,
        FarLeg4Upper = (MountId)10, FarLeg4Lower = (MountId)11,
        NearLeg1Upper = (MountId)12, NearLeg1Lower = (MountId)13,
        NearLeg2Upper = (MountId)14, NearLeg2Lower = (MountId)15,
        NearLeg3Upper = (MountId)16, NearLeg3Lower = (MountId)17,
        NearLeg4Upper = (MountId)18, NearLeg4Lower = (MountId)19;

    public static Skeleton2D Skeleton { get; } = new(
        new("thorax", Skeleton2D.NoParent, new(new(.14f, .58f))),
        new("abdomen", Thorax, new(new(-.32f, .09f))),
        new("far-fang", Thorax, new(new(.44f, -.03f))) { Layer = .08f },
        new("near-fang", Thorax, new(new(.38f, -.05f))) { Layer = -.08f },

        new("far-leg-1-root", Thorax, new(new(.26f, -.03f))) { Layer = .24f },
        new("far-leg-1-knee", FarLeg1Root, new(new(.46f, .67f))),
        new("far-leg-1-foot", FarLeg1Knee, new(new(.36f, -1.22f))),

        new("far-leg-2-root", Thorax, new(new(.16f, -.04f))) { Layer = .22f },
        new("far-leg-2-knee", FarLeg2Root, new(new(.36f, .59f))),
        new("far-leg-2-foot", FarLeg2Knee, new(new(.18f, -1.13f))),

        new("far-leg-3-root", Thorax, new(new(.02f, -.04f))) { Layer = .22f },
        new("far-leg-3-knee", FarLeg3Root, new(new(-.36f, .59f))),
        new("far-leg-3-foot", FarLeg3Knee, new(new(-.18f, -1.13f))),

        new("far-leg-4-root", Thorax, new(new(-.08f, -.03f))) { Layer = .24f },
        new("far-leg-4-knee", FarLeg4Root, new(new(-.48f, .69f))),
        new("far-leg-4-foot", FarLeg4Knee, new(new(-.44f, -1.24f))),

        new("near-leg-1-root", Thorax, new(new(.14f, -.04f))) { Layer = -.18f },
        new("near-leg-1-knee", NearLeg1Root, new(new(.46f, .72f))),
        new("near-leg-1-foot", NearLeg1Knee, new(new(.36f, -1.26f))),

        new("near-leg-2-root", Thorax, new(new(.04f, -.05f))) { Layer = -.20f },
        new("near-leg-2-knee", NearLeg2Root, new(new(.36f, .64f))),
        new("near-leg-2-foot", NearLeg2Knee, new(new(.18f, -1.17f))),

        new("near-leg-3-root", Thorax, new(new(-.08f, -.05f))) { Layer = -.20f },
        new("near-leg-3-knee", NearLeg3Root, new(new(-.36f, .64f))),
        new("near-leg-3-foot", NearLeg3Knee, new(new(-.18f, -1.17f))),

        new("near-leg-4-root", Thorax, new(new(-.18f, -.04f))) { Layer = -.18f },
        new("near-leg-4-knee", NearLeg4Root, new(new(-.48f, .74f))),
        new("near-leg-4-foot", NearLeg4Knee, new(new(-.44f, -1.28f))))
    {
        Limbs =
        [
            new(FarLeg1Foot, 1),
            new(FarLeg2Foot, 1),
            new(FarLeg3Foot, -1),
            new(FarLeg4Foot, -1),
            new(NearLeg1Foot, 1),
            new(NearLeg2Foot, 1),
            new(NearLeg3Foot, -1),
            new(NearLeg4Foot, -1),
        ],
        Mounts =
        [
            Mount2D.On("thorax-art", Thorax),
            Mount2D.On("abdomen-art", Abdomen),
            Mount2D.On("far-fang-art", FarFang),
            Mount2D.On("near-fang-art", NearFang),
            Mount2D.Aimed("far-leg-1-upper", FarLeg1Root, FarLeg1Knee),
            Mount2D.Aimed("far-leg-1-lower", FarLeg1Knee, FarLeg1Foot),
            Mount2D.Aimed("far-leg-2-upper", FarLeg2Root, FarLeg2Knee),
            Mount2D.Aimed("far-leg-2-lower", FarLeg2Knee, FarLeg2Foot),
            Mount2D.Aimed("far-leg-3-upper", FarLeg3Root, FarLeg3Knee),
            Mount2D.Aimed("far-leg-3-lower", FarLeg3Knee, FarLeg3Foot),
            Mount2D.Aimed("far-leg-4-upper", FarLeg4Root, FarLeg4Knee),
            Mount2D.Aimed("far-leg-4-lower", FarLeg4Knee, FarLeg4Foot),
            Mount2D.Aimed("near-leg-1-upper", NearLeg1Root, NearLeg1Knee),
            Mount2D.Aimed("near-leg-1-lower", NearLeg1Knee, NearLeg1Foot),
            Mount2D.Aimed("near-leg-2-upper", NearLeg2Root, NearLeg2Knee),
            Mount2D.Aimed("near-leg-2-lower", NearLeg2Knee, NearLeg2Foot),
            Mount2D.Aimed("near-leg-3-upper", NearLeg3Root, NearLeg3Knee),
            Mount2D.Aimed("near-leg-3-lower", NearLeg3Knee, NearLeg3Foot),
            Mount2D.Aimed("near-leg-4-upper", NearLeg4Root, NearLeg4Knee),
            Mount2D.Aimed("near-leg-4-lower", NearLeg4Knee, NearLeg4Foot),
        ],
    };
}
