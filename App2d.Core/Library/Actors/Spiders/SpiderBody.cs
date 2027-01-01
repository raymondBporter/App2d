using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Spiders.SpiderSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Spiders;

public readonly record struct SpiderContacts(PartContact Body, PartContact Bite);

public static class SpiderBody
{
    private const float Line = .03f;

    public static ImmutableArray<Attachment> Build(
        SpiderContacts contacts = default,
        string shell = "#342d3d",
        string shadow = "#1f1a27",
        string highlight = "#5a4f69",
        string mark = "#c43b3b",
        string eye = "#ff4a2b",
        string venom = "#84df3c",
        string ink = "#131018") =>
    [
        .. Legs(far: true, shadow, ink),

        // Far chelicera and curved venomous fang.
        .. Fang("far-fang", FarFangArt, contacts.Bite, shadow, venom, ink, .04f),

        // Bulbous spider abdomen with highlight ridge, shadow belly, spinnerets, and crimson back markings.
        Attachment.Shape("spinnerets", AbdomenArt, SimplePolygon2D.Create([
            new(-.94f, .05f), new(-1.07f, .12f), new(-1.03f, .02f), new(-1.09f, -.03f), new(-.92f, -.06f)]),
            Paint(shadow, .024f, ink), .04f),
        Attachment.Shape("abdomen", AbdomenArt, SimplePolygon2D.Create([
            new(.08f, -.05f), new(.01f, .18f), new(-.20f, .40f), new(-.50f, .48f), new(-.78f, .42f),
            new(-.96f, .24f), new(-.99f, .02f), new(-.88f, -.17f), new(-.60f, -.25f), new(-.25f, -.22f)]),
            Paint(shell, Line, ink), .02f, collision: contacts.Body.Mask, collisionGroup: contacts.Body.Group),
        Attachment.Shape("abdomen-shade", AbdomenArt, SimplePolygon2D.Create([
            new(-.04f, -.06f), new(-.28f, -.02f), new(-.62f, -.05f), new(-.91f, .04f),
            new(-.85f, -.15f), new(-.58f, -.22f), new(-.24f, -.19f)]),
            Paint(shadow), .01f),
        Attachment.Shape("abdomen-ridge", AbdomenArt, SimplePolygon2D.Create([
            new(-.05f, .16f), new(-.22f, .36f), new(-.50f, .44f), new(-.75f, .38f),
            new(-.52f, .34f), new(-.24f, .27f)]),
            Paint(highlight), 0f),
        Attachment.Shape("abdomen-mark-1", AbdomenArt, SimplePolygon2D.Create([
            new(-.24f, .24f), new(-.37f, .34f), new(-.43f, .22f), new(-.32f, .15f)]),
            Paint(mark), -.01f),
        Attachment.Shape("abdomen-mark-2", AbdomenArt, SimplePolygon2D.Create([
            new(-.46f, .25f), new(-.60f, .34f), new(-.66f, .21f), new(-.54f, .14f)]),
            Paint(mark), -.01f),
        Attachment.Shape("abdomen-mark-3", AbdomenArt, SimplePolygon2D.Create([
            new(-.68f, .20f), new(-.80f, .26f), new(-.83f, .14f), new(-.73f, .09f)]),
            Paint(mark), -.01f),

        // Armored cephalothorax, eye cluster, and near fang.
        Attachment.Shape("thorax", ThoraxArt, SimplePolygon2D.Create([
            new(-.28f, -.05f), new(-.22f, .16f), new(.00f, .25f), new(.27f, .23f), new(.46f, .12f),
            new(.49f, -.04f), new(.38f, -.15f), new(.12f, -.18f), new(-.17f, -.15f)]),
            Paint(shell, Line, ink), -.02f, collision: contacts.Body.Mask, collisionGroup: contacts.Body.Group),
        Attachment.Shape("thorax-shade", ThoraxArt, SimplePolygon2D.Create([
            new(-.22f, -.06f), new(.12f, -.04f), new(.45f, -.03f), new(.36f, -.13f), new(.12f, -.16f), new(-.15f, -.13f)]),
            Paint(shadow), -.03f),
        Attachment.Shape("thorax-ridge", ThoraxArt, SimplePolygon2D.Create([
            new(-.16f, .13f), new(.02f, .22f), new(.26f, .20f), new(.40f, .11f), new(.22f, .13f), new(.00f, .14f)]),
            Paint(highlight), -.03f),

        // Glowing arachnid eye cluster (two large forward eyes plus smaller side eyes).
        Spot("eye-front", ThoraxArt, .41f, .09f, .074f, .072f, eye, -.05f, .022f, ink),
        Spot("eye-front-glint", ThoraxArt, .43f, .11f, .024f, .023f, "#ffe8a3", -.06f, 0f, ink),
        Spot("eye-upper", ThoraxArt, .31f, .165f, .056f, .054f, eye, -.05f, .02f, ink),
        Spot("eye-upper-glint", ThoraxArt, .325f, .18f, .018f, .018f, "#ffe8a3", -.06f, 0f, ink),
        Spot("eye-side", ThoraxArt, .23f, .08f, .044f, .042f, eye, -.05f, .018f, ink),
        Spot("eye-far", ThoraxArt, .46f, .135f, .038f, .037f, eye, -.04f, .018f, ink),

        .. Fang("near-fang", NearFangArt, contacts.Bite, shell, venom, ink, -.07f),

        .. Legs(far: false, shell, ink, highlight),
    ];

