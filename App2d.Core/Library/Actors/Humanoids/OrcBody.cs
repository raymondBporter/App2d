using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Humanoids;

public static class OrcBody
{
    private const string Ink = "#272021", Shade = "#586036", Bone = "#fff0bd", Gold = "#f8bc51";
    private const string Cloth = "#70365e", Trim = "#4acbba", Hair = "#3d2930", Grey = "#ddd3b5";

    /// <summary>Flesh follows the person rig's armor mounts, leaving the hands free for weapons.</summary>
    public static ImmutableArray<Attachment> Build(float torso, float width, float head, string skin,
        bool elder, PersonContacts contacts = default)
    {
        var flesh = Paint(skin, .024f, Ink);
        var chestWidth = MathF.Min(1.18f, width);
        var chest = SimplePolygon2D.Create([
            new(-.13f * width, 0), new(-.2f * chestWidth, .5f * torso), new(-.11f * width, .68f * torso),
            new(.12f * width, .68f * torso), new(.21f * chestWidth, .47f * torso), new(.14f * chestWidth, .27f * torso),
            new(.15f * width, 0)]);
        var headPose = Similarity2D.FromAxis(new(elder ? .15f : .065f, elder ? -.105f : -.06f), Vector2f.UnitX, scale: head);
        return
        [
            .. PersonBody.Build(torso, width, head, skin, contacts).Where(p => p.Name is not ("head" or "body" or "chest-head")),
            Attachment.Shape("body", BodyArt, chest, flesh, collision: contacts.Torso),
            Attachment.Shape("neck", NeckArt, Capsule2.Create(default, new(.045f, .32f * torso), .115f * width), flesh, .035f),
            .. Limbs("left", LeftUpperArmArt, LeftForearmArt, LeftThighArt, LeftShinArt, skin),
            .. Limbs("right", RightUpperArmArt, RightForearmArt, RightThighArt, RightShinArt, Shade),
            Attachment.Graphic("head", HeadArt, Face(skin, elder), -.28f,
                colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(.304f, .288f), new(.03f, 0))))
                .Transformed(headPose),
            Attachment.Graphic("loincloth", HipsArt, Wrap(elder), -.125f * width).Transformed(Similarity2D.FromScale(elder ? 1 : width)),
            elder ? Attachment.Graphic("mantle", NeckArt, Mantle(), -.14f)
                : Attachment.Graphic("baldric", BodyArt, Strap(), -.012f),
        ];

        IEnumerable<Attachment> Limbs(string side, MountId upper, MountId lower, MountId thigh, MountId shin, string color)
        {
            var muscle = Paint(color, .019f, Ink);
            var bulk = elder ? .69f : width;
            yield return Attachment.Shape($"{side}-biceps", upper, Ellipse2D.Create(new(.091f * bulk, .226f), new(0, .19f)), muscle);
            yield return Attachment.Shape($"{side}-elbow", upper, Ellipse2D.Create(new(.055f * bulk, .05f)), Paint(color), -.002f);
            yield return Attachment.Shape($"{side}-forearm", lower, SimplePolygon2D.Create([
                new(-.044f * bulk, .012f), new(-.08f * bulk, .21f), new(-.05f * bulk, .36f),
                new(.04f * bulk, .36f), new(.088f * bulk, .23f), new(.046f * bulk, .01f)]), muscle);
            yield return Attachment.Shape($"{side}-thigh", thigh, Ellipse2D.Create(new(.09f * bulk, .257f), new(0, .22f)), muscle);
            yield return Attachment.Shape($"{side}-calf", shin, Ellipse2D.Create(new(.064f * bulk, .223f), new(0, .218f)), muscle);
            yield return Attachment.Shape($"{side}-knee", thigh, Ellipse2D.Create(new(.059f * bulk, .055f)), Paint(color), -.002f);
        }
    }

    private static RenderGraphic Face(string skin, bool elder)
    {
        var flesh = Paint(skin, .025f, Ink);
        var tusk = Paint(Bone, .014f, Ink);
        return RenderGraphic.Group(
            // A heavy jaw, flat nose and swept ear are shared across the tribe.
            Polygon(flesh, 0, new(-.245f, -.115f), new(-.275f, .105f), new(-.168f, .262f),
                new(.048f, .31f), new(.233f, .215f), new(.274f, .048f), new(.288f, -.069f),
                new(.366f, -.105f), new(.345f, -.235f), new(.253f, -.292f), new(.046f, -.295f)),
            Polygon(Shade, -.004f, new(-.239f, .121f), new(-.076f, .228f), new(-.033f, -.028f),
                new(.1f, -.12f), new(.06f, -.269f), new(-.225f, -.103f)),
            Polygon(flesh, -.009f, new(-.074f, .071f), new(-.437f, .19f), new(-.311f, -.013f),
                new(-.155f, -.105f), new(-.102f, -.065f)),
            Polygon("#a9714d", -.012f, new(-.144f, .027f), new(-.351f, .128f), new(-.256f, .005f), new(-.152f, -.042f)),
            Oval(Paint(Gold, .012f, Ink), -.015f, -.215f, -.086f, .034f, .052f),
            Oval(Ink, -.017f, -.215f, -.086f, .014f, .029f),
            Oval(Ink, -.01f, .121f, .053f, .095f, .065f),
            Oval(elder ? "#7effdf" : "#ffbf39", -.014f, .137f, .05f, .057f, .036f),
            Oval(Ink, -.016f, .162f, .05f, .013f, .031f),
            Polygon(elder ? Grey : Ink, -.02f, new(-.064f, .17f), new(.086f, .163f), new(.228f, .058f),
                new(.206f, .034f), new(.046f, .093f)),
            Polygon(Paint("#9a965a", .015f, Ink), -.017f, new(.235f, .091f), new(.345f, -.02f),
                new(.306f, -.076f), new(.175f, -.048f), new(.173f, -.004f)),
            Oval(Ink, -.021f, .243f, -.027f, .036f, .018f),
            Line(Ink, -.024f, .026f, [new(.001f, -.081f), new(.135f, -.136f), new(.334f, -.127f)]),
            Polygon(tusk, -.025f, new(.273f, -.14f), new(.36f, -.024f), new(.333f, -.158f)),
            Polygon(tusk, -.026f, new(.084f, -.148f), new(.08f, -.021f), new(.168f, -.144f), new(.144f, -.179f)),
            elder ? ElderHair() : Crest());
    }

    private static RenderGraphic Crest() => RenderGraphic.Group(
        Polygon(Paint(Hair, .02f, Ink), -.03f, new(-.25f, .147f), new(-.336f, .331f), new(-.211f, .301f),
            new(-.279f, .421f), new(-.078f, .375f), new(-.119f, .465f), new(.082f, .385f),
            new(.177f, .243f), new(-.028f, .266f)),
        Polygon("#974532", -.035f, new(-.204f, .348f), new(-.046f, .322f), new(.087f, .285f),
            new(.005f, .354f), new(-.029f, .342f), new(-.067f, .408f), new(-.069f, .354f)));

    private static RenderGraphic ElderHair() => RenderGraphic.Group(
        Polygon(Paint(Grey, .018f, Ink), .02f, new(-.078f, .249f), new(-.316f, .254f), new(-.453f, .156f),
            new(-.36f, .169f), new(-.514f, -.092f), new(-.392f, -.058f), new(-.418f, -.274f),
            new(-.232f, -.111f)),
        Polygon(Paint(Grey, .016f, Ink), -.028f, new(.065f, -.225f), new(.29f, -.266f),
            new(.233f, -.472f), new(.18f, -.399f), new(.11f, -.569f), new(.033f, -.38f)),
        Line(Shade, -.026f, .015f, [new(-.056f, .223f), new(.081f, .212f), new(.139f, .17f)]),
        Line(Shade, -.026f, .013f, [new(.01f, .262f), new(.118f, .231f)]),
        Line(Shade, -.026f, .014f, [new(.018f, .012f), new(.102f, -.02f)]));

    private static RenderGraphic Strap() => RenderGraphic.Group(
        Polygon(Paint("#77412d", .016f, Ink), 0, new(-.188f, .57f), new(-.125f, .64f),
            new(.179f, .183f), new(.164f, .052f)),
        Oval(Paint(Gold, .012f, Ink), -.004f, .054f, .317f, .036f, .036f));

    private static RenderGraphic Wrap(bool elder) => RenderGraphic.Group(
        elder ? Polygon(Paint(Cloth, .021f, Ink), 0, new(-.149f, .06f), new(.157f, .06f),
            new(.221f, -.436f), new(.052f, -.597f), new(-.157f, -.423f))
            : Polygon(Paint("#843e30", .02f, Ink), 0, new(-.151f, .031f), new(.142f, .018f),
                new(.201f, -.171f), new(.117f, -.141f), new(.075f, -.234f), new(-.17f, -.131f)),
        elder ? Line(Gold, -.008f, .024f, [new(-.13f, -.377f), new(.052f, -.517f), new(.187f, -.39f)])
            : Polygon("#b76438", -.008f, new(.019f, -.028f), new(.115f, -.035f), new(.077f, -.164f)),
        Polygon(Paint("#402934", .013f, Ink), -.012f, new(-.178f, .059f), new(.172f, .065f),
            new(.175f, -.031f), new(-.173f, -.041f)),
        Oval(Paint(Gold, .012f, Ink), -.018f, .093f, .013f, .047f, .046f),
        Oval(elder ? Trim : Ink, -.023f, .093f, .013f, .022f, .023f));

    private static RenderGraphic Mantle() => RenderGraphic.Group(
        Polygon(Paint(Cloth, .019f, Ink), 0, new(-.23f, -.147f), new(-.17f, .035f), new(.112f, .055f),
            new(.245f, -.114f), new(.101f, -.294f), new(-.037f, -.149f)),
        Line(Gold, -.006f, .018f, [new(-.177f, -.083f), new(.079f, -.23f), new(.214f, -.111f)]),
        Oval(Paint(Trim, .016f, Ink), -.013f, .073f, -.203f, .039f, .054f));
}
