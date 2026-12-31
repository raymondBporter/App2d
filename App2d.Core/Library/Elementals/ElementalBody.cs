using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Humanoid;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Humanoid.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Elementals;

public static class ElementalBody
{
    private const string Foam = "#e0ffff", Spray = "#66efff", Surf = "#18baf2", Sea = "#1260c2", Deep = "#102c74";
    private const string Coal = "#751534", Red = "#ef3222", Orange = "#ff8516", Gold = "#ffdb35", Hot = "#fffac4";

    private static RenderGraphic Facet(string fill, float layer, params Vector2f[] points) =>
        RenderGraphic.Shape(SimplePolygon2D.Create(points), Paint(fill), layer);

    private static RenderGraphic Oval(string fill, float layer, float x, float y, float w, float h) =>
        RenderGraphic.Shape(Ellipse2D.Create(new(w, h), new(x, y)), Paint(fill), layer);

    private static RenderGraphic Eyes(string shadow, string light) => RenderGraphic.Group(
        Facet(shadow, -.04f, new(-.125f, .09f), new(.13f, .01f), new(.256f, .085f), new(.218f, -.065f), new(.04f, -.096f), new(-.067f, -.05f)),
        Facet(light, -.05f, new(-.065f, .035f), new(.108f, -.012f), new(.032f, -.059f), new(-.03f, -.035f)),
        Facet(light, -.05f, new(.16f, -.012f), new(.236f, .038f), new(.205f, -.042f), new(.176f, -.047f)));

    // Each stone has a broken top plane, a shadow face and a narrow chipped edge.
    private static RenderGraphic Rock(float x, float y, float w, float h, bool far = false)
    {
        Vector2f P(float u, float v) => new(x + u * w, y + v * h);
        var a = P(-1, .33f);
        var b = P(-.54f, .95f);
        var c = P(.4f, 1);
        var d = P(.96f, .55f);
        var e = P(.86f, -.58f);
        var f = P(.14f, -1);
        var g = P(-.72f, -.78f);
        var p = P(-.48f, .46f);
        var q = P(.52f, .38f);
        var r = P(.42f, -.38f);
        return RenderGraphic.Group(
            RenderGraphic.Shape(SimplePolygon2D.Create([a, b, c, d, e, f, g]), Paint(far ? "#605359" : "#907566", .028f, "#302a38")),
            Facet(far ? "#89766b" : "#d2ad84", -.002f, a, b, c, d, q, p),
            Facet(far ? "#41394b" : "#5a4a50", -.004f, a, p, P(-.25f, -.46f), r, e, f, g),
            Facet(far ? "#786560" : "#b78e69", -.006f, q, d, e, r),
            Facet(far ? "#aa916f" : "#f0cc96", -.008f, b, c, P(-.26f, .78f), p));
    }

