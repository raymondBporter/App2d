using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Quadrupeds.QuadrupedSkeleton;
using static App2d.Core.Library.Art;

namespace App2d.Core.Library.Actors.Quadrupeds;

public enum AnimalKind { Cat, Dog, Sheep, Goat, MountainGoat, Llama, Pig, Boar, Deer, Stag, Rabbit }

public static partial class QuadrupedBodies
{
    public static (Skeleton2D Skeleton, ImmutableArray<Attachment> Body) Animal(
        AnimalKind kind, float scale, QuadrupedContacts contacts)
    {
        var (coat, shade) = kind switch
        {
            AnimalKind.Cat => ("#ed974a", "#953f2c"),
            AnimalKind.Dog => ("#b97440", "#593629"),
            AnimalKind.Sheep => ("#faf3dc", "#52474b"),
            AnimalKind.Goat => ("#ce9b65", "#654334"),
            AnimalKind.MountainGoat => ("#eee9d9", "#706c75"),
            AnimalKind.Llama => ("#efc392", "#b17c57"),
            AnimalKind.Pig => ("#ffac9d", "#c46566"),
            AnimalKind.Boar => ("#845442", "#402f30"),
            AnimalKind.Rabbit => ("#b59a8c", "#685054"),
            _ => ("#c27a42", "#693e32"),
        };
        var boar = kind == AnimalKind.Boar;
        var deer = kind is AnimalKind.Deer or AnimalKind.Stag;
        var goat = kind is AnimalKind.Goat or AnimalKind.MountainGoat;
        var hoof = kind is not (AnimalKind.Cat or AnimalKind.Dog or AnimalKind.Rabbit);
        var neck = kind == AnimalKind.Llama ? .98f : deer ? .64f : .18f;
        var style = hoof ? LegStyle.Hoof : LegStyle.LightPaw;
        var parts = new List<Attachment>(Legs(kind == AnimalKind.Sheep ? shade : coat, shade, style, contacts));
        void Spot(string name, MountId mount, string color, float x, float y, float rx, float ry, float layer = -.18f) =>
            parts.Add(Attachment.Graphic(name, mount, Oval(color, layer, x, y, rx, ry)));
        void Stroke(string name, MountId mount, string color, float width, params ImmutableArray<Vector2f> points) =>
            parts.Add(Attachment.Graphic(name, mount, Line(color, -.21f, width, points)));

        if (kind == AnimalKind.Cat)
            Stroke("tail", TailToTailUp, coat, .096f, new(0, 0), new(-.43f, .19f), new(-.58f, .94f), new(-.84f, 1.04f));
        else if (kind == AnimalKind.Dog)
            Stroke("tail", TailToTailUp, coat, .125f, new(0, 0), new(-.46f, .29f), new(-.68f, .75f));
        else if (boar)
        {
            Stroke("tail", TailToTailUp, shade, .046f, new(0, .12f), new(-.32f, .02f), new(-.48f, -.35f));
            parts.Add(Attachment.Graphic("bristles", BodyArt, Polygon(shade, -.02f,
                new(-.74f, .32f), new(-.64f, .61f), new(-.39f, .51f), new(-.32f, .72f),
                new(-.08f, .59f), new(.04f, .81f), new(.28f, .61f), new(.47f, .76f), new(.83f, .28f))));
        }
        else if (kind == AnimalKind.Pig)
            Stroke("tail", TailToTailUp, shade, .058f, new(0, .06f), new(-.38f, .28f), new(-.28f, .4f), new(-.21f, .27f), new(-.5f, .19f));
        else
            Spot("tail", TailToTailUp, Ivory, -.2f, .14f, .19f, .17f, .02f);

        var depth = kind is AnimalKind.Pig or AnimalKind.Boar or AnimalKind.Rabbit ? .59f : deer ? .36f : .46f;
        parts.Add(Attachment.Shape("body", BodyArt, Ellipse2D.Create(new(.99f, depth)), Paint(coat, .04f, Outline), collision: contacts.Torso));
        if (neck > .2f)
            Stroke("neck", HeadArt, coat, .46f, new(-.4f, -neck), new(-.05f, 0));
        if (kind == AnimalKind.Sheep)
        {
            Spot("fleece", BodyArt, coat, 0, 0, .92f, .48f);
            for (int i = 0; i < 12; i++)
            {
                var angle = i * MathF.Tau / 12;
                Spot($"wool-{i}", BodyArt, coat, .82f * MathF.Cos(angle), .4f * MathF.Sin(angle), .3f, .29f);
            }
        }
        if (kind == AnimalKind.Cat || deer)
            for (int i = 0; i < 3; i++)
                Spot($"mark-{i}", BodyArt, deer ? Ivory : shade, -.51f + .3f * i, .21f, .068f, deer ? .055f : .19f);
        if (kind == AnimalKind.Dog)
            Stroke("collar", HeadArt, "#ca3235", .105f, new(-.38f, -.43f), new(-.53f, .17f));
        if (kind == AnimalKind.Rabbit)
            Spot("haunch", BodyArt, coat, -.55f, -.18f, .48f, .6f, -.24f);

        var face = kind == AnimalKind.Sheep ? shade : coat;
        parts.Add(Attachment.Shape("head", HeadArt, Ellipse2D.Create(new(.46f, .42f)),
            Paint(face, .036f, Outline), -.24f, collision: contacts.Head.Mask, collisionGroup: contacts.Head.Group));
        if (kind is AnimalKind.Cat or AnimalKind.Pig or AnimalKind.Boar)
            parts.Add(Attachment.Graphic("ears", HeadArt, Polygon(shade, -.26f,
                new(-.39f, .18f), new(-.36f, .69f), new(-.04f, .35f), new(.28f, .65f), new(.31f, .18f))));
        else if (kind is AnimalKind.Llama or AnimalKind.Rabbit)
        {
            var h = kind == AnimalKind.Rabbit ? 1.15f : .6f;
            Stroke("far-ear", HeadArt, shade, .14f, new(.01f, .3f), new(.08f, h));
            Stroke("ear", HeadArt, coat, .17f, new(-.2f, .23f), new(-.59f, h));
            Stroke("inner-ear", HeadArt, "#db8780", .08f, new(-.26f, .37f), new(-.56f, h - .05f));
        }
        else if (kind == AnimalKind.Dog)
            Spot("ear", HeadArt, shade, -.25f, -.03f, .21f, .42f, -.27f);
        else
            Spot("ear", HeadArt, shade, -.42f, .18f, .26f, .12f, -.27f);
        if (goat || kind == AnimalKind.Stag)
        {
            var horn = goat ? Ink : "#ffe3a8";
            Stroke("horn", HeadArt, horn, .09f, new(-.12f, .31f), new(-.22f, .76f), new(-.54f, 1.01f));
            Stroke("far-horn", HeadArt, horn, .075f, new(.11f, .29f), new(.05f, .72f), new(-.11f, .93f));
            if (goat)
                parts.Add(Attachment.Graphic("beard", HeadArt, Polygon(shade, -.26f,
                    new(-.04f, -.28f), new(.25f, -.32f), new(.03f, -.77f))));
            else
            {
                Stroke("tines", HeadArt, horn, .07f, new(-.26f, .66f), new(-.73f, .85f), new(-.85f, 1.23f));
                Stroke("fork", HeadArt, horn, .07f, new(.05f, .62f), new(.34f, .94f), new(.31f, 1.18f));
            }
        }
        var pink = kind == AnimalKind.Pig;
        var shortFace = kind is AnimalKind.Cat or AnimalKind.Rabbit;
        var x = shortFace ? .31f : .46f;
        Spot("muzzle", HeadArt, pink ? "#ed8e89" : boar ? shade : Ivory, x, -.15f, shortFace ? .18f : .29f, .18f, -.27f);
        if (boar)
        {
            parts.Add(Attachment.Graphic("tusk", HeadArt, Polygon(Paint(Ivory, .022f), -.32f,
                new(.24f, -.28f), new(.43f, -.29f), new(.57f, -.2f), new(.64f, .09f),
                new(.5f, -.08f), new(.31f, -.13f))));
        }
        Spot("nose", HeadArt, Ink, x + .13f, -.12f, .065f, .052f, -.29f);
        if (pink) Spot("nostril", HeadArt, Ink, x - .05f, -.12f, .047f, .052f, -.29f);
        Spot("eye", HeadArt, "#14131a", .18f, .05f, .082f, .088f, -.3f);
        Spot("glint", HeadArt, "#ffffff", .21f, .08f, .031f, .031f, -.31f);
        return (Build(scale, hoof, neck), Scaled(scale, [.. parts]));
    }
}
