using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;

namespace App2d.Core.Library.Actors;

/// <summary>The cloth bobs above a grounded movement box. The leading sleeve casts and strikes.</summary>
public static class GhostRig
{
    private const JointId Hood = (JointId)0, Sleeve = (JointId)1, Hem = (JointId)2;
    public const MountId Sheet = (MountId)0, Hand = (MountId)1;
    private const MountId Fringe = (MountId)2;
    private static readonly Interpolator<Vector2f, float> Smooth = Interpolation.Default<Vector2f, float>().WithProgress(Easingf.SineInOut);

    public static Skeleton2D Skeleton { get; } = new(
        new("hood", Skeleton2D.NoParent, default),
        new("sleeve", Hood, new(new(.46f, 1.05f))),
        new("hem", Hood, new(new(0, .89f))))
    {
        Mounts = [Mount2D.On("sheet", Hood), Mount2D.On("hand", Sleeve), Mount2D.On("fringe", Hem)]
    };

    public static SkeletonClip2D Float { get; } = new("ghost-float", 1.8f, loop: true)
    {
        Joints =
        [
            new(Hood, Move: new(Smooth, new(0, default), new(.9f, new(0, .13f)), new(1.8f, default))),
            new(Sleeve, Move: new(Smooth, new(0, default), new(.9f, new(.06f, -.07f)), new(1.8f, default))),
            new(Hem, Turn: Track.Angle(new(0, -.12f), new(.9f, .09f), new(1.8f, -.12f))),
        ],
    };

    public static SkeletonClip2D Cast { get; } = new("ghost-cast", .5f)
    {
        Joints =
        [
            new(Hood, Move: new(Smooth, new(0, default), new(.32f, new(-.07f, .13f)), new(.5f, default))),
            new(Sleeve, Move: new(Smooth, new(0, default), new(.3f, new(-.14f, .16f)), new(.5f, new(.13f, 0)))),
        ],
    };

    public static SkeletonClip2D Swipe { get; } = new("ghost-swipe", .7f)
    {
        Joints =
        [
            new(Hood, Move: new(Smooth, new(0, default), new(.21f, new(-.1f, .07f)), new(.36f, new(.26f, 0)), new(.7f, default))),
            new(Sleeve, Move: new(Smooth, new(0, default), new(.2f, new(-.11f, .25f)), new(.36f, new(.23f, -.06f)), new(.7f, default))),
        ],
        Markers = [new("strike", .25f), new("recover", .45f)],
    };

    public static SkeletonClip2D Collapse { get; } = new("ghost-collapse", .6f)
    {
        Joints = [new(Hood, Move: new(Smooth, new(0, default), new(.12f, new(0, .15f)), new(.6f, new(0, -1.76f))))],
    };

    private static readonly RenderMaterial2D Silk = RenderMaterial2D.FromColors(new Color4b(241, 249, 255, 208),
        new Color4b(94, 107, 155, 195), .018f, StrokeUnits2D.World);
    private static readonly RenderMaterial2D Fold = RenderMaterial2D.FromColors(new Color4b(133, 160, 213, 135));

    public static ImmutableArray<Attachment> Body { get; } =
    [
        Attachment.Graphic("fringe", Fringe, RenderGraphic.Group(
            Polygon(Silk, 0, new(-.36f, .14f), new(.34f, .14f), new(.4f, -.28f), new(.48f, -.5f),
                new(.28f, -.42f), new(.23f, -.23f), new(.17f, -.57f), new(.04f, -.47f), new(-.1f, -.68f),
                new(-.19f, -.34f), new(-.34f, -.57f), new(-.32f, -.22f), new(-.54f, -.43f), new(-.66f, -.42f),
                new(-.49f, -.17f)),
            Polygon(Fold, -.002f, new(-.32f, 0), new(-.19f, -.34f), new(-.34f, -.57f), new(-.32f, -.22f), new(-.54f, -.43f)),
            Polygon(Fold, -.002f, new(.04f, -.47f), new(.12f, -.04f), new(.17f, -.57f))), .03f),
        Attachment.Graphic("hood", Sheet, RenderGraphic.Group(
            Polygon(Silk, 0, new(-.59f, .69f), new(-.43f, 1.12f), new(-.39f, 1.54f), new(-.33f, 1.69f),
                new(-.22f, 1.8f), new(-.08f, 1.86f), new(.09f, 1.86f), new(.23f, 1.8f), new(.34f, 1.68f),
                new(.39f, 1.51f), new(.38f, 1.22f), new(.44f, .78f), new(.25f, .91f), new(.12f, .68f),
                new(-.04f, .85f), new(-.2f, .58f), new(-.28f, .91f)),
            Polygon(Fold, -.003f, new(-.59f, .69f), new(-.43f, 1.12f), new(-.39f, 1.54f), new(-.28f, 1.73f),
                new(-.29f, 1.33f), new(-.18f, 1.12f), new(-.2f, .58f), new(-.28f, .91f)),
            Oval("#2b244d", -.01f, .05f, 1.5f, .078f, .123f),
            Oval("#2b244d", -.01f, .29f, 1.51f, .05f, .105f),
            Oval("#bb91ff", -.012f, .079f, 1.49f, .029f, .044f),
            Oval("#bb91ff", -.012f, .308f, 1.50f, .019f, .038f),
            Oval("#39325f", -.01f, .189f, 1.287f, .047f, .074f))),
        Attachment.Graphic("sleeve", Hand, RenderGraphic.Group(
            Polygon(Silk, 0, new(-.47f, .04f), new(-.26f, .11f), new(.035f, .095f), new(.12f, .025f),
                new(.14f, -.12f), new(.035f, -.07f), new(-.06f, -.27f), new(-.12f, -.1f),
                new(-.34f, -.19f), new(-.26f, -.04f)),
            Polygon(Fold, -.002f, new(-.34f, -.19f), new(-.26f, -.04f), new(.035f, -.07f), new(-.12f, -.1f))), -.035f),
    ];
}
