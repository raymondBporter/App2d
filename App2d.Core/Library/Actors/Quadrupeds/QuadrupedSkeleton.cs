using App2d.Core.Kinematics;

namespace App2d.Core.Library.Actors.Quadrupeds;

/// <summary>A four-legged body seen from the side, facing +X: body, head and tail, and a near and a far pair of legs that IK places on the ground.</summary>
public static class QuadrupedSkeleton
{
    public const JointId
        Body = (JointId)0, BodyUp = (JointId)1, Head = (JointId)2, HeadUp = (JointId)3, Tail = (JointId)4, TailUp = (JointId)5, FarHindRoot = (JointId)6, FarHindJoint = (JointId)7, FarHindFoot = (JointId)8, FarFrontRoot = (JointId)9,
        FarFrontJoint = (JointId)10, FarFrontFoot = (JointId)11, NearHindRoot = (JointId)12, NearHindJoint = (JointId)13, NearHindFoot = (JointId)14, NearFrontRoot = (JointId)15, NearFrontJoint = (JointId)16,
        NearFrontFoot = (JointId)17;
    /// <summary>Indices into the skeleton's limbs.</summary>
    public const LimbId FarHind = (LimbId)0, FarFront = (LimbId)1, NearHind = (LimbId)2, NearFront = (LimbId)3;
    /// <summary>Indices into the skeleton's mounts.</summary>
    public const MountId
        HeadArt = (MountId)0, BodyArt = (MountId)1, TailToTailUp = (MountId)2, FarHindRootToFarHindJoint = (MountId)3, FarHindJointToFarHindFoot = (MountId)4, FarHindFootUpright = (MountId)5,
        FarFrontRootToFarFrontJoint = (MountId)6, FarFrontJointToFarFrontFoot = (MountId)7, FarFrontFootUpright = (MountId)8, NearHindRootToNearHindJoint = (MountId)9,
        NearHindJointToNearHindFoot = (MountId)10, NearHindFootUpright = (MountId)11, NearFrontRootToNearFrontJoint = (MountId)12, NearFrontJointToNearFrontFoot = (MountId)13,
        NearFrontFootUpright = (MountId)14, BodyToBodyUp = (MountId)15, HeadToHeadUp = (MountId)16;

    public const float BullScale = .9f;
    public const float BearScale = 1.05f;
    public const float WolfScale = .74f;
    public const float AlligatorScale = .86f;

    /// <summary>Horse and bull share the same stifle, hock and hoof proportions.</summary>
    public static Skeleton2D Skeleton { get; } = Build(1f, hooves: true);
    public static Skeleton2D Bull { get; } = Build(BullScale, hooves: true);
    public static Skeleton2D Bear { get; } = Build(BearScale, hooves: false);
    public static Skeleton2D Wolf { get; } = BuildWithJaw(WolfScale);
    public static Skeleton2D Alligator { get; } = BuildWithJaw(AlligatorScale);

    // Append the jaw so biting animals can still play all four-legged clips as authored.
    public const JointId Jaw = NearFrontFoot + 1;
    public const MountId JawArt = HeadToHeadUp + 1;

    private static Skeleton2D BuildWithJaw(float scale)
    {
        var rig = Build(scale, hooves: false, headHeight: .18f);
        var jaw = new Joint2D("jaw", Head, new(new Vector2f(.12f, -.09f) * scale), JointLimits2D.Hinge(), scale);
        return new Skeleton2D([.. rig.Joints, jaw])
        {
            Limbs = rig.Limbs,
            TravelScale = rig.TravelScale,
            Mounts = [.. rig.Mounts, Mount2D.On("jaw-art", Jaw)],
        };
    }

