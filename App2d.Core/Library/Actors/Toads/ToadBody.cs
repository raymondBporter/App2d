using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Toads.ToadSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Toads;

public readonly record struct ToadContacts(PartContact Trunk, PartContact Throat, PartContact Head, CollisionMask Thighs);

public static class ToadBody
{
    private const string Ink = "#202936", Moss = "#739947", Shade = "#406443", Lime = "#b7cf55", Belly = "#f6db86";
    private const float Line = .033f;

    public static ImmutableArray<Attachment> Build(ToadContacts contacts = default) =>
    [
        .. Legs(true, contacts.Thighs),
        Attachment.Shape("trunk", Back, SimplePolygon2D.Create([
            new(-1.24f, -.22f), new(-1.19f, .05f), new(-1.02f, .29f), new(-.71f, .53f), new(-.35f, .64f),
            new(.21f, .62f), new(.64f, .36f), new(.86f, -.23f), new(.57f, -.55f), new(-.12f, -.64f), new(-.94f, -.49f)]),
            Paint(Moss, Line, Ink), collision: contacts.Trunk.Mask, collisionGroup: contacts.Trunk.Group),
        Attachment.Shape("belly", Back, Ellipse2D.Create(new(.94f, .37f), new(.04f, -.29f)),
            Paint(Belly, Line, Ink), -.02f),
        Attachment.Shape("flank", Back, SimplePolygon2D.Create([
            new(-1.11f, -.25f), new(-1.06f, .1f), new(-.82f, .23f), new(-.48f, .16f), new(-.28f, .28f),
            new(.16f, .32f), new(.44f, .02f), new(.14f, -.14f), new(-.45f, -.28f)]), Paint(Shade), -.03f),
        Attachment.Shape("ridge", Back, SimplePolygon2D.Create([
            new(-1.12f, .11f), new(-.97f, .3f), new(-.7f, .49f), new(-.34f, .6f), new(.16f, .57f),
            new(-.32f, .5f), new(-.65f, .41f)]), Paint(Lime), -.04f),
        .. Warts(Back, -.06f, [(-.87f, .32f, .085f), (-.67f, .26f, .06f), (-.51f, .46f, .12f),
            (-.25f, .42f, .075f), (-.38f, .23f, .054f), (-.14f, .17f, .09f)]),

        // The second eye peeks over the snout.
        Spot("far-brow", Face, .62f, .46f, .21f, .235f, Shade, .06f, Line),
        Spot("far-eye", Face, .68f, .46f, .13f, .155f, "#e69937", .05f, .025f),
        Spot("far-pupil", Face, .734f, .49f, .073f, .044f, Ink, .04f),
        Attachment.Shape("mouth", Chin, SimplePolygon2D.Create([
            new(.05f, .21f), new(.74f, .215f), new(1.08f, .28f), new(1.11f, .03f), new(.3f, -.04f)]),
            Paint("#843e42", .02f, Ink), -.07f),
        Attachment.Shape("throat", Chin, SimplePolygon2D.Create([
            new(-.26f, -.04f), new(.63f, .05f), new(1.17f, .08f), new(1.13f, -.08f), new(.98f, -.26f),
            new(.7f, -.43f), new(.38f, -.47f), new(.07f, -.38f)]), Paint(Belly, Line, Ink), -.08f,
            collision: contacts.Throat.Mask, collisionGroup: contacts.Throat.Group),
        Attachment.Shape("lower-lip", Chin, SimplePolygon2D.Create([
            new(.05f, .015f), new(1.15f, .079f), new(1.075f, -.069f), new(.72f, -.09f), new(.32f, -.14f)]),
            Paint("#c38d52"), -.09f),
        Attachment.Shape("head", Face, SimplePolygon2D.Create([
            new(-.47f, .07f), new(-.36f, .42f), new(-.12f, .59f), new(.25f, .62f), new(.6f, .46f),
            new(.9f, .31f), new(1.01f, .16f), new(.98f, .02f), new(.7f, .016f), new(.2f, -.085f),
            new(-.13f, -.052f), new(-.36f, -.16f)]), Paint(Moss, Line, Ink), -.1f,
            collision: contacts.Head.Mask, collisionGroup: contacts.Head.Group),
        Attachment.Shape("lip", Face, SimplePolygon2D.Create([
            new(-.3f, -.085f), new(-.14f, .058f), new(.26f, .034f), new(.75f, .12f), new(.97f, .134f),
            new(.96f, .045f), new(.69f, .04f), new(.2f, -.057f), new(-.13f, -.027f)]), Paint(Lime), -.11f),
        Spot("ear", Face, -.14f, .26f, .166f, .163f, Shade, -.12f, .021f),
        Spot("ear-drum", Face, -.12f, .27f, .096f, .098f, Moss, -.13f),
        Spot("nostril", Face, .815f, .23f, .057f, .037f, Ink, -.13f),
        Spot("freckle", Face, .57f, .15f, .04f, .031f, Shade, -.13f),
        Spot("freckle-small", Face, .68f, .18f, .026f, .023f, Shade, -.13f),
        Spot("brow", Face, .25f, .53f, .318f, .333f, Moss, -.14f, Line),
        Spot("orbit", Face, .286f, .51f, .256f, .252f, Ink, -.15f),
        Spot("eye", Face, .3f, .519f, .207f, .203f, "#ed9634", -.16f),
        Spot("iris", Face, .31f, .48f, .185f, .153f, "#ffcf4d", -.17f),
        Spot("pupil", Face, .355f, .502f, .147f, .075f, Ink, -.18f),
        Spot("glint", Face, .285f, .578f, .05f, .051f, "#fffbe3", -.19f),
        Spot("spark", Face, .419f, .455f, .022f, .021f, "#fffbe3", -.19f),
        .. Legs(false, contacts.Thighs),
    ];

