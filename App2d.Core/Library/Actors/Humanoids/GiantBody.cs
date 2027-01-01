using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Humanoids;

public enum GiantKind
{
    Jotun,
    Ogre,
    IceOgre,
    Troll,
    IceTroll,
}

/// <summary>The giants use person clips. Jotun has two heads on the animated neck; Ogre is a fat single-headed club giant; Troll is leaner and tusked.</summary>
public static class GiantBody
{
    public const float Legs = 1.4f;
    private const float Torso = 1.5f;
    public const string JotunShirtColor = "#586d7e";
    public const string IceOgreSkinColor = "#cfe6f5";
    public const string IceOgreWrapColor = "#6c8499";
    public const string IceTrollSkinColor = "#e7f2f8";
    public const string IceTrollWrapColor = "#8ea7ba";

    private static bool IsFat(GiantKind kind) => kind is GiantKind.Jotun or GiantKind.Ogre or GiantKind.IceOgre;
    private static float Width(GiantKind kind) => IsFat(kind) ? 2.7f : 1.9f;

    public static Skeleton2D Skeleton(GiantKind kind) => PersonSkeleton.Build(Legs, Torso, 1.6f, Width(kind));

    public static ImmutableArray<Attachment> Build(GiantKind kind, PersonContacts contacts = default)
    {
        var fat = IsFat(kind);
        var skin = kind switch
        {
            GiantKind.IceOgre => IceOgreSkinColor,
            GiantKind.IceTroll => IceTrollSkinColor,
            GiantKind.Troll => "#97a5aa",
            _ => "#e9a57d",
        };
        var flesh = Paint(skin, .045f);
        var pieces = ImmutableArray.CreateBuilder<Attachment>();
        foreach (var piece in PersonBody.Build(Torso, Width(kind), skin: skin, contacts: contacts))
        {
            if (piece.Name is "head" or "chest-head") continue;
            if (piece.Name == "body")
            {
                if (!fat) pieces.Add(piece);
                continue;
            }
            pieces.Add(piece.Mount == MountId.None ? piece : piece.Transformed(Similarity2D.FromScale(1.42f)));
        }

        if (fat)
        {
            var navel = kind == GiantKind.IceOgre ? "#7da2be" : "#aa644d";
            pieces.Add(Attachment.Shape("body", BodyArt, Ellipse2D.Create(new(.57f, .61f), new(.035f, .48f)),
                flesh, collision: contacts.Torso));
            pieces.Add(Attachment.Shape("navel", BodyArt, Ellipse2D.Create(new(.033f, .024f), new(.29f, .34f)),
                Paint(navel), -.01f));
        }

        switch (kind)
        {
            case GiantKind.Jotun:
            {
                var back = HeadAt("back", new(-.36f, .51f), 1.2f, .13f, "confused");
                var front = HeadAt("front", new(.36f, .41f), 1.22f, -.1f, "surprised");
                pieces.Add(PersonHair.Wild(NeckArt, PersonHair.Brown).Transformed(back));
                pieces.Add(PersonHair.Beard(NeckArt, PersonHair.Russet).Transformed(front));
                break;
            }
            case GiantKind.Ogre:
            case GiantKind.IceOgre:
            {
                var ice = kind == GiantKind.IceOgre;
                var fold = ice ? "#95b5cc" : "#c98260";
                // Thick meaty neck, heavy jowled head, round jug ears, scraggly tuft, and a goofy underbite snaggletooth.
                var center = new Vector2f(.05f, .46f);
                var frame = Similarity2D.FromAxis(center, Vector2f.FromAngle(.03f), scale: 1.46f);
                pieces.Add(Attachment.Shape("ogre-neck", NeckArt, Capsule2.Create(default, center, .165f), flesh, .02f));
                pieces.Add(Attachment.Shape("ogre-ear", NeckArt, Ellipse2D.Create(new(.085f, .105f), new(-.265f, -.01f)),
                    flesh, -.1f).Transformed(frame));
                pieces.Add(Attachment.Shape("ogre-ear-inner", NeckArt, Ellipse2D.Create(new(.042f, .055f), new(-.26f, -.015f)),
                    Paint(fold), -.105f).Transformed(frame));
                pieces.Add(Attachment.Shape("ogre-head", NeckArt, SimplePolygon2D.Create([
                    new(-.23f, .17f), new(-.12f, .28f), new(.08f, .29f), new(.24f, .20f),
                    new(.30f, .03f), new(.32f, -.15f), new(.22f, -.29f), new(.02f, -.32f),
                    new(-.19f, -.28f), new(-.29f, -.14f), new(-.28f, .03f)]),
                    flesh, -.12f, collision: contacts.Head).Transformed(frame));
                // Heavy brow crease and a dumb chin roll.
                pieces.Add(Attachment.Shape("ogre-chin-fold", NeckArt, Ellipse2D.Create(new(.13f, .024f), new(.04f, -.255f)),
                    Paint(fold), -.125f).Transformed(frame));
                pieces.Add(Attachment.Graphic("ogre-face", NeckArt, PersonFace.Graphic(defaultExpression: "confused"),
                    stateSlot: PersonFace.Slot).Transformed(frame));
                // Crooked blunt underbite snaggletooth sticking up from the mouth.
                pieces.Add(Attachment.Shape("ogre-tooth", NeckArt, SimplePolygon2D.Create([
                    new(.105f, -.145f), new(.175f, -.145f), new(.165f, -.045f), new(.125f, -.042f)]),
                    Paint(ice ? "#f4fbff" : "#fff3cf", .016f), -.16f).Transformed(frame));
                // Scraggly little tuft of hair on top of the big bald dome.
                pieces.Add(Attachment.Shape("ogre-tuft", NeckArt, SimplePolygon2D.Create([
                    new(-.08f, .26f), new(-.15f, .38f), new(-.04f, .32f), new(.01f, .42f),
                    new(.06f, .32f), new(.14f, .38f), new(.10f, .25f)]),
                    Paint(ice ? "#e8f4fc" : PersonHair.Brown, .024f), -.11f).Transformed(frame));
                break;
            }
            case GiantKind.Troll:
            case GiantKind.IceTroll:
            {
                var ice = kind == GiantKind.IceTroll;
                var frame = HeadAt("troll", new(.05f, .49f), 1.47f, 0, "grumpy");
                pieces.Add(Attachment.Shape("ear", NeckArt, SimplePolygon2D.Create([
                    new(-.19f, .08f), new(-.47f, .18f), new(-.35f, -.045f), new(-.19f, -.09f)]), flesh, -.1f).Transformed(frame));
                pieces.Add(Attachment.Shape("crest", NeckArt, SimplePolygon2D.Create([
                    new(-.22f, .2f), new(-.31f, .35f), new(-.15f, .29f), new(-.17f, .41f),
                    new(-.03f, .32f), new(.06f, .4f), new(.11f, .24f)]), Paint(ice ? "#78b8db" : "#596575", .025f), -.1f).Transformed(frame));
                foreach (var x in new[] { -.07f, .19f })
                {
                    pieces.Add(Attachment.Shape(x < 0 ? "left-tusk" : "right-tusk", NeckArt, SimplePolygon2D.Create([
                        new(x - .032f, -.16f), new(x + .032f, -.16f), new(x + .022f, -.034f)]),
                        Paint(ice ? "#f4fbff" : "#fff2c8", .014f), -.16f).Transformed(frame));
                }
                break;
            }
        }
        return pieces.ToImmutable();

        Similarity2D HeadAt(string name, Vector2f center, float scale, float tilt, string expression)
        {
            var frame = Similarity2D.FromAxis(center, Vector2f.FromAngle(tilt), scale: scale);
            pieces.Add(Attachment.Shape(name + "-neck", NeckArt, Capsule2.Create(default, center, .135f), flesh, .02f));
            pieces.Add(Attachment.Shape(name + "-head", NeckArt, Ellipse2D.Create(new(.28f, .29f)), flesh,
                -.12f, collision: contacts.Head).Transformed(frame));
            pieces.Add(Attachment.Graphic(name + "-face", NeckArt, PersonFace.Graphic(defaultExpression: expression),
                stateSlot: PersonFace.Slot).Transformed(frame));
            return frame;
        }
    }