    internal static Skeleton2D Build(float scale, bool hooves, float headHeight = -.06f)
    {
        // A hoofed hind chain starts at the forward stifle under the haunch. The hock
        // folds behind it and the long lower leg comes down almost vertically.
        // Paws keep the original higher pivot and more even segment lengths.
        var stifle = hooves ? new Vector2f(.15f, -.24f) : new Vector2f(0f, -.08f);
        var hock = hooves ? new Vector2f(-.27f, -.27f) : new Vector2f(-.16f, -.38f);
        var hindFoot = hooves ? new Vector2f(.08f, -.317f) : new Vector2f(.14f, -.367f);
        var knee = hooves ? new Vector2f(.12f, -.39f) : new Vector2f(.12f, -.38f);
        var frontFoot = hooves ? new Vector2f(-.10f, -.357f) : new Vector2f(-.14f, -.367f);
        var shoulder = hooves ? .4f : .56f;

        return new Skeleton2D(
            new("body", Skeleton2D.NoParent, new(new Vector2f(-0.25f, 0.92f) * scale)) { MoveScale = scale },
            new("body-up", Body, new(new Vector2f(0f, 0.5f) * scale)) { MoveScale = scale },
            new("head", Body, new(new Vector2f(.97f, headHeight) * scale)) { MoveScale = scale },
            new("head-up", Head, new(new Vector2f(0f, 0.5f) * scale)) { MoveScale = scale },
            new("tail", Body, new(new Vector2f(-0.79f, 0.06f) * scale)) { MoveScale = scale },
            new("tail-up", Tail, new(new Vector2f(0f, 0.5f) * scale)) { MoveScale = scale },
            new("far-hind-root", Body, new((new Vector2f(-.47f, 0) + stifle) * scale)) { MoveScale = scale, Layer = .16f * scale },
            new("far-hind-joint", FarHindRoot, new(hock * scale)) { MoveScale = scale },
            new("far-hind-foot", FarHindJoint, new(hindFoot * scale)) { MoveScale = scale },
            new("far-front-root", Body, new(new Vector2f(shoulder + .23f, -.08f) * scale)) { MoveScale = scale, Layer = .16f * scale },
            new("far-front-joint", FarFrontRoot, new(knee * scale)) { MoveScale = scale },
            new("far-front-foot", FarFrontJoint, new(frontFoot * scale)) { MoveScale = scale },
            new("near-hind-root", Body, new((new Vector2f(-.7f, 0) + stifle) * scale)) { MoveScale = scale, Layer = -.12f * scale },
            new("near-hind-joint", NearHindRoot, new(hock * scale)) { MoveScale = scale },
            new("near-hind-foot", NearHindJoint, new(hindFoot * scale)) { MoveScale = scale },
            new("near-front-root", Body, new(new Vector2f(shoulder, -.08f) * scale)) { MoveScale = scale, Layer = -.12f * scale },
            new("near-front-joint", NearFrontRoot, new(knee * scale)) { MoveScale = scale },
            new("near-front-foot", NearFrontJoint, new(frontFoot * scale)) { MoveScale = scale })
        {
            Limbs = [
                new(FarHindFoot, -1, TargetScale: scale),
                new(FarFrontFoot, 1, TargetScale: scale),
                new(NearHindFoot, -1, TargetScale: scale),
                new(NearFrontFoot, 1, TargetScale: scale),
            ],
            TravelScale = scale,
            Mounts = [
                Mount2D.Aimed("head-art", Head, HeadUp), Mount2D.Aimed("body-art", Body, BodyUp), Mount2D.Aimed("tail-to-tail-up", Tail, TailUp),
                Mount2D.Aimed("far-hind-root-to-far-hind-joint", FarHindRoot, FarHindJoint),
                Mount2D.Aimed("far-hind-joint-to-far-hind-foot", FarHindJoint, FarHindFoot), Mount2D.Upright("far-hind-foot-upright", FarHindFoot),
                Mount2D.Aimed("far-front-root-to-far-front-joint", FarFrontRoot, FarFrontJoint),
                Mount2D.Aimed("far-front-joint-to-far-front-foot", FarFrontJoint, FarFrontFoot), Mount2D.Upright("far-front-foot-upright", FarFrontFoot),
                Mount2D.Aimed("near-hind-root-to-near-hind-joint", NearHindRoot, NearHindJoint),
                Mount2D.Aimed("near-hind-joint-to-near-hind-foot", NearHindJoint, NearHindFoot), Mount2D.Upright("near-hind-foot-upright", NearHindFoot),
                Mount2D.Aimed("near-front-root-to-near-front-joint", NearFrontRoot, NearFrontJoint),
                Mount2D.Aimed("near-front-joint-to-near-front-foot", NearFrontJoint, NearFrontFoot),
                Mount2D.Upright("near-front-foot-upright", NearFrontFoot), Mount2D.Aimed("body-to-body-up", Body, BodyUp),
                Mount2D.Aimed("head-to-head-up", Head, HeadUp)],
        };
    }
}
