using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;

namespace App2d.Core.Library.Actors;

public static class Walrus
{
    private const JointId Body = (JointId)0, Head = (JointId)1, Flipper = (JointId)2;
    private const MountId Torso = (MountId)0, Face = (MountId)1, Fin = (MountId)2;
    public static Skeleton2D Skeleton { get; } = new(
        new("body", Skeleton2D.NoParent, new(new(0, .48f))),
        new("head", Body, new(new(.63f, .37f))),
        new("flipper", Body, new(new(.27f, -.12f))))
    {
        Mounts = [Mount2D.On("torso", Body), Mount2D.On("face", Head), Mount2D.On("fin", Flipper)],
    };

    private static Attachment Tusk(string name, float x, float layer, CollisionMask attack) =>
        Attachment.Shape(name, Face, SimplePolygon2D.Create([new(x, -.08f), new(x + .122f, -.09f),
            new(x + .16f, -.39f), new(x + .135f, -.66f), new(x + .049f, -.4f)]),
            Paint("#ffefd0", .019f), layer, collision: attack, collisionGroup: "tusks");

    public static ImmutableArray<Attachment> Build(CollisionMask hurt, CollisionMask attack) =>
    [
        Attachment.Graphic("tail", Torso, Polygon(Paint("#714338", .026f), .02f, new(-.58f, -.1f),
            new(-1.27f, -.04f), new(-1.16f, -.23f), new(-1.34f, -.35f), new(-.96f, -.45f), new(-.62f, -.35f))),
        Attachment.Shape("body", Torso, Ellipse2D.Create(new(.96f, .49f)), Paint("#a0644e", .03f), collision: hurt),
        Attachment.Graphic("neck", Torso, Oval("#a0644e", -.02f, .46f, .12f, .43f, .5f)),
        Attachment.Graphic("flipper", Fin, Polygon(Paint("#784438", .023f), -.05f,
            new(0, .11f), new(.21f, 0), new(.37f, -.23f), new(.37f, -.35f), new(-.12f, -.34f), new(-.23f, -.23f))),
        Attachment.Shape("head", Face, Ellipse2D.Create(new(.407f, .416f)), Paint("#b8785d", .023f), -.08f, collision: hurt | attack, collisionGroup: "tusks"),
        Tusk("far-tusk", .42f, -.09f, attack), Tusk("near-tusk", .105f, -.1f, attack),
        Attachment.Graphic("muzzle", Face, Oval("#edc89c", -.11f, .292f, -.09f, .31f, .16f)),
        Attachment.Graphic("nose", Face, Oval("#422e30", -.12f, .415f, .025f, .13f, .078f)),
        Attachment.Graphic("eye", Face, Oval(Ink, -.12f, .11f, .13f, .045f, .054f)),
        Attachment.Graphic("whiskers", Face, Line("#a97961", -.13f, .013f,
            new(.01f, -.24f), new(.11f, -.05f), new(.09f, -.25f), new(.19f, -.07f), new(.17f, -.27f),
            new(.26f, -.07f), new(.28f, -.25f), new(.33f, -.09f), new(.38f, -.25f))),
    ];

    public static SkeletonClip2D Idle { get; } = new("walrus-breathe", 2, loop: true)
    {
        Joints = [new(Head, Turn: Track.Angle(new(0, 0), new(1, .12f), new(2, 0)))],
    };
    public static SkeletonClip2D Walk { get; } = new("walrus-shuffle", .86f, loop: true)
    {
        Joints = [new(Flipper, Turn: Track.Angle(new(0, -.42f), new(.43f, .38f), new(.86f, -.42f))),
            new(Body, Move: Track.Of<Vector2f>(new(0, default), new(.43f, new(.08f, .07f)), new(.86f, default)))],
    };
    public static SkeletonClip2D Jab { get; } = new("walrus-jab", .88f)
    {
        Joints = [new(Head, Move: Track.Of<Vector2f>(new(0, default), new(.23f, new(-.11f, -.08f)),
            new(.45f, new(.21f, .13f)), new(.88f, default)), Turn: Track.Angle(new(0, 0), new(.45f, .47f), new(.88f, 0)))],
    };
    public static SkeletonClip2D Death { get; } = new("walrus-collapse", .6f)
    {
        Joints = [new(Head, Move: Track.Of<Vector2f>(new(0, default), new(.6f, new(0, -.42f))))],
    };
}
