using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Quadrupeds.QuadrupedSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Quadrupeds;

public static partial class QuadrupedBodies
{
    internal const string RatFur = "#776959", RatShade = "#463e39";
    private const string Skin = "#b27265", Cream = "#c5af82", RatInk = "#271f23";

    /// <summary>The wolf's paw and jaw rig with a high, ragged back and a hollow flank.</summary>
    public static ImmutableArray<Attachment> Rat(QuadrupedContacts contacts = default)
    {
        return Scaled(WolfScale,
        [
            .. Legs(Skin, RatShade, LegStyle.LightPaw, contacts),
            RatTail(TailToTailUp),
            Attachment.Shape("body", BodyArt, SimplePolygon2D.Create([
                new(-1.04f, -.08f), new(-.89f, .21f), new(-.55f, .45f), new(-.61f, .53f),
                new(-.25f, .49f), new(.04f, .42f), new(-.04f, .57f), new(.35f, .43f),
                new(.27f, .55f), new(.73f, .34f), new(.98f, .09f), new(.86f, -.41f),
                new(.54f, -.52f), new(.12f, -.31f), new(-.28f, -.24f), new(-.67f, -.49f), new(-.95f, -.33f)]),
                Paint(RatFur, .042f, RatInk), collision: contacts.Torso),
            Attachment.Shape("belly", BodyArt, SimplePolygon2D.Create([
                new(-.32f, -.18f), new(.09f, -.16f), new(.45f, -.28f), new(.79f, -.18f),
                new(.76f, -.4f), new(.55f, -.49f), new(.1f, -.28f)]), Paint(Cream), -.03f),
            Attachment.Shape("haunch", BodyArt, SimplePolygon2D.Create([
                new(-.98f, -.11f), new(-.78f, .19f), new(-.49f, .23f), new(-.28f, -.02f),
                new(-.38f, -.47f), new(-.58f, -.62f), new(-.84f, -.49f)]), Paint(RatShade), -.14f),
            Attachment.Shape("bare-patch", BodyArt, SimplePolygon2D.Create([
                new(-.85f, -.12f), new(-.73f, .07f), new(-.66f, .01f), new(-.53f, .04f),
                new(-.48f, -.16f), new(-.62f, -.3f), new(-.7f, -.19f)]), Paint("#995e50"), -.15f),
            Attachment.Shape("scab", BodyArt, Ellipse2D.Create(new(.071f, .056f), new(-.61f, -.12f)), Paint("#642f2b"), -.16f),
            Attachment.Shape("scab-small", BodyArt, Ellipse2D.Create(new(.04f, .036f), new(-.74f, -.06f)), Paint("#642f2b"), -.16f),
            Rib(0, 0), Rib(1, .17f), Rib(2, .34f),
            Attachment.Shape("jaw", JawArt, SimplePolygon2D.Create([
                new(-.21f, -.09f), new(.59f, -.34f), new(.5f, -.45f), new(.02f, -.51f), new(-.2f, -.39f)]),
                Paint(Cream, .035f, RatInk), -.16f, collision: contacts.Jaw.Mask, collisionGroup: contacts.Jaw.Group),
            .. RatHead(HeadArt, contacts.Head),
        ]);

        static Attachment Rib(int index, float x) =>
            Attachment.Shape($"rib-{index}", BodyArt, SimplePolygon2D.Create([
                new(x - .21f, .27f), new(x - .08f, .13f), new(x - .06f, -.1f), new(x - .14f, .08f)]),
                Paint(RatShade), -.07f);
    }

    internal static Attachment RatTail(MountId mount) =>
        Attachment.Shape("tail", mount, SimplePolygon2D.Create([
            new(.08f, .06f), new(-.34f, -.1f), new(-.67f, -.52f), new(-1.03f, -.67f),
            new(-1.47f, -.63f), new(-1.78f, -.38f), new(-1.56f, -.7f), new(-1.05f, -.79f),
            new(-.58f, -.65f), new(-.25f, -.28f), new(.08f, -.12f)]), Paint(Skin, .032f, RatInk), .25f);

    internal static ImmutableArray<Attachment> RatHead(MountId mount, PartContact head) =>
    [
        Attachment.Shape("far-ear", mount, Ellipse2D.Create(new(.14f, .17f), new(-.08f, .17f)), Paint(RatShade, .03f, RatInk), -.15f),
        Attachment.Shape("head", mount, SimplePolygon2D.Create([
            new(-.62f, -.24f), new(-.42f, .12f), new(-.06f, .21f), new(.24f, .08f), new(.42f, -.13f),
            new(.85f, -.3f), new(.81f, -.45f), new(.56f, -.49f), new(.18f, -.44f), new(-.23f, -.55f),
            new(-.18f, -.43f), new(-.52f, -.49f), new(-.4f, -.35f)]), Paint(RatFur, .04f, RatInk), -.18f, collision: head.Mask),
        Attachment.Shape("ear", mount, SimplePolygon2D.Create([
            new(-.42f, -.02f), new(-.58f, .18f), new(-.52f, .31f), new(-.39f, .21f),
            new(-.4f, .37f), new(-.22f, .34f), new(-.11f, .21f), new(-.18f, -.01f)]), Paint(RatShade, .036f, RatInk), -.19f),
        Attachment.Shape("inner-ear", mount, SimplePolygon2D.Create([
            new(-.36f, .025f), new(-.48f, .17f), new(-.31f, .115f), new(-.32f, .27f),
            new(-.2f, .18f), new(-.23f, .04f)]), Paint(Skin), -.2f),
        Attachment.Shape("snout", mount, SimplePolygon2D.Create([
            new(.12f, -.29f), new(.46f, -.23f), new(.81f, -.36f), new(.77f, -.43f),
            new(.56f, -.46f), new(.23f, -.407f), new(-.06f, -.45f)]), Paint(Cream), -.19f),
        Attachment.Shape("incisor", mount, SimplePolygon2D.Create([
            new(.53f, -.45f), new(.68f, -.45f), new(.63f, -.65f), new(.5f, -.62f)]), Paint("#f5db94", .025f, RatInk), -.2f),
        Attachment.Shape("nose", mount, Ellipse2D.Create(new(.094f, .078f), new(.82f, -.32f)), Paint(RatInk), -.22f),
        Attachment.Shape("eye", mount, Ellipse2D.Create(new(.122f, .083f), new(.16f, -.114f)), Paint(RatInk), -.2f),
        Attachment.Shape("iris", mount, Ellipse2D.Create(new(.058f, .047f), new(.196f, -.12f)), Paint("#ff582d"), -.21f),
        Attachment.Shape("brow", mount, SimplePolygon2D.Create([
            new(-.12f, .1f), new(.3f, -.06f), new(.27f, -.13f), new(.03f, -.034f)]), Paint(RatInk), -.22f),
        Attachment.Shape("upper-whisker", mount, SimplePolygon2D.Create([
            new(.58f, -.29f), new(-.09f, -.19f), new(.56f, -.32f)]), Paint(RatInk), -.23f),
        Attachment.Shape("lower-whisker", mount, SimplePolygon2D.Create([
            new(.57f, -.33f), new(-.08f, -.4f), new(.55f, -.36f)]), Paint(RatInk), -.23f),
    ];
}
