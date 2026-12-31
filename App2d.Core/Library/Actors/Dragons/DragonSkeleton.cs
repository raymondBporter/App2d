using App2d.Core.Kinematics;

namespace App2d.Core.Library.Actors.Dragons;

/// <summary>
/// A winged dragon seen from the side, facing +X. Each wing has two articulated folds
/// (shoulder -> elbow -> wrist -> tip), one fold more than <see cref="Flyers.HawkSkeleton"/>.
/// Every joint is keyed directly; nothing is placed by IK.
/// </summary>
public static class DragonSkeleton
{
    public const JointId
        Body = (JointId)0,
        NeckBase = (JointId)1,
        NeckMid = (JointId)2,
        Head = (JointId)3,
        Jaw = (JointId)4,
        Tail0 = (JointId)5,
        Tail1 = (JointId)6,
        Tail2 = (JointId)7,
        Tail3 = (JointId)8,
        TailTip = (JointId)9,
        FarHindHip = (JointId)10,
        FarHindKnee = (JointId)11,
        FarHindFoot = (JointId)12,
        FarFrontShoulder = (JointId)13,
        FarFrontElbow = (JointId)14,
        FarFrontClaw = (JointId)15,
        NearHindHip = (JointId)16,
        NearHindKnee = (JointId)17,
        NearHindFoot = (JointId)18,
        NearFrontShoulder = (JointId)19,
        NearFrontElbow = (JointId)20,
        NearFrontClaw = (JointId)21,
        FarWingShoulder = (JointId)22,
        FarWingElbow = (JointId)23,
        FarWingWrist = (JointId)24,
        FarWingTip = (JointId)25,
        NearWingShoulder = (JointId)26,
        NearWingElbow = (JointId)27,
        NearWingWrist = (JointId)28,
        NearWingTip = (JointId)29;

    public const MountId
        BodyArt = (MountId)0,
        NeckLowerArt = (MountId)1,
        NeckUpperArt = (MountId)2,
        HeadArt = (MountId)3,
        JawArt = (MountId)4,
        Mouth = (MountId)5,
        Tail0Art = (MountId)6,
        Tail1Art = (MountId)7,
        Tail2Art = (MountId)8,
        Tail3Art = (MountId)9,
        FarHindThigh = (MountId)10,
        FarHindShin = (MountId)11,
        FarHindFootArt = (MountId)12,
        FarFrontUpper = (MountId)13,
        FarFrontLower = (MountId)14,
        FarFrontClawArt = (MountId)15,
        NearHindThigh = (MountId)16,
        NearHindShin = (MountId)17,
        NearHindFootArt = (MountId)18,
        NearFrontUpper = (MountId)19,
        NearFrontLower = (MountId)20,
        NearFrontClawArt = (MountId)21,
        FarWingShoulderOn = (MountId)22,
        FarWingUpper = (MountId)23,
        FarWingForearm = (MountId)24,
        FarWingHand = (MountId)25,
        FarWingTipOn = (MountId)26,
        NearWingShoulderOn = (MountId)27,
        NearWingUpper = (MountId)28,
        NearWingForearm = (MountId)29,
        NearWingHand = (MountId)30,
        NearWingTipOn = (MountId)31;

