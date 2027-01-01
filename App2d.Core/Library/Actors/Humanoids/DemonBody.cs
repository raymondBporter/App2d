using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Dragons;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Library.Art;
using static App2d.Core.Rendering.Paints;
using Dragon = App2d.Core.Library.Actors.Dragons.DragonSkeleton;

namespace App2d.Core.Library.Actors.Humanoids;

public static class DemonBody
{
    public const float Legs = 1.35f, Torso = 1.24f, Arms = 1.25f, Width = 1.67f;
    private const float WingScale = 1.36f;
    private const string Red = "#dc302a", Light = "#ff6040", Shade = "#911e29", Ink = "#290f1c";
    private const string Ivory = "#fff3cd", Gold = "#ffb342", Leather = "#412130";

    // Keep the dragon's body mount for the inner corners of both membranes.
    internal static SkeletonGraft2D Rig { get; } = new(PersonSkeleton.Build(Legs, Torso, Arms, Width), [],
        Dragon.Skeleton, [Dragon.NeckBase, Dragon.Tail0, Dragon.FarHindHip, Dragon.FarFrontShoulder,
            Dragon.NearHindHip, Dragon.NearFrontShoulder], Chest, new(new(-.41f, -.42f)), WingScale, .55f, "demon-");

    public static Skeleton2D Skeleton => Rig.Skeleton;

    private static ImmutableArray<Attachment> Wings()
    {
        // Seat the base of each ivory claw on the wrist before turning the pair out from the folds.
        const float turn = 70 * MathF.PI / 180;
        var seat = Similarity2D.FromTranslation(new(-.05f, .06f));
        return Attachment.Renumbered([.. DragonBody.FireWings().Select(piece => piece.Name switch
        {
            "near-wing-claw" => piece.Transformed(seat.Then(Similarity2D.FromRotation(-turn))),
            "far-wing-claw" => piece.Transformed(seat.Then(Similarity2D.FromRotation(turn))),
            _ => piece,
        })], Rig.Guest, WingScale);
    }

    public static ImmutableArray<Attachment> Build(PersonContacts contacts)
    {
        var flesh = Paint(Red, .028f, Ink);
        var chest = SimplePolygon2D.Create([new(-.18f, -.04f), new(-.21f, .34f), new(-.38f, .69f),
            new(-.23f, .87f), new(.23f, .87f), new(.39f, .63f), new(.22f, .31f), new(.2f, -.04f)]);
        return
        [
            .. Wings(),
            Attachment.Shape("body", BodyArt, chest, flesh, collision: contacts.Torso),
            Attachment.Graphic("chest", BodyArt, RenderGraphic.Group(
                Polygon(Shade, 0, new(-.34f,.66f), new(.03f,.49f), new(.34f,.57f), new(.2f,.39f),
                    new(.06f,.43f), new(-.08f,.06f), new(-.2f,.25f)),
                Polygon(Light, -.01f, new(.01f,.76f), new(.22f,.8f), new(.32f,.64f), new(.12f,.69f))), -.01f),
            Attachment.Shape("neck", NeckArt, Capsule2.Create(default, new(.04f,.43f), .18f), flesh, .03f),
            Attachment.Graphic("head", HeadArt, HeadAndHorns(), -.31f,
                colliders: PartCollider.Optional("head", contacts.Head, Ellipse2D.Create(new(.308f,.32f)))),
            .. Side("right", RightUpperArmArt, RightForearmArt, RightHandArt, RightThighArt, RightShinArt, RightFootArt, Shade, contacts.RightFoot),
            .. Side("left", LeftUpperArmArt, LeftForearmArt, LeftHandArt, LeftThighArt, LeftShinArt, LeftFootArt, Red, contacts.LeftFoot),
            Attachment.Graphic("loincloth", HipsArt, RenderGraphic.Group(
                Polygon(Paint(Leather,.024f,Ink), 0, new(-.22f,.11f), new(.23f,.1f), new(.31f,-.32f),
                    new(.19f,-.25f), new(.09f,-.49f), new(-.04f,-.3f), new(-.21f,-.38f), new(-.28f,-.22f)),
                Polygon("#8a2536", -.01f, new(-.06f,0), new(.17f,0), new(.1f,-.37f)),
                Polygon(Gold, -.02f, new(-.24f,.09f), new(.24f,.08f), new(.25f,.012f), new(-.25f,.025f)),
                Polygon(Paint(Gold,.017f,Ink), -.03f, new(.05f,.05f), new(.14f,.16f), new(.23f,.05f), new(.14f,-.09f))), -.21f),
        ];
    }

