using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using System.Collections.Immutable;

namespace App2d.Cast.Skeletons;

/// <summary>
/// A person with the baby triceratops's green frilled head grafted onto <see cref="PersonSkeleton.Head"/>. Nothing is cut off
/// the person host, so every joint, limb and mount of <see cref="PersonSkeleton"/> keeps its numbering and plays standard
/// person clips directly, while the dino head carries its authored <c>"horns"</c> attack and hurt colliders and tilts down
/// during a horn charge.
/// </summary>
public static class DinoPerson
{
    public const float HeadScale = 0.95f;
    public const float RushStart = 0.5f;
    public const float BrakeStart = 1.15f;

    // QuadrupedSkeleton.Baby places "head" at (0.679, -0.042) from "body"; offsetting the guest root by the opposite vector
    // seats the dino head pivot directly on PersonSkeleton.Head.
    public static SkeletonGraft2D Graft { get; } = new(
        PersonSkeleton.Skeleton,
        [],
        QuadrupedSkeleton.Baby,
        [
            QuadrupedSkeleton.BodyUp,
            QuadrupedSkeleton.Tail,
            QuadrupedSkeleton.FarHindRoot,
            QuadrupedSkeleton.FarFrontRoot,
            QuadrupedSkeleton.NearHindRoot,
            QuadrupedSkeleton.NearFrontRoot,
        ],
        PersonSkeleton.Head,
        new(new Vector2f(-0.679f, 0.042f) * HeadScale + new Vector2f(0.03f, -0.085f)),
        HeadScale,
        0.04f,
        "dino-");

    public static Skeleton2D Skeleton => Graft.Skeleton;
    public static JointId DinoHeadJoint => Graft.Guest[QuadrupedSkeleton.Head];
    public static MountId DinoHeadMount => Graft.Guest[QuadrupedSkeleton.HeadToHeadUp];

    public static ImmutableArray<Attachment> Body { get; } =
    [
        .. PersonBody.Build(skin: "#e9d3bd", shirt: "#3f4756").Where(piece => piece.Name != "head"),
        .. Attachment.Renumbered(
            [.. QuadrupedBodies.BabyTriceratops.Where(piece => piece.Mount == QuadrupedSkeleton.HeadToHeadUp)],
            Graft.Guest,
            HeadScale),
    ];

    /// <summary>The person's upper body together with the grafted dino head, so a horn charge runs on the legs underneath.</summary>
    public static SkeletonMask2D UpperBody { get; } = new(
        [.. PersonSkeleton.UpperBody.Joints, DinoHeadJoint],
        PersonSkeleton.UpperBody.Limbs,
        [.. PersonSkeleton.UpperBody.Mounts, DinoHeadMount]);

    public static SkeletonClip2D ChargeWindup { get; } = CreateChargeWindup();
    public static SkeletonClip2D ChargeBrake { get; } = CreateChargeBrake();
    public static SkeletonClip2D HornCharge { get; } = CreateHornCharge();

    private static SkeletonClip2D CreateChargeWindup()
    {
        var smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
        return new("dino-person-charge-windup", 0.55f, loop: true)
        {
            Joints =
            [
                new(PersonSkeleton.Hips, Move: new(smooth,
                    new(0f, Vector2f.Zero), new(0.25f, new(-0.04f, -0.07f)), new(0.55f, new(-0.03f, -0.05f)))),
            ],
            Limbs =
            [
                new(PersonSkeleton.RightLeg, Target: new(smooth,
                    new(0f, Vector2f.Zero), new(0.16f, new(0.1f, 0.08f)), new(0.26f, new(0.14f, 0f)),
                    new(0.44f, new(-0.14f, 0f)), new(0.55f, Vector2f.Zero))),
            ],
            Contacts = [new(PersonSkeleton.LeftLeg, 0f, 0.55f, new(-0.04f, 0f))],
            Markers = [new("scrape", 0.24f)],
        };
    }

    private static SkeletonClip2D CreateChargeBrake()
    {
        var smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
        return new("dino-person-charge-brake", 0.5f)
        {
            Joints =
            [
                new(PersonSkeleton.Hips, Move: new(smooth,
                    new(0f, new(0f, -0.06f)), new(0.2f, new(0.05f, -0.13f)), new(0.5f, Vector2f.Zero))),
            ],
            Limbs =
            [
                new(PersonSkeleton.LeftLeg, Target: new(smooth,
                    new(0f, new(0.14f, 0f)), new(0.22f, new(0.2f, 0f)), new(0.5f, Vector2f.Zero))),
                new(PersonSkeleton.RightLeg, Target: new(smooth,
                    new(0f, new(-0.08f, 0f)), new(0.22f, new(-0.04f, 0f)), new(0.5f, Vector2f.Zero))),
            ],
        };
    }

    private static SkeletonClip2D CreateHornCharge()
    {
        var smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
        var smoothTurn = Interpolation.ShortestAngle<float>().WithProgress(Easingf.Smooth);
        return new("dino-person-horn-charge", 1.5f)
        {
            Joints =
            [
                new(PersonSkeleton.Chest,
                    Move: new(smooth,
                        new(0f, Vector2f.Zero), new(0.28f, new(-0.06f, 0f)),
                        new(RushStart, new(0.18f, -0.04f)), new(BrakeStart, new(0.18f, -0.04f)),
                        new(1.5f, Vector2f.Zero)),
                    Turn: new(smoothTurn,
                        new(0f, 0f), new(0.28f, 0.14f),
                        new(RushStart, -0.36f), new(BrakeStart, -0.36f),
                        new(1.5f, 0f))),
                new(DinoHeadJoint,
                    Turn: new(smoothTurn,
                        new(0f, 0f), new(0.28f, -0.1f),
                        new(RushStart, -0.42f), new(BrakeStart, -0.42f),
                        new(1.5f, 0f))),
            ],
            Limbs =
            [
                new(PersonSkeleton.LeftArm, Target: new(smooth,
                    new(0f, Vector2f.Zero), new(0.28f, new(0.1f, 0.14f)),
                    new(RushStart, new(-0.22f, 0.18f)), new(BrakeStart, new(-0.22f, 0.18f)),
                    new(1.5f, Vector2f.Zero))),
                new(PersonSkeleton.RightArm, Target: new(smooth,
                    new(0f, Vector2f.Zero), new(0.28f, new(0.08f, 0.14f)),
                    new(RushStart, new(-0.24f, 0.16f)), new(BrakeStart, new(-0.24f, 0.16f)),
                    new(1.5f, Vector2f.Zero))),
            ],
        };
    }
}