    public static ImmutableArray<Attachment> Earth(PersonContacts contacts = default)
    {
        var pieces = ImmutableArray.CreateBuilder<Attachment>();
        pieces.Add(Attachment.Graphic("granite", BodyArt, RenderGraphic.Group(
            Rock(0, .05f, .29f, .23f, true), Rock(0, .29f, .31f, .24f), Rock(0, .59f, .5f, .34f),
            Facet("#49383f", -.012f, new(.16f, .89f), new(.01f, .62f), new(.13f, .59f), new(-.04f, .33f), new(.03f, .54f), new(-.09f, .6f)),
            Facet("#ffbf43", -.014f, new(.135f, .845f), new(.002f, .596f), new(.091f, .58f), new(.015f, .449f), new(.045f, .556f), new(-.047f, .592f))),
            colliders: PartCollider.Optional("body", contacts.Torso, Capsule2.Create(default, new(0, .58f), .34f))));
        pieces.Add(Attachment.Graphic("basalt", HeadArt, RenderGraphic.Group(
            Rock(.05f, -.16f, .25f, .17f, true), Rock(0, .01f, .325f, .26f), Eyes("#2c2732", "#ffdf5d")), -.13f,
            colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(.31f, .29f)))));
        Side("left", false, LeftShoulderArt, LeftUpperArmArt, LeftForearmArt, LeftHandArt, LeftThighArt, LeftShinArt, LeftFootArt);
        Side("right", true, RightShoulderArt, RightUpperArmArt, RightForearmArt, RightHandArt, RightThighArt, RightShinArt, RightFootArt);
        return pieces.ToImmutable();

        void Side(string side, bool far, MountId shoulder, MountId arm, MountId forearm, MountId fist, MountId thigh, MountId shin, MountId foot)
        {
            pieces.Add(Attachment.Graphic($"{side}-shoulder", shoulder, Rock(-.05f, 0, .27f, .25f, far), -.02f));
            pieces.Add(Attachment.Graphic($"{side}-arm", arm, Rock(0, .17f, .156f, .226f, far)));
            pieces.Add(Attachment.Graphic($"{side}-forearm", forearm, Rock(0, .23f, .195f, .22f, far)));
            pieces.Add(Attachment.Graphic($"{side}-hand", fist, RenderGraphic.Group(
                Rock(0, -.04f, .239f, .21f, far), Rock(.142f, .04f, .103f, .11f, far).WithLayerOffset(-.02f)), -.03f,
                colliders: PartCollider.Optional($"{side}-hand", fist == LeftHandArt ? contacts.LeftHand : contacts.RightHand,
                    Ellipse2D.Create(new(.23f, .22f)))));
            pieces.Add(Attachment.Graphic($"{side}-thigh", thigh, Rock(0, .22f, .162f, .21f, far)));
            pieces.Add(Attachment.Graphic($"{side}-shin", shin, Rock(0, .226f, .177f, .224f, far)));
            pieces.Add(Attachment.Graphic($"{side}-foot", foot, Rock(.076f, .055f, .22f, .105f, far), -.02f));
        }
    }

    private static readonly WaveEffect2D Ripple = new(new(.034f, 0), new(1, 8), -5);
    private static readonly WaveEffect2D Flicker = new(new(.055f, .024f), new(2, 11), -13);

    private static RenderGraphic Flow(string fill, float layer, WaveEffect2D wave, params Vector2f[] points) =>
        RenderGraphic.Shape(SimplePolygon2D.Create(points), Paint(fill), layer, effects: [wave]);

    public static RenderGraphic WaterShot() => RenderGraphic.Group(
        Facet(Deep, 0, new(-.38f, .1f), new(.02f, .184f), new(.15f, .147f), new(.213f, .03f), new(.18f, -.119f),
            new(.038f, -.178f), new(-.34f, -.09f), new(-.165f, -.015f)),
        Oval(Surf, -.01f, .018f, .008f, .17f, .15f), Oval(Spray, -.02f, .05f, .04f, .124f, .1f),
        Oval(Foam, -.03f, .086f, .08f, .058f, .037f), Oval(Spray, 0, -.37f, -.04f, .044f, .027f));

    public static ImmutableArray<Attachment> Water(PersonContacts contacts = default) => Fluid(false, contacts);
    public static ImmutableArray<Attachment> Fire(PersonContacts contacts = default) => Fluid(true, contacts);

    private static ImmutableArray<Attachment> Fluid(bool fire, PersonContacts contacts)
    {
        var parts = ImmutableArray.CreateBuilder<Attachment>();
        parts.Add(Attachment.Graphic("current", HipsArt, fire ? Pyre() : Wave(),
            colliders: PartCollider.Optional("body", contacts.Torso, Capsule2.Create(new(0, -.56f), new(0, .54f), .25f))));
        parts.Add(Attachment.Graphic("crest", HeadArt, fire ? FlameHead() : WaveHead(), -.115f,
            colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(.29f, .31f)))));
        Side("left", LeftUpperArmArt, LeftForearmArt, LeftHandArt);
        Side("right", RightUpperArmArt, RightForearmArt, RightHandArt);
        return parts.ToImmutable();

        void Side(string side, MountId arm, MountId forearm, MountId hand)
        {
            var dark = fire ? Coal : Deep;
            var mid = fire ? Orange : Surf;
            var light = fire ? Gold : Spray;
            var wave = fire ? Flicker : Ripple;
            parts.Add(Attachment.Graphic($"{side}-arm", arm, RenderGraphic.Group(
                Oval(dark, 0, 0, .21f, .148f, .265f), Oval(mid, -.01f, 0, .23f, .12f, .224f))));
            parts.Add(Attachment.Graphic($"{side}-forearm", forearm, RenderGraphic.Group(
                Flow(dark, 0, wave, new(-.14f, -.04f), new(-.128f, .235f), new(.01f, .44f), new(.124f, .25f), new(.15f, 0)),
                Flow(mid, -.01f, wave, new(-.115f, 0), new(-.094f, .24f), new(.006f, .43f), new(.104f, .21f), new(.124f, 0)),
                Oval(light, -.02f, -.045f, .13f, .04f, .115f))));
            parts.Add(Attachment.Graphic($"{side}-hand", hand, RenderGraphic.Group(
                Oval(dark, 0, 0, 0, .168f, .176f), Oval(mid, -.01f, 0, .01f, .142f, .14f), Oval(light, -.02f, .036f, -.014f, .1f, .088f),
                Oval(fire ? Hot : Foam, -.03f, -.043f, .073f, .042f, .024f)), -.04f,
                colliders: PartCollider.Optional($"{side}-hand", hand == LeftHandArt ? contacts.LeftHand : contacts.RightHand,
                    Ellipse2D.Create(new(.17f, .18f)))));
        }
    }

    private static RenderGraphic Wave() => RenderGraphic.Group(
        Flow(Deep, 0, Ripple, new(-.63f, -.81f), new(-.49f, -.68f), new(-.25f, -.59f), new(-.1f, -.39f), new(-.17f, -.13f),
            new(-.37f, .28f), new(-.35f, .58f), new(-.18f, .81f), new(.16f, .83f), new(.38f, .55f), new(.33f, .26f),
            new(.13f, -.13f), new(.17f, -.4f), new(.42f, -.63f), new(.64f, -.71f), new(.57f, -.81f)),
        Flow(Sea, -.01f, Ripple, new(-.54f, -.76f), new(-.16f, -.57f), new(-.04f, -.34f), new(-.32f, .32f), new(-.22f, .68f),
            new(.03f, .76f), new(.31f, .5f), new(.19f, .08f), new(.07f, -.25f), new(.18f, -.56f), new(.54f, -.75f)),
        Flow(Surf, -.02f, Ripple, new(-.47f, -.72f), new(-.08f, -.48f), new(.026f, -.24f), new(-.08f, .04f), new(-.26f, .48f),
            new(-.1f, .73f), new(.22f, .7f), new(.31f, .46f), new(.1f, .08f), new(.06f, -.27f), new(.15f, -.56f), new(.36f, -.7f)),
        Flow(Spray, -.03f, Ripple, new(-.26f, -.67f), new(.06f, -.41f), new(.074f, -.09f), new(.02f, .18f), new(.22f, .58f),
            new(.21f, .33f), new(.1f, .09f), new(.115f, -.4f), new(.03f, -.57f)),
        Oval(Surf, -.04f, -.35f, -.68f, .22f, .092f), Oval(Spray, -.05f, -.42f, -.64f, .134f, .06f),
        Oval(Foam, -.06f, -.48f, -.62f, .062f, .036f), Oval(Spray, -.05f, .28f, -.676f, .177f, .045f),
        Oval(Spray, 0, -.49f, -.44f, .037f, .058f), Oval(Foam, 0, .405f, -.5f, .037f, .04f));

    private static RenderGraphic WaveHead() => RenderGraphic.Group(
        Flow(Deep, 0, Ripple, new(-.19f, -.39f), new(-.29f, -.08f), new(-.25f, .17f), new(-.39f, .24f), new(-.54f, .12f),
            new(-.47f, .36f), new(-.27f, .49f), new(.01f, .45f), new(.26f, .26f), new(.32f, -.01f), new(.22f, -.27f), new(.06f, -.38f)),
        Flow(Surf, -.01f, Ripple, new(-.16f, -.39f), new(-.23f, .015f), new(-.16f, .23f), new(-.36f, .32f), new(-.46f, .25f),
            new(-.27f, .45f), new(.01f, .39f), new(.22f, .21f), new(.273f, -.02f), new(.18f, -.22f), new(.04f, -.32f)),
        Flow(Spray, -.02f, Ripple, new(-.46f, .245f), new(-.32f, .456f), new(-.04f, .428f), new(.21f, .234f), new(.25f, .11f),
            new(.073f, .252f), new(-.18f, .315f), new(-.29f, .41f)),
        Oval(Foam, -.03f, -.245f, .418f, .113f, .069f), Oval(Foam, -.03f, -.37f, .376f, .08f, .065f),
        Oval(Foam, -.03f, -.067f, .402f, .086f, .04f), Oval(Spray, 0, -.56f, .39f, .047f, .051f),
        Eyes(Deep, Foam));

    private static RenderGraphic Pyre() => RenderGraphic.Group(
        Flow(Coal, 0, Flicker, new(-.47f, -.77f), new(-.59f, -.39f), new(-.47f, -.49f), new(-.51f, -.15f), new(-.25f, .1f),
            new(-.43f, .54f), new(-.44f, .92f), new(-.25f, .74f), new(-.12f, 1.01f), new(.19f, .91f), new(.36f, .55f),
            new(.27f, -.12f), new(.48f, .11f), new(.38f, -.46f), new(.52f, -.33f), new(.43f, -.75f), new(.05f, -.83f)),
        Flow(Red, -.01f, Flicker, new(-.4f, -.74f), new(-.48f, -.32f), new(-.29f, -.42f), new(-.35f, -.13f), new(-.14f, .13f),
            new(-.37f, .81f), new(-.13f, .52f), new(-.05f, .86f), new(.16f, .86f), new(.29f, .49f), new(.2f, -.29f),
            new(.39f, -.09f), new(.29f, -.59f), new(.43f, -.5f), new(.36f, -.75f)),
        Flow(Orange, -.02f, Flicker, new(-.32f, -.77f), new(-.34f, -.57f), new(-.2f, -.64f), new(-.27f, -.26f), new(-.02f, .22f),
            new(-.18f, .48f), new(.09f, .76f), new(.18f, .22f), new(.12f, -.41f), new(.29f, -.27f), new(.21f, -.73f)),
        Flow(Gold, -.03f, Flicker, new(-.18f, -.74f), new(-.16f, -.43f), new(.046f, .13f), new(.03f, -.31f), new(.17f, -.59f), new(.09f, -.79f)),
        Flow(Hot, -.04f, Flicker, new(-.082f, -.74f), new(.001f, -.42f), new(.064f, -.74f)));

    private static RenderGraphic FlameHead() => RenderGraphic.Group(
        Flow(Coal, 0, Flicker, new(-.15f, -.37f), new(-.39f, -.08f), new(-.51f, .41f), new(-.31f, .22f), new(-.24f, .46f),
            new(-.32f, .72f), new(-.045f, .54f), new(.09f, .27f), new(.18f, .55f), new(.33f, .18f), new(.29f, -.13f), new(.12f, -.33f)),
        Flow(Red, -.01f, Flicker, new(-.12f, -.34f), new(-.36f, -.024f), new(-.42f, .27f), new(-.23f, .11f),
            new(-.18f, .38f), new(-.26f, .62f), new(-.073f, .46f), new(.096f, .18f), new(.188f, .44f), new(.3f, .05f), new(.16f, -.28f)),
        Flow(Orange, -.02f, Flicker, new(-.1f, -.34f), new(-.28f, .064f), new(-.16f, .01f), new(-.14f, .42f), new(.05f, .18f), new(.18f, .27f),
            new(.26f, -.014f), new(.12f, -.28f)),
        Flow(Gold, -.03f, Flicker, new(.002f, -.34f), new(-.11f, -.014f), new(-.08f, .22f), new(.035f, .11f), new(.15f, .165f),
            new(.22f, -.08f), new(.11f, -.23f)), Eyes("#611633", Hot),
        Flow(Orange, 0, Flicker, new(-.5f, .55f), new(-.56f, .73f), new(-.45f, .63f)),
        Flow(Gold, 0, Flicker, new(.31f, .43f), new(.35f, .58f), new(.38f, .49f)));

    // A column of overlapping crescents. Their tips reach out past the core and curl
    // upwards. Dust and glints pass alternately in front of and behind the wind.
    public static RenderGraphic Air() => RenderGraphic.Dynamic(Rect2f.Create(new(-1.3f, 0), new(1.3f, 2.25f)),
        static (mesh, frame, layer, in context) =>
        {
            var time = context.Time;
            var count = context.State switch { "weak" => 6, "gust" => 3, "dust" => 1, _ => 9 };
            var previous = mesh.Layer;
            for (var i = 0; i < count; i++)
            {
                var t = i / 8f;
                var phase = time * 7 - i * .85f;
                var x = .12f * MathF.Sin(phase * .65f);
                var y = .09f + t * 1.69f + .023f * MathF.Cos(phase);
                var w = .14f + t * .72f;
                var h = .085f + t * .097f;
                var z = layer - i * .012f;
                RenderGraphic.PaintEllipse(mesh, new(x, y), new(w, h), frame, new(53, 75, 114), z);
                RenderGraphic.PaintEllipse(mesh, new(x, y + .046f), new(w * .96f, h * .9f), frame, new(176, 210, 231), z - .001f);
                RenderGraphic.PaintEllipse(mesh, new(x, y + .055f), new(w * .76f, h * .68f), frame, new(63, 92, 134), z - .002f);

                // Sweep a tapered band across the front, with a thin white crest.
                Vector3f low = default, middle = default, high = default;
                for (var j = 0; j <= 24; j++)
                {
                    var u = j / 12f - 1;
                    var span = 1 - u * u;
                    var dx = w * (u * 1.28f + .19f * MathF.Sin(phase));
                    var dy = h * (.95f - span * 2.14f + u * .86f);
                    var a = frame.TransformPoint(new(x + dx, y + dy, 0));
                    var b = frame.TransformPoint(new(x + dx, y + dy + span * h * .69f, 0));
                    var c = frame.TransformPoint(new(x + dx, y + dy + span * h * 1.03f, 0));
                    if (j > 0)
                    {
                        mesh.Layer = z - .004f;
                        var shadow = new Color4b(119, 161, 202);
                        mesh.Triangle(low, a, b, shadow);
                        mesh.Triangle(low, b, middle, shadow);
                        mesh.Triangle(middle, b, c, Color4b.White);
                        mesh.Triangle(middle, c, high, Color4b.White);
                    }
                    (low, middle, high) = (a, b, c);
                }

                var orbit = MathF.Sin(phase);
                var side = MathF.Cos(phase);
                RenderGraphic.PaintEllipse(mesh, new(x + (w + .26f) * orbit, y - .15f * side), new(.065f, .028f),
                    frame, i % 2 == 0 ? Color4b.White : new(62, 80, 125), layer - .14f * side);
            }
            mesh.Layer = previous;
        }, static state => state is "weak" or "gust" or "dust");
}
