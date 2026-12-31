using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Collections.Immutable;

namespace App2d.Core.Library.Actors.Hybrids;

/// <summary>
/// A person with the bull's head grafted onto <see cref="PersonSkeleton.Head"/>. Nothing is cut off
/// the person host, so every joint, limb and mount of <see cref="PersonSkeleton"/> keeps its numbering and plays standard
/// person clips directly. The bull head tilts down during a horn charge.
/// </summary>
public static class Minotaur
{
    public const float HeadScale = 0.72f;
    public const float RushStart = 0.5f;
    public const float BrakeStart = 1.15f;

    // Cancel the guest's neck offset to pivot the horns at the person's head.
    public static SkeletonGraft2D Graft { get; } = new(
        PersonSkeleton.Skeleton,
        [],
        QuadrupedSkeleton.Bull,
        [
            QuadrupedSkeleton.BodyUp,
            QuadrupedSkeleton.Tail,
            QuadrupedSkeleton.FarHindRoot,
            QuadrupedSkeleton.FarFrontRoot,
            QuadrupedSkeleton.NearHindRoot,
            QuadrupedSkeleton.NearFrontRoot,
        ],
        PersonSkeleton.Head,
        new(new Vector2f(-.97f, .06f) * QuadrupedSkeleton.BullScale * HeadScale + new Vector2f(0.03f, -0.085f)),
        HeadScale,
        0.04f,
        "bull-");

    public static Skeleton2D Skeleton => Graft.Skeleton;
    public static JointId BullHeadJoint => Graft.Guest[QuadrupedSkeleton.Head];
    public static MountId BullHeadMount => Graft.Guest[QuadrupedSkeleton.HeadToHeadUp];

    public static ImmutableArray<Attachment> BuildBody(PersonContacts person = default, PartContact head = default, PartContact horns = default) =>
    [
        .. PersonBody.Build(skin: "#a4623d", contacts: person).Where(piece => piece.Name != "head"),
        .. Attachment.Renumbered(QuadrupedBodies.BullHead(head, horns), Graft.Guest, QuadrupedSkeleton.BullScale * HeadScale),
        Attachment.Shape("nose-ring", BullHeadMount, Ellipse2D.Create(new(.078f, .089f), new(.435f, -.29f)),
            Paints.Paint("#d39270", .032f, "#f8bd59"), -.25f)
            .Transformed(Similarity2D.FromScale(QuadrupedSkeleton.BullScale * HeadScale)),
    ];

    /// <summary>The person's upper body together with the grafted bull head, so a horn charge runs on the legs underneath.</summary>
    public static SkeletonMask2D UpperBody { get; } = new(
        [.. PersonSkeleton.UpperBody.Joints, BullHeadJoint],
        PersonSkeleton.UpperBody.Limbs,
        [.. PersonSkeleton.UpperBody.Mounts, BullHeadMount]);

    public static SkeletonClip2D HornCharge { get; } = CreateHornCharge();

    private static SkeletonClip2D CreateHornCharge()
    {
        var smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.Smooth);
        var smoothTurn = Interpolation.ShortestAngle<float>().WithProgress(Easingf.Smooth);
        return new("minotaur-horn-charge", 1.5f)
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
                new(BullHeadJoint,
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
