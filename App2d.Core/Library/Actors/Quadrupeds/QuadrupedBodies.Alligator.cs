using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Quadrupeds.QuadrupedSkeleton;
using static App2d.Core.Rendering.Paints;

namespace App2d.Core.Library.Actors.Quadrupeds;

public static partial class QuadrupedBodies
{
    public static ImmutableArray<Attachment> Alligator(QuadrupedContacts contacts = default)
    {
        const string ink = "#132b29", hide = "#538747", shade = "#27563e", light = "#96b853", belly = "#e2c975";
        return Scaled(AlligatorScale,
        [
            .. Legs(hide, shade, LegStyle.HeavyPaw, contacts),
            Attachment.Shape("tail", TailToTailUp, SimplePolygon2D.Create([
                new(.31f, .31f), new(-.14f, .26f), new(-.39f, .15f), new(-.74f, -.12f),
                new(-1.05f, -.28f), new(-1.41f, -.34f), new(-1.73f, -.3f), new(-2.01f, -.15f),
                new(-1.84f, -.4f), new(-1.59f, -.55f), new(-1.19f, -.63f), new(-.72f, -.61f),
                new(-.28f, -.48f), new(.22f, -.38f)]), Paint(hide, .04f, ink), .09f, collision: contacts.Torso),
            Attachment.Shape("tail-bands", TailToTailUp, SimplePolygon2D.Create([
                new(-1.94f, -.22f), new(-1.71f, -.31f), new(-1.43f, -.35f), new(-1.05f, -.29f),
                new(-.74f, -.12f), new(-.39f, .15f), new(-.14f, .26f), new(.04f, .14f),
                new(-.32f, -.29f), new(-.3f, -.04f), new(-.59f, -.2f), new(-.69f, -.5f),
                new(-.77f, -.27f), new(-1.01f, -.39f), new(-1.15f, -.59f), new(-1.18f, -.41f),
                new(-1.44f, -.44f), new(-1.54f, -.52f), new(-1.56f, -.4f), new(-1.76f, -.38f)]),
                Paint(shade), .08f),
            Attachment.Shape("tail-ridge", TailToTailUp, SimplePolygon2D.Create([
                new(-1.43f, -.34f), new(-1.2f, -.22f), new(-1.12f, -.27f), new(-.97f, -.09f),
                new(-.86f, -.15f), new(-.74f, .06f), new(-.6f, .015f), new(-.54f, .23f),
                new(-.38f, .18f), new(-.27f, .36f), new(-.04f, .23f), new(-.37f, .1f),
                new(-.79f, -.22f), new(-1.12f, -.35f)]), Paint(light, .025f, ink), .07f),

            // The deep belly conceals the upper legs while keeping the back at sword height.
            Attachment.Shape("body", BodyArt, SimplePolygon2D.Create([
                new(-1.14f, .01f), new(-.91f, .33f), new(-.58f, .46f), new(.2f, .5f),
                new(.91f, .39f), new(1.17f, .03f), new(1.02f, -.38f), new(.6f, -.55f),
                new(.1f, -.61f), new(-.52f, -.57f), new(-.95f, -.39f)]), Paint(hide, .04f, ink), collision: contacts.Torso),
            Attachment.Shape("belly", BodyArt, SimplePolygon2D.Create([
                new(-.93f, -.26f), new(-.52f, -.36f), new(.13f, -.39f), new(.74f, -.29f),
                new(1.07f, -.13f), new(1f, -.36f), new(.6f, -.53f), new(.1f, -.59f),
                new(-.52f, -.55f), new(-.92f, -.38f)]), Paint(belly), -.02f),
            .. Enumerable.Range(0, 4).Select(i => BellySeam(i, -.33f + .22f * i)),
            .. Enumerable.Range(0, 6).Select(i => Scute(i, -.92f + .285f * i, .45f - .14f * MathF.Pow(i / 3f - 1, 2))),
            Attachment.Shape("flank", BodyArt, SimplePolygon2D.Create([
                new(-.98f, .14f), new(-.4f, .26f), new(.31f, .25f), new(.84f, .12f),
                new(.59f, .03f), new(.41f, .11f), new(.27f, -.04f), new(.08f, .09f),
                new(-.08f, -.07f), new(-.25f, .08f), new(-.46f, -.06f), new(-.62f, .04f)]), Paint(shade), -.06f),
            .. Enumerable.Range(0, 3).Select(i => ScaleMark(i, -.27f + .33f * i, i == 1 ? -.22f : -.14f)),
            Attachment.Shape("haunch", BodyArt, Ellipse2D.Create(new(.29f, .255f), new(-.7f, -.23f)),
                Paint(shade, .035f, ink), -.14f),
            Attachment.Shape("hip", BodyArt, Ellipse2D.Create(new(.24f, .175f), new(-.65f, -.19f)), Paint(hide), -.15f),

            Attachment.Shape("jaw", JawArt, SimplePolygon2D.Create([
                new(-.24f, .12f), new(.43f, .03f), new(.89f, .02f), new(1.34f, .045f),
                new(1.29f, -.105f), new(1.14f, -.18f), new(.53f, -.23f), new(.22f, -.32f),
                new(-.13f, -.3f), new(-.32f, -.16f)]), Paint(belly, .04f, ink), -.18f,
                collision: contacts.Jaw.Mask, collisionGroup: contacts.Jaw.Group),
            Attachment.Shape("gum", JawArt, SimplePolygon2D.Create([
                new(-.1f, .01f), new(1.32f, .036f), new(1.25f, -.05f), new(.55f, -.09f),
                new(.15f, -.14f)]), Paint("#8a3936"), -.19f),
            .. Enumerable.Range(0, 5).Select(i => LowerTooth(i, .32f + .21f * i)),
            Attachment.Shape("head", HeadArt, SimplePolygon2D.Create([
                new(-.51f, .04f), new(-.36f, .22f), new(-.09f, .28f), new(.04f, .43f),
                new(.23f, .46f), new(.35f, .36f), new(.43f, .21f), new(.64f, .15f),
                new(1.14f, .13f), new(1.26f, .23f), new(1.43f, .21f), new(1.52f, .1f),
                new(1.51f, -.03f), new(1.39f, -.1f), new(.87f, -.105f), new(.57f, -.07f),
                new(.26f, -.12f), new(.08f, -.25f), new(-.22f, -.31f), new(-.46f, -.19f)]),
                Paint(hide, .04f, ink), -.21f, collision: contacts.Head.Mask),
            Attachment.Shape("cheek", HeadArt, SimplePolygon2D.Create([
                new(-.44f, .02f), new(-.19f, .09f), new(.09f, .03f), new(.35f, .04f),
                new(.14f, -.07f), new(-.04f, -.21f), new(-.25f, -.23f)]), Paint(shade), -.22f),
            Attachment.Shape("snout", HeadArt, SimplePolygon2D.Create([
                new(.33f, .18f), new(.67f, .125f), new(1.15f, .11f), new(1.28f, .2f),
                new(1.42f, .185f), new(1.49f, .09f), new(1.27f, .07f), new(1.15f, .025f),
                new(.66f, .045f)]), Paint(light), -.23f),
            Attachment.Shape("nostril", HeadArt, Ellipse2D.Create(new(.061f, .045f), new(1.36f, .126f)), Paint(ink), -.24f),
            Attachment.Shape("eye", HeadArt, Ellipse2D.Create(new(.125f, .1f), new(.2f, .243f)),
                Paint("#ffca36", .035f, ink), -.24f),
            Attachment.Shape("pupil", HeadArt, Ellipse2D.Create(new(.029f, .082f), new(.237f, .242f)), Paint(ink), -.25f),
            Attachment.Shape("brow", HeadArt, SimplePolygon2D.Create([
                new(-.16f, .28f), new(.06f, .41f), new(.22f, .39f), new(.39f, .205f),
                new(.13f, .294f)]), Paint(light, .025f, ink), -.26f),
            .. Enumerable.Range(0, 7).Select(i => UpperTooth(i, .35f + .167f * i, i is 1 or 5 ? .18f : .115f)),
        ]);

        static Attachment Scute(int i, float x, float y) =>
            Attachment.Shape($"scute-{i}", BodyArt, SimplePolygon2D.Create([
                new(x - .075f, y + .115f), new(x + .085f, y + .155f), new(x + .29f, y),
                new(x + .18f, y - .14f), new(x + .016f, y - .106f)]), Paint(light, .032f, shade), -.04f);

        static Attachment ScaleMark(int i, float x, float y) =>
            Attachment.Shape($"scale-{i}", BodyArt, SimplePolygon2D.Create([
                new(x - .086f, y), new(x, y + .045f), new(x + .08f, y), new(x, y - .064f)]), Paint(light), -.07f);

        static Attachment BellySeam(int i, float x) =>
            Attachment.Shape($"belly-seam-{i}", BodyArt, SimplePolygon2D.Create([
                new(x - .04f, -.39f), new(x, -.39f), new(x + .025f, -.56f)]), Paint("#ae8846"), -.03f);

        static Attachment LowerTooth(int i, float x) =>
            Attachment.Shape($"lower-tooth-{i}", JawArt, SimplePolygon2D.Create([
                new(x - .05f, -.025f), new(x + .006f, .092f), new(x + .043f, -.025f)]),
                Paint(Ivory, .017f, ink), -.2f);

        static Attachment UpperTooth(int i, float x, float length) =>
            Attachment.Shape($"tooth-{i}", HeadArt, SimplePolygon2D.Create([
                new(x - .055f, -.086f), new(x + .059f, -.086f), new(x - .015f, -.086f - length)]),
                Paint(Ivory, .018f, ink), -.27f);
    }
}
