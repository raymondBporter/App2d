using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;

namespace App2d.Core.Library.Actors.Flyers;

public static class Songbird
{
    private const JointId Body = (JointId)0, Wing = (JointId)1;
    private const MountId Breast = (MountId)0, Feathers = (MountId)1;
    public static Skeleton2D Skeleton { get; } = new(
        new("body", Skeleton2D.NoParent, new(new(0, .19f))),
        new("wing", Body, new(new(.04f, .04f))))
    {
        Mounts = [Mount2D.On("breast", Body), Mount2D.On("wing", Wing)]
    };

    public static ImmutableArray<Attachment> Build(CollisionMask hurt, CollisionMask attack) =>
    [
        Attachment.Graphic("feet", Breast, Line("#df9137", .02f, .036f, new(-.1f, -.18f), new(-.06f, -.07f), new(.04f, -.18f), new(.11f, -.18f))),
        Attachment.Graphic("tail", Breast, Polygon("#203e64", .01f, new(-.09f, .05f), new(-.41f, .15f), new(-.33f, 0), new(-.07f, -.06f))),
        Attachment.Shape("body", Breast, Ellipse2D.Create(new(.22f, .15f)), Paint("#ec8c43", .021f), collision: hurt),
        Attachment.Shape("head", Breast, Ellipse2D.Create(new(.142f, .14f), new(.14f, .12f)), Paint("#458ab0", .019f), -.02f, collision: hurt),
        Attachment.Shape("beak", Breast, SimplePolygon2D.Create([new(.25f, .16f), new(.4f, .1f), new(.24f, .06f)]), Paint("#ffc449", .014f), -.03f, collision: attack),
        Attachment.Graphic("eye", Breast, Oval(Ink, -.03f, .19f, .15f, .038f, .04f)),
        Attachment.Graphic("glint", Breast, Oval("#fffdf3", -.04f, .2f, .16f, .013f, .013f)),
        Attachment.Graphic("wing", Feathers, Polygon(Paint("#305889", .018f), -.05f,
            new(.04f, .04f), new(-.12f, .09f), new(-.33f, .02f), new(-.19f, -.076f), new(-.03f, -.1f))),
        Attachment.Graphic("stripe", Feathers, Oval("#8ccbd4", -.06f, -.105f, .014f, .084f, .028f)),
    ];

    public static SkeletonClip2D Perch { get; } = new("perch", .8f, loop: true)
    {
        Joints = [new(Body, Turn: Track.Angle(new(0, 0), new(.25f, -.12f), new(.42f, 0), new(.8f, 0)))],
    };
    public static SkeletonClip2D Flit { get; } = new("flit", .18f, loop: true)
    {
        Joints = [new(Wing, Turn: Track.Angle(new(0, -1.3f), new(.09f, .84f), new(.18f, -1.3f)))],
    };
    public static SkeletonClip2D Peck { get; } = new("peck", .42f)
    {
        Joints = [new(Body, Turn: Track.Angle(new(0, 0), new(.1f, .25f), new(.2f, -.44f), new(.42f, 0)))],
    };
    public static SkeletonClip2D Fall { get; } = new("fall", .32f)
    {
        Joints = [new(Body, Turn: Track.Angle(new(0, 0), new(.32f, 2.8f)))],
    };
}
