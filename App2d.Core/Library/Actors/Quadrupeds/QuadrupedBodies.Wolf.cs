using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Quadrupeds.QuadrupedSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Quadrupeds;

public static partial class QuadrupedBodies
{
    /// <summary>One coat palette covers the legs, saddle, cheek markings and brush.</summary>
    public static ImmutableArray<Attachment> Wolf(QuadrupedContacts contacts = default,
        string coat = "#7b8da1", string dark = "#425369", string light = "#e7e2d5")
    {
        const string ink = "#202735";
        return Scaled(WolfScale,
        [
            .. Legs(coat, dark, LegStyle.LightPaw, contacts),
            Attachment.Shape("tail", TailToTailUp, SimplePolygon2D.Create([
                new(.11f, .12f), new(-.2f, .15f), new(-.5f, .035f), new(-.88f, -.25f),
                new(-1.16f, -.29f), new(-.97f, -.44f), new(-1.03f, -.49f), new(-.72f, -.5f),
                new(-.78f, -.56f), new(-.45f, -.47f), new(-.12f, -.19f), new(.12f, -.12f)]),
                Paint(dark, .035f, ink), .04f),
            Attachment.Shape("brush-tip", TailToTailUp, SimplePolygon2D.Create([
                new(-.68f, -.135f), new(-.88f, -.25f), new(-1.12f, -.3f), new(-.94f, -.44f),
                new(-.98f, -.47f), new(-.71f, -.48f), new(-.58f, -.38f), new(-.78f, -.36f)]),
                Paint(light), .03f),
            Attachment.Shape("body", BodyArt, SimplePolygon2D.Create([
                new(-.98f, -.1f), new(-.85f, .2f), new(-.68f, .29f), new(.21f, .32f), new(.59f, .44f),
                new(.88f, .18f), new(.83f, -.19f), new(.56f, -.4f), new(.31f, -.41f),
                new(-.26f, -.25f), new(-.72f, -.33f)]), Paint(coat, .035f, ink), collision: contacts.Torso),
            Attachment.Shape("saddle", BodyArt, SimplePolygon2D.Create([
                new(-.85f, .19f), new(-.67f, .28f), new(.24f, .31f), new(.58f, .42f), new(.34f, .08f),
                new(.1f, -.04f), new(.15f, .06f), new(-.2f, -.02f), new(-.12f, .08f), new(-.56f, .09f)]),
                Paint(dark), -.02f),
            Attachment.Shape("haunch", BodyArt, Ellipse2D.Create(new(.205f, .18f), new(-.68f, -.115f)),
                Paint(coat), -.11f),
            Attachment.Shape("ruff", BodyArt, SimplePolygon2D.Create([
                new(.09f, .26f), new(.31f, .48f), new(.27f, .39f), new(.66f, .61f),
                new(.91f, .5f), new(1.11f, .06f), new(1.01f, -.23f), new(.96f, -.13f),
                new(.77f, -.45f), new(.72f, -.31f), new(.52f, -.45f), new(.32f, -.19f)]),
                Paint(dark, .031f, ink), -.14f, collision: contacts.Shoulders),
            Attachment.Shape("bib", BodyArt, SimplePolygon2D.Create([
                new(.47f, .18f), new(.97f, .14f), new(.98f, -.14f), new(.95f, -.07f),
                new(.78f, -.385f), new(.71f, -.24f), new(.62f, -.32f), new(.56f, -.1f), new(.41f, -.15f)]),
                Paint(light), -.15f),
            Attachment.Shape("far-ear", HeadArt, SimplePolygon2D.Create([
                new(-.12f, .2f), new(.16f, .56f), new(.19f, .15f)]), Paint(dark, .03f, ink), -.17f),
            Attachment.Shape("jaw", JawArt, SimplePolygon2D.Create([
                new(-.06f, .05f), new(.465f, -.016f), new(.4f, -.115f), new(.17f, -.15f), new(-.09f, -.09f)]),
                Paint(light, .035f, ink), -.19f, collision: contacts.Jaw.Mask, collisionGroup: contacts.Jaw.Group),
            Attachment.Shape("lower-fang", JawArt, SimplePolygon2D.Create([
                new(.29f, -.035f), new(.356f, .075f), new(.37f, -.03f)]), Paint("#fffaf0", .015f, ink), -.2f),
            Attachment.Shape("head", HeadArt, SimplePolygon2D.Create([
                new(-.42f, -.04f), new(-.27f, .25f), new(-.02f, .365f), new(.245f, .26f),
                new(.37f, .08f), new(.28f, -.15f), new(.035f, -.265f), new(-.32f, -.24f), new(-.22f, -.14f)]),
                Paint(coat, .035f, ink), -.21f, collision: contacts.Head.Mask, collisionGroup: contacts.Head.Group),
            Attachment.Shape("near-ear", HeadArt, SimplePolygon2D.Create([
                new(-.295f, .15f), new(-.27f, .59f), new(-.165f, .515f), new(.015f, .235f)]),
                Paint(dark, .035f, ink), -.22f),
            Attachment.Shape("ear-inner", HeadArt, SimplePolygon2D.Create([
                new(-.245f, .233f), new(-.235f, .465f), new(-.09f, .265f)]), Paint("#bb8580"), -.23f),
            Attachment.Shape("muzzle", HeadArt, SimplePolygon2D.Create([
                new(-.22f, .018f), new(.015f, -.015f), new(.17f, .075f), new(.34f, .067f),
                new(.65f, .016f), new(.585f, -.115f), new(.225f, -.085f), new(.03f, -.24f), new(-.255f, -.204f),
                new(-.13f, -.13f)]), Paint(light, .022f, ink), -.24f, collision: contacts.Muzzle),
            Attachment.Shape("nose", HeadArt, SimplePolygon2D.Create([
                new(.53f, .04f), new(.675f, .045f), new(.644f, -.036f), new(.573f, -.074f)]), Paint(ink), -.25f),
            Attachment.Shape("fang", HeadArt, SimplePolygon2D.Create([
                new(.433f, -.084f), new(.517f, -.09f), new(.475f, -.206f)]), Paint("#fffaf0", .016f, ink), -.26f),
            Attachment.Shape("eye", HeadArt, Ellipse2D.Create(new(.081f, .057f), new(.18f, .125f)),
                Paint("#ffbc43", .02f, ink), -.25f),
            Attachment.Shape("pupil", HeadArt, Ellipse2D.Create(new(.022f, .044f), new(.207f, .13f)), Paint(ink), -.26f),
            Attachment.Shape("brow", HeadArt, SimplePolygon2D.Create([
                new(-.08f, .285f), new(.28f, .147f), new(.25f, .104f), new(.047f, .17f)]), Paint(ink), -.27f),
        ]);
    }
}