    private static IEnumerable<Attachment> Fang(
        string name, MountId mount, PartContact bite, string baseColor, string venom, string ink, float layer)
    {
        yield return Attachment.Shape(name + "-base", mount, SimplePolygon2D.Create([
            new(-.06f, .08f), new(.11f, .09f), new(.17f, -.04f), new(.10f, -.15f), new(-.04f, -.11f)]),
            Paint(baseColor, .026f, ink), layer);
        yield return Attachment.Shape(name, mount, SimplePolygon2D.Create([
            new(.07f, -.06f), new(.17f, -.04f), new(.27f, -.15f), new(.24f, -.29f), new(.13f, -.23f), new(.08f, -.15f)]),
            Paint("#e8e1cc", .022f, ink), layer - .01f, collision: bite.Mask, collisionGroup: bite.Group);
        yield return Attachment.Shape(name + "-venom", mount, SimplePolygon2D.Create([
            new(.20f, -.17f), new(.26f, -.17f), new(.24f, -.28f), new(.17f, -.23f)]),
            Paint(venom), layer - .02f);
    }

    private static IEnumerable<Attachment> Legs(bool far, string color, string ink, string? highlight = null)
    {
        var prefix = far ? "far" : "near";
        var baseLayer = far ? .04f : -.04f;
        (MountId Upper, MountId Lower, float UpperLength, float LowerLength, float Thickness, int Index)[] legs = far
            ? [
                (FarLeg1Upper, FarLeg1Lower, .80f, 1.29f, .062f, 1),
                (FarLeg2Upper, FarLeg2Lower, .69f, 1.15f, .058f, 2),
                (FarLeg3Upper, FarLeg3Lower, .69f, 1.15f, .058f, 3),
                (FarLeg4Upper, FarLeg4Lower, .84f, 1.33f, .064f, 4),
            ]
            : [
                (NearLeg1Upper, NearLeg1Lower, .84f, 1.32f, .068f, 1),
                (NearLeg2Upper, NearLeg2Lower, .73f, 1.19f, .064f, 2),
                (NearLeg3Upper, NearLeg3Lower, .73f, 1.19f, .064f, 3),
                (NearLeg4Upper, NearLeg4Lower, .88f, 1.37f, .070f, 4),
            ];

        foreach (var (upper, lower, upperLen, lowerLen, thick, index) in legs)
        {
            var layer = baseLayer + (far ? .01f * index : -.01f * index);
            // Tapered femur (upper leg, +Y aims from root to knee).
            yield return Attachment.Shape($"{prefix}-leg-{index}-upper", upper, SimplePolygon2D.Create([
                new(-thick * .95f, -.03f), new(thick * .95f, -.03f),
                new(thick * .78f, upperLen + .03f), new(-thick * .78f, upperLen + .03f)]),
                Paint(color, .026f, ink), layer);
            if (highlight is not null)
            {
                yield return Attachment.Shape($"{prefix}-leg-{index}-upper-hi", upper, SimplePolygon2D.Create([
                    new(-thick * .55f, .08f), new(-thick * .10f, .08f),
                    new(-thick * .08f, upperLen - .08f), new(-thick * .45f, upperLen - .08f)]),
                    Paint(highlight), layer - .004f);
            }

            // Sharp knee cap joint.
            yield return Spot($"{prefix}-leg-{index}-knee", lower, 0f, 0f, thick * .95f, thick * .95f, color, layer - .005f, .024f, ink);

            // Long tapered tibia/tarsus down to a pointed spider claw (+Y aims from knee to foot).
            yield return Attachment.Shape($"{prefix}-leg-{index}-lower", lower, SimplePolygon2D.Create([
                new(-thick * .82f, 0f), new(thick * .82f, 0f),
                new(thick * .48f, lowerLen * .62f), new(.015f, lowerLen + .02f),
                new(-.015f, lowerLen + .02f), new(-thick * .48f, lowerLen * .62f)]),
                Paint(color, .026f, ink), layer - .002f);
        }
    }

    private static Attachment Spot(
        string name, MountId mount, float x, float y, float rx, float ry, string color, float z, float outline, string ink) =>
        Attachment.Shape(name, mount, Ellipse2D.Create(new(rx, ry), new(x, y)), Paint(color, outline, ink), z);
}
