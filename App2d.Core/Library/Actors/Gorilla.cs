using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;

namespace App2d.Core.Library.Actors;

/// <summary>A knuckle walker. The shoulders rise over planted feet before both arms swing forward.</summary>
public static class Gorilla
{
    private const JointId Hips = (JointId)0, Chest = (JointId)1, Head = (JointId)2,
        BackLeg = (JointId)3, Leg = (JointId)4, BackArm = (JointId)5, BackElbow = (JointId)6,
        BackHand = (JointId)7, Arm = (JointId)8, Elbow = (JointId)9, Hand = (JointId)10;
    public static Skeleton2D Skeleton { get; } = new(
        new("hips", Skeleton2D.NoParent, new(new(-.38f, .65f))),
        new("chest", Hips, new(new(.55f, .55f))),
        new("head", Chest, new(new(.46f, .24f))),
        new("back-leg", Hips, new(new(.18f, 0))) { Layer = .24f },
        new("leg", Hips, new(new(-.14f, 0))) { Layer = -.08f },
        new("back-arm", Chest, new(new(.27f, .02f))) { Layer = .34f },
        new("back-elbow", BackArm, new(new(.06f, -.53f))),
        new("back-hand", BackElbow, new(new(.16f, -.52f))),
        new("arm", Chest, new(new(-.18f, 0))) { Layer = -.24f },
        new("elbow", Arm, new(new(.06f, -.53f))),
        new("hand", Elbow, new(new(.16f, -.52f))))
    {
        Mounts = [Mount2D.On("hips", Hips), Mount2D.On("chest", Chest), Mount2D.On("head", Head),
            Mount2D.On("back-leg", BackLeg), Mount2D.On("leg", Leg), Mount2D.On("back-arm", BackArm),
            Mount2D.On("back-elbow", BackElbow), Mount2D.On("back-hand", BackHand),
            Mount2D.On("arm", Arm), Mount2D.On("elbow", Elbow), Mount2D.On("hand", Hand)]
    };

    private const string Fur = "#353744", Deep = "#202130", Skin = "#646470", Silver = "#9098a6", Edge = "#151522";

    public static ImmutableArray<Attachment> Build(CollisionMask hurt, CollisionMask attack)
    {
        var parts = new List<Attachment>();
        void OvalPart(string name, JointId bone, string color, float x, float y, float rx, float ry,
            float layer, float border = 0, CollisionMask mask = default, string? group = null) =>
            parts.Add(Attachment.Shape(name, (MountId)bone, Ellipse2D.Create(new(rx, ry), new(x, y)),
                Paint(color, border, Edge), layer, collision: mask, collisionGroup: group));
        void Limb(string prefix, JointId leg, JointId arm, JointId elbow, JointId hand, string fur)
        {
            OvalPart(prefix + "thigh", leg, fur, 0, -.09f, .295f, .39f, 0, .025f, hurt);
            OvalPart(prefix + "shin", leg, fur, -.06f, -.38f, .17f, .26f, .01f, .025f);
            OvalPart(prefix + "foot", leg, Skin, .02f, -.56f, .23f, .095f, -.01f, .02f);
            OvalPart(prefix + "shoulder", arm, fur, 0, 0, .36f, .37f, 0, .026f, hurt);
            OvalPart(prefix + "bicep", arm, fur, .03f, -.29f, .248f, .34f, .01f, .025f, hurt);
            OvalPart(prefix + "forearm", elbow, fur, .08f, -.21f, .245f, .36f, -.02f, .022f, hurt);
            OvalPart(prefix + "fist", hand, Skin, 0, 0, .235f, .16f, -.05f, .024f, hurt | attack, "fists");
            for (int i = 0; i < 3; i++)
                OvalPart($"{prefix}knuckle-{i}", hand, "#484954", -.09f + i * .105f, -.05f, .048f, .083f, -.06f);
        }
        Limb("far-", BackLeg, BackArm, BackElbow, BackHand, Deep);
        Limb("near-", Leg, Arm, Elbow, Hand, Fur);
        OvalPart("haunch", Hips, Fur, 0, .11f, .41f, .44f, .08f, .028f, hurt);
        OvalPart("spine", Chest, Silver, -.31f, -.14f, .57f, .56f, .05f, .027f, hurt);
        OvalPart("body", Chest, Fur, .03f, -.09f, .57f, .64f, 0, .03f, hurt);
        OvalPart("breast", Chest, Skin, .25f, -.18f, .32f, .415f, -.02f);
        OvalPart("pec", Chest, "#737480", .23f, -.035f, .345f, .19f, -.03f);
        OvalPart("mantle", Arm, "#535666", -.06f, .09f, .245f, .17f, -.015f);
        OvalPart("head", Head, Deep, -.06f, .03f, .405f, .44f, -.12f, .027f, hurt);
        OvalPart("ear", Head, Skin, -.31f, .02f, .087f, .119f, -.14f, .014f);
        OvalPart("face", Head, Skin, .075f, -.045f, .27f, .315f, -.14f);
        OvalPart("jaw", Head, Skin, .185f, -.194f, .245f, .19f, -.15f, .015f);
        OvalPart("nose", Head, Edge, .26f, -.086f, .145f, .1f, -.16f);
        OvalPart("nostril", Head, "#080911", .265f, -.086f, .041f, .034f, -.17f);
        OvalPart("lip", Head, Edge, .22f, -.245f, .176f, .018f, -.17f);
        OvalPart("socket", Head, Edge, .105f, .061f, .118f, .085f, -.17f);
        OvalPart("eye", Head, "#ffbf59", .135f, .052f, .063f, .042f, -.18f);
        OvalPart("pupil", Head, Edge, .155f, .055f, .026f, .035f, -.19f);
        parts.Add(Attachment.Graphic("brow", (MountId)Head, Polygon(Fur, -.2f,
            new(-.14f, .23f), new(.24f, .16f), new(.29f, .04f), new(-.05f, .11f))));
        return [.. parts];
    }

