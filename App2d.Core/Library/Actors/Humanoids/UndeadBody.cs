using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Humanoids;

/// <summary>Bare bones on the person rig. Each long bone turns as a unit on its own aimed mount.</summary>
public static class UndeadBody
{
    public const string DefaultIvory = "#fff1cc", DefaultShade = "#c9b896", DefaultEmber = "#ff893e";
    public const string RedIvory = "#e68078", RedShade = "#a34545", RedEmber = "#ffe054";
    private const string Socket = "#20202c";

    public static ImmutableArray<Attachment> Build(
        PersonContacts contacts = default,
        string ivory = DefaultIvory,
        string shade = DefaultShade,
        string ember = DefaultEmber)
    {
        var parts = ImmutableArray.CreateBuilder<Attachment>();
        // Use a continuous torso shape across the open spaces between the ribs.
        parts.Add(Attachment.Graphic("body", BodyArt, RibCage(ivory, shade),
            colliders: PartCollider.Optional("body", contacts.Torso, PersonBody.TorsoShape(1, 1))));
        parts.Add(Attachment.Graphic("head", HeadArt, Skull(ivory, shade, ember), -.12f,
            colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(.28f, .29f)))));
        parts.Add(Attachment.Graphic("neck", NeckArt, Bone(.38f, shade), .02f));
        parts.Add(Attachment.Graphic("pelvis", HipsArt, RenderGraphic.Group(
            Polygon(Paint(ivory, .018f), 0, new(-.17f, .073f), new(-.074f, .062f), new(0, .015f), new(.11f, .07f),
                new(.168f, .053f), new(.15f, -.026f), new(.08f, -.096f), new(-.047f, -.088f), new(-.151f, -.02f)),
            Oval(Ink, -.003f, -.047f, -.024f, .044f, .029f),
            Oval(Ink, -.003f, .079f, -.018f, .03f, .024f)), -.016f));

        AddSide("left", ivory, LeftUpperArmArt, LeftForearmArt, LeftHandArt, LeftThighArt, LeftShinArt, LeftFootArt);
        AddSide("right", shade, RightUpperArmArt, RightForearmArt, RightHandArt, RightThighArt, RightShinArt, RightFootArt);
        return parts.ToImmutable();

        void AddSide(string side, string color, MountId arm, MountId forearm, MountId hand, MountId thigh, MountId shin, MountId foot)
        {
            parts.Add(Attachment.Graphic($"{side}-humerus", arm, Bone(.3239f, color)));
            parts.Add(Attachment.Graphic($"{side}-forearm", forearm, Bone(.3306f, color, paired: true)));
            parts.Add(Attachment.Graphic($"{side}-femur", thigh, Bone(.3986f, color)));
            parts.Add(Attachment.Graphic($"{side}-shin", shin, Bone(.3946f, color, paired: true)));
            parts.Add(Attachment.Graphic($"{side}-hand", hand, RenderGraphic.Group(
                Oval(Paint(color, .013f), 0, 0, -.012f, .048f, .053f),
                Oval(Paint(color, .009f), -.002f, .029f, -.018f, .024f, .033f),
                Oval(Paint(color, .009f), -.003f, .023f, .017f, .025f, .019f)), -.004f,
                colliders: PartCollider.Optional($"{side}-hand", hand == LeftHandArt ? contacts.LeftHand : contacts.RightHand,
                    Ellipse2D.Create(new(.045f, .055f), new(0, -.014f)))));
            parts.Add(Attachment.Graphic($"{side}-foot", foot, RenderGraphic.Group(
                Polygon(Paint(color, .012f), 0, new(-.045f, -.023f), new(-.04f, .023f), new(.014f, .037f), new(.112f, -.013f),
                    new(.094f, -.027f), new(.017f, -.014f)),
                Oval(Paint(color, .01f), -.002f, .115f, -.012f, .032f, .019f)), -.004f,
                colliders: PartCollider.Optional($"{side}-foot", foot == LeftFootArt ? contacts.LeftFoot : contacts.RightFoot,
                    Ellipse2D.Create(new(.09f, .03f), new(.045f, 0)))));
        }
    }

    private static RenderGraphic Bone(float length, string color, bool paired = false)
    {
        var shaft = Polygon(Paint(color, .012f), 0, new(-.04f, 0), new(-.028f, .042f), new(-.02f, length - .056f),
            new(-.047f, length - .01f), new(-.026f, length + .024f), new(.032f, length + .023f), new(.044f, length - .011f),
            new(.018f, length - .053f), new(.021f, .045f), new(.042f, .015f), new(.028f, -.023f), new(-.021f, -.026f));
        if (!paired) return shaft;
        return RenderGraphic.Group(shaft, Polygon(Paint(color, .009f), .002f, new(-.027f, .018f), new(-.057f, length * .6f),
            new(-.044f, length - .015f), new(-.026f, length - .038f), new(-.036f, length * .6f), new(-.006f, .035f)));
    }

    private static RenderGraphic RibCage(string ivory, string shade)
    {
        var ribs = ImmutableArray.CreateBuilder<RenderGraphic>();
        ribs.Add(Polygon(Paint(shade, .015f), 0, new(-.045f, 0), new(-.107f, .43f), new(-.083f, .63f), new(-.01f, .64f), new(.022f, 0)));
        for (var i = 0; i < 4; i++)
            ribs.Add(Oval(Paint(ivory, .011f), -.002f, -.023f, .085f + .052f * i, .063f, .026f));
        ribs.Add(Polygon(Paint(ivory, .013f), -.004f, new(.09f, .3f), new(.092f, .56f), new(.146f, .565f), new(.13f, .36f)));
        for (var i = 0; i < 4; i++)
        {
            float y = .56f - i * .088f, x = i is 0 or 3 ? .14f : .172f;
            ribs.Add(Polygon(Paint(ivory, .014f), -.006f, new(-x, y), new(-.073f, y + .042f), new(.087f, y + .025f), new(x, y + .047f),
                new(x - .012f, y), new(.078f, y - .023f), new(-.07f, y - .009f), new(-x + .016f, y - .041f)));
        }
        ribs.Add(Polygon(Paint(ivory, .015f), -.008f, new(-.172f, .64f), new(-.106f, .676f), new(.054f, .627f),
            new(.14f, .652f), new(.162f, .614f), new(.051f, .578f)));
        return RenderGraphic.Group(ribs.ToImmutable());
    }

    private static RenderGraphic Skull(string ivory, string shade, string ember) => RenderGraphic.Group(
        // A separate lower jaw, teeth silhouetted against the gap.
        Polygon(Paint(shade, .019f), .004f, new(-.131f, -.072f), new(.2f, -.116f), new(.211f, -.253f),
            new(.166f, -.287f), new(.008f, -.277f), new(-.105f, -.19f)),
        Polygon(Socket, .002f, new(-.051f, -.126f), new(.221f, -.116f), new(.217f, -.223f), new(.018f, -.222f)),
        Polygon(Paint(ivory, .024f), 0, new(-.243f, -.079f), new(-.273f, .033f), new(-.239f, .171f), new(-.143f, .251f),
            new(-.036f, .282f), new(.102f, .264f), new(.206f, .202f), new(.255f, .104f), new(.251f, -.024f),
            new(.272f, -.081f), new(.218f, -.112f), new(.218f, -.177f), new(.181f, -.176f), new(.172f, -.133f),
            new(.158f, -.18f), new(.117f, -.178f), new(.108f, -.133f), new(.094f, -.172f), new(.048f, -.165f),
            new(.036f, -.122f), new(-.056f, -.146f), new(-.092f, -.098f), new(-.178f, -.12f)),
        Polygon(shade, -.002f, new(-.238f, .117f), new(-.193f, -.009f), new(-.091f, -.078f), new(-.171f, -.105f),
            new(-.23f, -.067f), new(-.257f, .029f)),
        Polygon(Ink, -.003f, new(-.124f, .25f), new(-.069f, .168f), new(-.107f, .161f), new(-.054f, .099f),
            new(-.083f, .148f), new(-.046f, .158f), new(-.092f, .263f)),
        Polygon(Socket, -.004f, new(-.078f, .054f), new(-.046f, .103f), new(.109f, .055f), new(.098f, -.006f),
            new(.049f, -.055f), new(-.032f, -.045f), new(-.079f, -.009f)),
        Polygon(Socket, -.004f, new(.176f, .052f), new(.242f, .092f), new(.233f, -.018f), new(.205f, -.041f), new(.179f, -.009f)),
        Polygon(Socket, -.004f, new(.095f, -.099f), new(.147f, -.006f), new(.178f, -.098f), new(.14f, -.082f)),
        Oval(ember, -.006f, .047f, .013f, .023f, .025f),
        Oval(ember, -.006f, .218f, .019f, .013f, .021f));
}
