using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Humanoids;

public static class OrcStaff
{
    private const string Bark = "#84492d", Wood = "#d18b49", Ink = "#281d25";

    // The striking end points along +X in the same grip as the overhead swing.
    public static Attachment Build(CollisionMask attack = default) =>
        Attachment.Graphic("gnarled-staff", SwordHand, RenderGraphic.Group(
            Polygon(Paint(Bark, .021f, Ink), 0,
                new(-.77f, -.042f), new(-.54f, .016f), new(-.32f, -.049f), new(.13f, -.047f),
                new(.35f, -.113f), new(.52f, -.036f), new(.68f, -.119f), new(.86f, -.093f),
                new(1.02f, -.161f), new(1.15f, -.053f), new(1.047f, -.075f), new(.894f, .018f),
                new(.95f, .122f), new(1.113f, .158f), new(1.17f, .104f), new(1.127f, .234f),
                new(.929f, .245f), new(.78f, .112f), new(.65f, .172f), new(.71f, .044f),
                new(.549f, .098f), new(.374f, .025f), new(.12f, .05f), new(-.32f, .047f),
                new(-.529f, .104f), new(-.777f, .013f)),
            Line(Wood, -.004f, .024f, [new(-.673f, .014f), new(-.527f, .065f), new(-.302f, .013f),
                new(.16f, .016f), new(.341f, -.071f), new(.564f, .054f), new(.767f, -.024f),
                new(.924f, .201f), new(1.055f, .206f)]),
            Oval(Paint("#3ec7b6", .024f, Ink), -.008f, 1.025f, .043f, .1f, .095f),
            Oval("#adffea", -.01f, 1.062f, .052f, .039f, .043f),
            Line("#e0ac50", -.012f, .032f, [new(.65f, -.096f), new(.699f, .072f)]),
            Line("#e0ac50", -.012f, .031f, [new(.72f, -.1f), new(.772f, .08f)])),
            .016f, colliders: PartCollider.Optional("staff", attack, Capsule2.Create(new(.1f, 0), new(1.04f, .03f), .095f)));
}

public static class OrcClips
{
    public static SkeletonClip2D Idle { get; } = Carry(HumanoidClips.ReadyIdle);
    public static SkeletonClip2D Walk { get; } = Carry(HumanoidClips.Walk);
    public static SkeletonClip2D HeavyWalk { get; } = Carry(HumanoidClips.HeavyWalk);
    public static SkeletonClip2D StaffIdle { get; } = Carry(HumanoidClips.ReadyIdle, staff: true);
    public static SkeletonClip2D StaffWalk { get; } = Carry(HumanoidClips.Walk, staff: true);
    public static SkeletonClip2D Cast { get; } = Carry(HumanoidClips.EnergyBlast, staff: true);

    private static SkeletonClip2D Carry(SkeletonClip2D source, bool staff = false)
    {
        var cast = source == HumanoidClips.EnergyBlast;
        var end = source.Duration;
        var angle = staff ? 1.33f : .89f;
        var grip = staff ? new Vector2f(.52f, .34f) : new Vector2f(.37f, .24f);
        return new((staff ? "orc-staff-" : "orc-") + source.Name, end, source.Loop)
        {
            Joints = source.Joints,
            Limbs = cast ? source.Limbs :
            [
                .. source.Limbs.Where(track => track.Limb != RightArm),
                new(RightArm, Target: Track.Of<Vector2f>(new(0, grip),
                    new(end / 2, grip + new Vector2f(.025f, .04f)), new(end, grip))),
            ],
            Mounts = [new(SwordHand, Track.Of<Vector3f>(new(0, new(0, 0, angle)),
                new(end * .7f, new(0, 0, cast ? 1.1f : angle + .045f)), new(end, new(0, 0, cast ? .28f : angle))))],
            Contacts = source.Contacts,
            Travel = source.Travel,
            Markers = source.Markers,
        };
    }
}