    public static SkeletonClip2D Idle { get; } = new("gorilla-breathe", 1.7f, loop: true)
    {
        Joints = [new(Chest, Move: Track.Of<Vector2f>(new(0, default), new(.85f, new(0, .034f)), new(1.7f, default))),
            new(Head, Turn: Track.Angle(new(0, 0), new(.85f, -.095f), new(1.7f, 0)))],
    };

    private static Track<Vector2f> Step(float sign) => Track.Of<Vector2f>(
        new(0, new(-sign * .18f, 0)), new(.25f, new(0, sign > 0 ? .12f : 0)),
        new(.5f, new(sign * .18f, 0)), new(.75f, new(0, sign < 0 ? .12f : 0)), new(1, new(-sign * .18f, 0)));

    public static SkeletonClip2D Walk { get; } = new("knuckle-walk", 1, loop: true)
    {
        Joints = [new(Leg, Move: Step(1)), new(BackLeg, Move: Step(-1)),
            new(Arm, Move: Step(-1)), new(BackArm, Move: Step(1)),
            new(Chest, Turn: Track.Angle(new(0, -.05f), new(.5f, .05f), new(1, -.05f)))],
    };

    public static SkeletonClip2D Slam { get; } = new("gorilla-slam", 1.38f)
    {
        Joints =
        [
            new(Chest, Move: Track.Of<Vector2f>(new(0, default), new(.16f, new(-.04f, -.12f)),
                new(.52f, new(-.39f, .46f)), new(.69f, new(-.38f, .46f)), new(.9f, new(.22f, -.12f)),
                new(1.06f, new(.12f, -.04f)), new(1.38f, default)),
                Turn: Track.Angle(new(0, 0), new(.55f, .52f), new(.69f, .52f), new(.92f, -.15f), new(1.06f, 0), new(1.38f, 0))),
            new(Head, Turn: Track.Angle(new(0, 0), new(.55f, -.41f), new(.7f, -.41f), new(.95f, -.18f), new(1.38f, 0))),
            new(Arm, Turn: Swing(.3f)), new(BackArm, Turn: Swing(-.18f)),
            new(Elbow, Turn: Bend), new(BackElbow, Turn: Bend),
        ],
        Markers = [new("strike", .77f), new("recover", 1.02f)],
    };

    private static Track<float> Swing(float spread) => Track.Angle(new(0, 0), new(.16f, -.28f),
        new(.54f, 1.76f + spread), new(.69f, 1.84f + spread), new(.89f, .77f), new(1.02f, -.05f), new(1.38f, 0));
    private static Track<float> Bend => Track.Angle(new(0, 0), new(.43f, .84f), new(.68f, .68f), new(.87f, .06f), new(1.38f, 0));

    public static SkeletonClip2D Hit { get; } = new("gorilla-flinch", .32f)
    {
        Joints = [new(Chest, Turn: Track.Angle(new(0, 0), new(.1f, .22f), new(.32f, 0)))],
    };
    public static SkeletonClip2D Death { get; } = new("gorilla-fall", .65f)
    {
        Joints = [new(Chest, Move: Track.Of<Vector2f>(new(0, default), new(.65f, new(.14f, -.64f))),
            Turn: Track.Angle(new(0, 0), new(.65f, -.72f))),
            new(Arm, Turn: Track.Angle(new(0, 0), new(.65f, 1.54f))),
            new(BackArm, Turn: Track.Angle(new(0, 0), new(.65f, 1.54f)))],
    };
}