    private static IEnumerable<Attachment> Side(string side, MountId arm, MountId forearm, MountId hand,
        MountId thigh, MountId shin, MountId foot, string color, Collision.CollisionMask hurt)
    {
        var skin = Paint(color, .024f, Ink);
        var boot = Paint(Leather, .022f, Ink);
        yield return Attachment.Shape($"{side}-arm", arm, Ellipse2D.Create(new(.142f,.29f), new(0,.226f)), skin);
        yield return Attachment.Shape($"{side}-shoulder", arm, Ellipse2D.Create(new(.189f,.18f), new(0,.394f)), skin, -.01f);
        yield return Attachment.Graphic($"{side}-bracer", forearm, RenderGraphic.Group(
            Polygon(skin, 0, new(-.09f,0), new(-.14f,.28f), new(-.07f,.46f), new(.09f,.44f), new(.14f,.25f), new(.08f,0)),
            Polygon(boot, -.01f, new(-.11f,.04f), new(-.18f,.31f), new(.14f,.26f), new(.1f,.04f)),
            Polygon(Gold, -.02f, new(-.11f,.06f), new(-.12f,.12f), new(.11f,.12f), new(.1f,.06f))));
        yield return Attachment.Shape($"{side}-fist", hand, Ellipse2D.Create(new(.1f,.11f)), skin, -.04f);
        yield return Attachment.Shape($"{side}-thigh", thigh, Ellipse2D.Create(new(.16f,.34f), new(0,.245f)), skin);
        // Bend the greave back to a high hock, then taper forward to the planted cloven hoof.
        yield return Attachment.Graphic($"{side}-hock", shin, RenderGraphic.Group(
            Polygon(skin, 0, new(.12f,.54f), new(.04f,.34f), new(-.2f,.19f), new(-.32f,.25f),
                new(-.12f,.52f), new(-.06f,.61f)),
            Polygon(boot, -.01f, new(-.34f,.31f), new(-.034f,.32f), new(.059f,.041f), new(-.077f,.014f), new(-.22f,.15f)),
            Polygon(Gold, -.02f, new(-.31f,.29f), new(-.046f,.3f), new(-.058f,.247f), new(-.28f,.24f))));
        yield return Attachment.Graphic($"{side}-hoof", foot, Polygon(boot, 0, new(-.103f,-.027f), new(-.085f,.12f),
            new(.04f,.133f), new(.205f,.045f), new(.214f,-.027f), new(.128f,-.027f), new(.085f,.055f), new(.09f,-.027f)), -.04f,
            colliders: PartCollider.Optional($"{side}-foot", hurt, Ellipse2D.Create(new(.14f,.067f), new(.05f,.035f))));
    }

    // Decoration in the sword's own coordinates so it follows the blade through the full swing.
    public static Attachment SwordTrim() => Attachment.Graphic("sword-trim", SwordHand, RenderGraphic.Group(
        Polygon("#94402e", 0, new(.09f,-.07f), new(.09f,.07f), new(.89f,.07f), new(.74f,.03f), new(.24f,.016f)),
        Polygon(Gold, -.004f, new(.11f,-.023f), new(.11f,.026f), new(.8f,.02f), new(.27f,-.004f)),
        Polygon(Paint(Gold,.015f,Ink), -.01f, new(.19f,.225f), new(.047f,.16f), new(.046f,-.16f),
            new(.19f,-.225f), new(.119f,-.107f), new(.189f,0), new(.119f,.107f)),
        Polygon(Paint(Red,.012f,Ink), -.016f, new(.06f,0), new(.102f,.061f), new(.159f,0), new(.102f,-.061f))), -.065f);

    private static RenderGraphic HeadAndHorns()
    {
        var horn = Paint(Ivory,.022f,Ink);
        var skin = Paint(Red,.025f,Ink);
        return RenderGraphic.Group(
            Polygon(horn, .03f, new(.025f,.21f), new(.21f,.41f), new(.285f,.58f), new(.23f,.79f),
                new(.42f,.57f), new(.4f,.36f), new(.224f,.119f)),
            Polygon(skin, 0, new(-.26f,-.13f), new(-.34f,.15f), new(-.135f,.31f), new(.153f,.3f),
                new(.292f,.163f), new(.27f,.043f), new(.38f,-.064f), new(.305f,-.1f), new(.303f,-.22f),
                new(.135f,-.36f), new(-.043f,-.26f)),
            Polygon(Shade,-.01f, new(-.22f,.18f), new(.012f,.11f), new(-.07f,-.04f), new(.129f,-.31f), new(-.216f,-.16f)),
            Polygon(skin,-.024f, new(-.13f,.086f), new(-.55f,.19f), new(-.334f,-.058f), new(-.136f,-.074f)),
            Polygon(horn,-.03f, new(-.063f,.153f), new(-.317f,.18f), new(-.52f,.403f), new(-.51f,.62f),
                new(-.34f,.817f), new(-.375f,.563f), new(-.291f,.423f), new(-.037f,.32f)),
            Polygon("#d8ae81",-.04f, new(-.071f,.171f), new(-.304f,.201f), new(-.49f,.414f), new(-.252f,.3f)),
            Polygon(Ink,-.05f, new(-.06f,.16f), new(.276f,.071f), new(.219f,-.04f), new(.062f,-.009f)),
            Polygon("#ffeb54",-.06f, new(.033f,.088f), new(.224f,.047f), new(.199f,.002f), new(.11f,.023f)),
            Polygon(Ink,-.05f, new(.006f,-.08f), new(.312f,-.12f), new(.269f,-.204f), new(.12f,-.173f)),
            Polygon(Ivory,-.06f, new(.09f,-.1f), new(.176f,-.112f), new(.147f,-.216f)),
            Polygon(Ivory,-.06f, new(.225f,-.119f), new(.283f,-.131f), new(.256f,-.193f)));
    }
}
