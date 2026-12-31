using App2d.Core.Kinematics;

namespace App2d.Core.Library.Actors.Toads;

/// <summary>Forward-folding knees and rear-facing elbows. The long heels fold almost back to the hips at rest.</summary>
public static class ToadSkeleton
{
    public const JointId
        Trunk = (JointId)0, Head = (JointId)1, Jaw = (JointId)2,
        Hip = (JointId)3, Knee = (JointId)4, Heel = (JointId)5,
        Shoulder = (JointId)6, Elbow = (JointId)7, Hand = (JointId)8,
        FarHip = (JointId)9, FarKnee = (JointId)10, FarHeel = (JointId)11,
        FarShoulder = (JointId)12, FarElbow = (JointId)13, FarHand = (JointId)14;

    public const LimbId Hind = (LimbId)0, Front = (LimbId)1, FarHind = (LimbId)2, FarFront = (LimbId)3;

    public const MountId
        Back = (MountId)0, Face = (MountId)1, Chin = (MountId)2,
        Thigh = (MountId)3, Calf = (MountId)4, Foot = (MountId)5, Arm = (MountId)6, Forearm = (MountId)7, Palm = (MountId)8,
        FarThigh = (MountId)9, FarCalf = (MountId)10, FarFoot = (MountId)11, FarArm = (MountId)12, FarForearm = (MountId)13, FarPalm = (MountId)14;

    public static Skeleton2D Skeleton { get; } = new(
        new("trunk", Skeleton2D.NoParent, new(new(0, .8f))),
        new("head", Trunk, new(new(.36f, .08f))),
        new("jaw", Head, new(new(-.23f, -.06f))),
        new("hip", Trunk, new(new(-.83f, -.18f))),
        new("knee", Hip, new(new(.67f, -.22f))),
        new("heel", Knee, new(new(-.76f, -.31f))),
        new("shoulder", Trunk, new(new(.46f, -.11f))),
        new("elbow", Shoulder, new(new(-.23f, -.35f))),
        new("hand", Elbow, new(new(.41f, -.26f))),
        new("far-hip", Trunk, new(new(-.6f, -.18f))),
        new("far-knee", FarHip, new(new(.67f, -.22f))),
        new("far-heel", FarKnee, new(new(-.76f, -.31f))),
        new("far-shoulder", Trunk, new(new(.81f, -.11f))),
        new("far-elbow", FarShoulder, new(new(-.23f, -.35f))),
        new("far-hand", FarElbow, new(new(.41f, -.26f))))
    {
        Limbs = [new(Heel, 1), new(Hand, -1), new(FarHeel, 1), new(FarHand, -1)],
        Mounts =
        [
            Mount2D.On("back", Trunk), Mount2D.On("face", Head), Mount2D.On("chin", Jaw),
            Mount2D.Aimed("thigh", Hip, Knee), Mount2D.Aimed("calf", Knee, Heel), Mount2D.On("foot", Heel),
            Mount2D.Aimed("arm", Shoulder, Elbow), Mount2D.Aimed("forearm", Elbow, Hand), Mount2D.On("palm", Hand),
            Mount2D.Aimed("far-thigh", FarHip, FarKnee), Mount2D.Aimed("far-calf", FarKnee, FarHeel), Mount2D.On("far-foot", FarHeel),
            Mount2D.Aimed("far-arm", FarShoulder, FarElbow), Mount2D.Aimed("far-forearm", FarElbow, FarHand), Mount2D.On("far-palm", FarHand),
        ],
    };
}