    /// <summary>A ragged, patched giant tunic and belt fitted to the Jotun's wide round torso.</summary>
    public static Attachment TornShirt(MountId mount, float layer = -.02f) =>
        Attachment.Graphic("torn-shirt", mount, RenderGraphic.Group(
            // Main tattered tunic wrapping the round torso with a jagged torn bottom hem.
            RenderGraphic.Shape(SimplePolygon2D.Create([
                new(-.34f, 1.00f), new(-.08f, 1.09f), new(.22f, 1.08f), new(.44f, .96f),
                new(.57f, .76f), new(.61f, .48f), new(.56f, .18f), new(.50f, -.06f),
                new(.37f, .06f), new(.26f, -.14f), new(.12f, .01f), new(-.02f, -.16f),
                new(-.18f, .02f), new(-.33f, -.13f), new(-.46f, .00f), new(-.53f, .28f),
                new(-.54f, .58f), new(-.47f, .83f)]),
                Paint(JotunShirtColor, .045f), 0f, name: "torn-shirt/body"),
            // Darker cloth shadow along the back and lower edge.
            RenderGraphic.Shape(SimplePolygon2D.Create([
                new(-.34f, .96f), new(-.47f, .80f), new(-.52f, .56f), new(-.51f, .28f),
                new(-.44f, .04f), new(-.32f, -.09f), new(-.19f, .04f), new(-.28f, .36f),
                new(-.32f, .68f)]),
                Paint("#415262"), -.002f, name: "torn-shirt/shade"),
            // Stitched cloth patch on the chest.
            RenderGraphic.Shape(SimplePolygon2D.Create([
                new(-.22f, .60f), new(.02f, .64f), new(.05f, .42f), new(-.20f, .39f)]),
                Paint("#8a745b", .024f), -.004f, name: "torn-shirt/patch"),
            // Jagged tear on the belly showing a peek of skin.
            RenderGraphic.Shape(SimplePolygon2D.Create([
                new(.22f, .52f), new(.41f, .56f), new(.36f, .45f), new(.45f, .39f),
                new(.25f, .36f), new(.29f, .44f)]),
                Paint("#e9a57d", .022f), -.004f, name: "torn-shirt/tear"),
            // Thick worn leather belt and buckle across the lower gut.
            RenderGraphic.Shape(SimplePolygon2D.Create([
                new(-.51f, .24f), new(.56f, .24f), new(.54f, .11f), new(-.49f, .11f)]),
                Paint("#664531", .036f), -.008f, name: "torn-shirt/belt"),
            RenderGraphic.Shape(Rectangle2D.FromSize(.14f, .15f, new(.18f, .175f)),
                Paint("#cfa859", .026f), -.012f, name: "torn-shirt/buckle")),
            layer);
}
