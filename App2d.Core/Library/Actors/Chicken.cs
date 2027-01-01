using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;

namespace App2d.Core.Library.Actors;

public static class Chicken
{
    private const JointId Body = (JointId)0, Head = (JointId)1, Leg = (JointId)2, Other = (JointId)3;
    private const MountId Chest = (MountId)0, Face = (MountId)1;
    public static Skeleton2D Skeleton { get; } = new(
        new("body", Skeleton2D.NoParent, new(new(0, .325f))),
        new("head", Body, new(new(.21f, .23f))),
        new("leg", Body, new(new(-.07f, -.12f))),
        new("other", Body, new(new(.07f, -.12f))))
    {
        Mounts = [Mount2D.On("chest", Body), Mount2D.On("face", Head),
            Mount2D.On("leg", Leg), Mount2D.On("other", Other)],
    };

    private static Attachment Foot(JointId joint, string color) => Attachment.Graphic(joint == Leg ? "foot" : "far-foot", (MountId)joint,
        Line(color, .06f, .022f, new(0, 0), new(0, -.185f), new(.092f, -.185f)));

    public static ImmutableArray<Attachment> Build(CollisionMask hurt, CollisionMask attack) =>
    [
        Foot(Leg, "#ed932e"), Foot(Other, "#a0532b"),
        Attachment.Graphic("tail", Chest, Polygon(Paint("#925239", .018f), .04f,
            new(-.16f, -.08f), new(-.41f, .05f), new(-.51f, .23f), new(-.37f, .18f), new(-.4f, .32f),
            new(-.27f, .24f), new(-.21f, .29f), new(-.09f, .08f))),
        Attachment.Shape("body", Chest, Ellipse2D.Create(new(.31f, .215f)), Paint("#fff4d9", .02f), collision: hurt),
        Attachment.Graphic("wing", Chest, Oval(Paint("#edbb76", .014f), -.02f, -.076f, .01f, .18f, .119f)),
        Attachment.Graphic("neck", Face, Oval("#fff4d9", -.01f, -.053f, -.102f, .145f, .197f)),
        Attachment.Graphic("comb", Face, Polygon(Paint("#de3a32", .012f), -.02f,
            new(-.12f, .06f), new(-.17f, .195f), new(-.06f, .15f), new(-.022f, .25f),
            new(.042f, .16f), new(.124f, .205f), new(.11f, .06f))),
        Attachment.Graphic("wattle", Face, Oval("#c42a29", -.04f, .113f, -.114f, .05f, .083f)),
        Attachment.Shape("head", Face, Ellipse2D.Create(new(.152f, .144f)), Paint("#fff4d9", .015f), -.05f, collision: hurt),
        Attachment.Shape("beak", Face, SimplePolygon2D.Create([new(.117f, .024f), new(.28f, -.04f), new(.12f, -.073f)]),
            Paint("#f3a323", .014f), -.06f, collision: attack),
        Attachment.Graphic("eye", Face, Oval(Ink, -.07f, .056f, .018f, .034f, .038f)),
    ];

    public static SkeletonClip2D Idle { get; } = new("chicken-look", 1.1f, loop: true)
    {
        Joints = [new(Head, Turn: Track.Angle(new(0, 0), new(.55f, -.19f), new(.71f, .13f), new(1.1f, 0)))],
    };
    public static SkeletonClip2D Walk { get; } = new("chicken-step", .45f, loop: true)
    {
        Joints = [new(Leg, Turn: Track.Angle(new(0, .49f), new(.225f, -.49f), new(.45f, .49f))),
            new(Other, Turn: Track.Angle(new(0, -.49f), new(.225f, .49f), new(.45f, -.49f))),
            new(Head, Move: Track.Of<Vector2f>(new(0, default), new(.225f, new(.08f, -.04f)), new(.45f, default)))],
    };
    public static SkeletonClip2D Death { get; } = new("chicken-fall", .38f)
    {
        Joints = [new(Body, Turn: Track.Angle(new(0, 0), new(.38f, -1.45f)))],
    };
    public static SkeletonClip2D Peck { get; } = new("chicken-peck", .5f)
    {
        Joints = [new(Head, Move: Track.Of<Vector2f>(new(0, default), new(.21f, new(.15f, -.12f)), new(.5f, default)),
            Turn: Track.Angle(new(0, 0), new(.21f, -.48f), new(.5f, 0)))],
    };
}
