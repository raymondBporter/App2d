using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;

namespace App2d.Core.Library.Elementals;

/// <summary>A single rotating funnel with a second mount for anything that rides the wind.</summary>
public static class AirElementalRig
{
    public const JointId Funnel = (JointId)0;
    public const MountId Wind = (MountId)0, Spark = (MountId)1;

    public static Skeleton2D Skeleton { get; } = new(new Joint2D("funnel", Skeleton2D.NoParent, default))
    {
        Mounts = [Mount2D.On("wind", Funnel), Mount2D.On("spark", Funnel, new(new(.43f, 1.25f)))]
    };

    public static ImmutableArray<Attachment> BuildBody(CollisionMask wind = default) =>
    [
        Attachment.Graphic("twister", Wind, ElementalBody.Air(), stateSlot: "vortex",
            colliders: PartCollider.Optional("wind", wind,
                ConvexPolygon2D.Create([new(-.12f, .1f), new(.12f, .1f), new(.68f, 1.8f), new(-.68f, 1.8f)])))
    ];

    public static SkeletonClip2D Swirl { get; } = new("swirl", 1.2f, loop: true)
    {
        Joints = [new(Funnel, Turn: Track.Angle(new(0, -.06f), new(.6f, .06f), new(1.2f, -.06f)))]
    };

    public static SkeletonClip2D GatherStorm { get; } = new("gather-storm", .6f)
    {
        Joints = [new(Funnel, Turn: Track.Angle(new(0, 0), new(.45f, .14f), new(.6f, -.2f)))]
    };

    public static SkeletonClip2D Dissipate { get; } = new("dissipate", .55f)
    {
        AttachmentStates = [new("vortex", Track.Held<string>(new(0, "weak"), new(.18f, "gust"), new(.38f, "dust")))]
    };
}
