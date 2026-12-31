using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Elementals;

public static class ElementalBodies
{
    private static RenderGraphic Eyes(string shadow, string light) => RenderGraphic.Group(
        Polygon(shadow, -.04f, new(-.125f, .09f), new(.13f, .01f), new(.256f, .085f), new(.218f, -.065f), new(.04f, -.096f), new(-.067f, -.05f)),
        Polygon(light, -.05f, new(-.065f, .035f), new(.108f, -.012f), new(.032f, -.059f), new(-.03f, -.035f)),
        Polygon(light, -.05f, new(.16f, -.012f), new(.236f, .038f), new(.205f, -.042f), new(.176f, -.047f)));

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
            Polygon(far ? "#89766b" : "#d2ad84", -.002f, a, b, c, d, q, p),
            Polygon(far ? "#41394b" : "#5a4a50", -.004f, a, p, P(-.25f, -.46f), r, e, f, g),
            Polygon(far ? "#786560" : "#b78e69", -.006f, q, d, e, r),
            Polygon(far ? "#aa916f" : "#f0cc96", -.008f, b, c, P(-.26f, .78f), p));
    }

    public static ImmutableArray<Attachment> Earth(PersonContacts contacts = default)
    {
        var pieces = ImmutableArray.CreateBuilder<Attachment>();
        pieces.Add(Attachment.Graphic("granite", BodyArt, RenderGraphic.Group(
            Rock(0, .05f, .29f, .23f, true), Rock(0, .29f, .31f, .24f), Rock(0, .59f, .5f, .34f),
            Polygon("#49383f", -.012f, new(.16f, .89f), new(.01f, .62f), new(.13f, .59f), new(-.04f, .33f), new(.03f, .54f), new(-.09f, .6f)),
            Polygon("#ffbf43", -.014f, new(.135f, .845f), new(.002f, .596f), new(.091f, .58f), new(.015f, .449f), new(.045f, .556f), new(-.047f, .592f))),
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

    public static RenderGraphic WaterShot() => WaterElementalArt.WaterShot();

    public static ImmutableArray<Attachment> Water(PersonContacts contacts = default) => WaterElementalArt.Build(contacts);
    public static ImmutableArray<Attachment> Fire(PersonContacts contacts = default) => FireElementalArt.Build(contacts);
}