    /// <summary>The dragon at rest in flight, double-folded wings raised.</summary>
    public static Skeleton2D Skeleton { get; } = new(
        new("body", Skeleton2D.NoParent, new(new(0f, 1.05f))),
        new("neck-base", Body, new(new(0.56f, 0.14f))) { Layer = -0.16f },
        new("neck-mid", NeckBase, new(new(0.34f, 0.24f))),
        new("head", NeckMid, new(new(0.34f, 0.14f))) { Layer = -0.06f },
        new("jaw", Head, new(new(0.08f, -0.10f))) { Layer = -0.02f },

        new("tail-0", Body, new(new(-0.58f, -0.04f))) { Layer = 0.08f },
        new("tail-1", Tail0, new(new(-0.46f, -0.08f))),
        new("tail-2", Tail1, new(new(-0.44f, -0.04f))),
        new("tail-3", Tail2, new(new(-0.40f, 0.05f))),
        new("tail-tip", Tail3, new(new(-0.34f, 0.10f))),

        new("far-hind-hip", Body, new(new(-0.30f, -0.22f))) { Layer = 0.20f },
        new("far-hind-knee", FarHindHip, new(new(-0.14f, -0.28f))),
        new("far-hind-foot", FarHindKnee, new(new(0.14f, -0.28f))),
        new("far-front-shoulder", Body, new(new(0.42f, -0.20f))) { Layer = 0.20f },
        new("far-front-elbow", FarFrontShoulder, new(new(-0.08f, -0.26f))),
        new("far-front-claw", FarFrontElbow, new(new(0.20f, -0.22f))),

        new("near-hind-hip", Body, new(new(-0.44f, -0.22f))) { Layer = -0.06f },
        new("near-hind-knee", NearHindHip, new(new(-0.14f, -0.28f))),
        new("near-hind-foot", NearHindKnee, new(new(0.14f, -0.28f))),
        new("near-front-shoulder", Body, new(new(0.28f, -0.20f))) { Layer = -0.06f },
        new("near-front-elbow", NearFrontShoulder, new(new(-0.08f, -0.26f))),
        new("near-front-claw", NearFrontElbow, new(new(0.20f, -0.22f))),

        // Far wing: double-folded (shoulder -> elbow -> wrist -> tip), spreading high & forward behind the torso.
        new("far-wing-shoulder", Body, new(new(0.32f, 0.24f))) { Layer = 0.28f },
        new("far-wing-elbow", FarWingShoulder, new(new(0.12f, 0.50f))),
        new("far-wing-wrist", FarWingElbow, new(new(0.42f, 0.56f))),
        new("far-wing-tip", FarWingWrist, new(new(-0.38f, 0.78f))),

        // Near wing: double-folded (shoulder -> elbow -> wrist -> tip), spreading wide & back on the near flank.
        new("near-wing-shoulder", Body, new(new(0.14f, 0.22f))) { Layer = -0.12f },
        new("near-wing-elbow", NearWingShoulder, new(new(-0.38f, 0.42f))),
        new("near-wing-wrist", NearWingElbow, new(new(0.16f, 0.68f))),
        new("near-wing-tip", NearWingWrist, new(new(-1.18f, 0.40f))))
    {
        Mounts =
        [
            Mount2D.On("body-art", Body),
            Mount2D.Aimed("neck-lower", NeckBase, NeckMid),
            Mount2D.Aimed("neck-upper", NeckMid, Head),
            Mount2D.On("head-art", Head),
            Mount2D.On("jaw-art", Jaw),
            Mount2D.On("mouth", Head, new(new(0.64f, -0.09f))),

            Mount2D.Aimed("tail-0", Tail0, Tail1),
            Mount2D.Aimed("tail-1", Tail1, Tail2),
            Mount2D.Aimed("tail-2", Tail2, Tail3),
            Mount2D.Aimed("tail-3", Tail3, TailTip),

            Mount2D.Aimed("far-hind-thigh", FarHindHip, FarHindKnee),
            Mount2D.Aimed("far-hind-shin", FarHindKnee, FarHindFoot),
            Mount2D.On("far-hind-foot-art", FarHindFoot),
            Mount2D.Aimed("far-front-upper", FarFrontShoulder, FarFrontElbow),
            Mount2D.Aimed("far-front-lower", FarFrontElbow, FarFrontClaw),
            Mount2D.On("far-front-claw-art", FarFrontClaw),

            Mount2D.Aimed("near-hind-thigh", NearHindHip, NearHindKnee),
            Mount2D.Aimed("near-hind-shin", NearHindKnee, NearHindFoot),
            Mount2D.On("near-hind-foot-art", NearHindFoot),
            Mount2D.Aimed("near-front-upper", NearFrontShoulder, NearFrontElbow),
            Mount2D.Aimed("near-front-lower", NearFrontElbow, NearFrontClaw),
            Mount2D.On("near-front-claw-art", NearFrontClaw),

            Mount2D.On("far-wing-shoulder-on", FarWingShoulder),
            Mount2D.Aimed("far-wing-upper", FarWingShoulder, FarWingElbow),
            Mount2D.Aimed("far-wing-forearm", FarWingElbow, FarWingWrist),
            Mount2D.Aimed("far-wing-hand", FarWingWrist, FarWingTip),
            Mount2D.On("far-wing-tip-on", FarWingTip),

            Mount2D.On("near-wing-shoulder-on", NearWingShoulder),
            Mount2D.Aimed("near-wing-upper", NearWingShoulder, NearWingElbow),
            Mount2D.Aimed("near-wing-forearm", NearWingElbow, NearWingWrist),
            Mount2D.Aimed("near-wing-hand", NearWingWrist, NearWingTip),
            Mount2D.On("near-wing-tip-on", NearWingTip),
        ],
    };
}