    private static IEnumerable<Attachment> Legs(bool far, CollisionMask thighs)
    {
        var (thigh, calf, foot, arm, forearm, palm) = far
            ? (FarThigh, FarCalf, FarFoot, FarArm, FarForearm, FarPalm)
            : (Thigh, Calf, Foot, Arm, Forearm, Palm);
        var side = far ? "far" : "near";
        var layer = far ? .24f : -.22f;
        var skin = far ? Shade : Moss;
        var toes = far ? "#739345" : Lime;
        yield return Spot(side + "-calf", calf, 0, .405f, .187f, .51f, Shade, layer, Line);
        yield return Attachment.Shape(side + "-thigh", thigh, Ellipse2D.Create(new(.32f, .591f), new(0, .28f)),
            Paint(skin, Line, Ink), layer - .02f, collision: thighs);
        if (!far)
        {
            foreach (var wart in Warts(thigh, layer - .03f, [(-.11f, .08f, .11f), (-.15f, .33f, .068f), (.06f, .23f, .087f), (-.01f, .52f, .054f)]))
                yield return wart;
        }
        yield return Spot(side + "-arm", arm, 0, .18f, .161f, .35f, skin, layer, Line);
        yield return Spot(side + "-forearm", forearm, 0, .26f, .132f, .367f, skin, layer - .02f, Line);
        yield return Spot(side + "-elbow", forearm, 0, .025f, .092f, .093f, skin, layer - .04f);
        yield return Attachment.Shape(side + "-foot", foot, SimplePolygon2D.Create([
            new(-.14f, .03f), new(-.07f, .14f), new(.42f, .055f), new(.63f, .05f), new(.76f, -.073f),
            new(-.04f, -.073f)]), Paint(skin, Line, Ink), layer - .05f);
        yield return Attachment.Shape(side + "-hand", palm, SimplePolygon2D.Create([
            new(-.113f, .02f), new(-.067f, .13f), new(.18f, .081f), new(.36f, -.053f), new(-.07f, -.064f)]),
            Paint(skin, Line, Ink), layer - .05f);
        yield return Spot(side + "-wrist", palm, 0, .04f, .076f, .074f, skin, layer - .06f);
        for (var i = 0; i < 3; i++)
        {
            yield return Spot($"{side}-toe-{i}", foot, .48f + .13f * i, -.025f, .088f, .056f, toes, layer - .06f - .01f * i, .02f);
            yield return Spot($"{side}-finger-{i}", palm, .106f + .13f * i, -.016f, .084f, .059f, toes, layer - .06f - .01f * i, .02f);
        }
    }

    private static IEnumerable<Attachment> Warts(MountId mount, float z, (float X, float Y, float Size)[] spots)
    {
        foreach (var (index, (x, y, size)) in spots.Index())
        {
            yield return Spot($"{mount}-wart-{index}", mount, x, y, size, size * .78f, Shade, z);
            yield return Spot($"{mount}-wart-cap-{index}", mount, x, y + size * .32f, size * .65f, size * .39f, Lime, z - .01f);
        }
    }

    private static Attachment Spot(string name, MountId mount, float x, float y, float rx, float ry, string color, float z, float outline = 0) =>
        Attachment.Shape(name, mount, Ellipse2D.Create(new(rx, ry), new(x, y)), Paint(color, outline, Ink), z);
}
