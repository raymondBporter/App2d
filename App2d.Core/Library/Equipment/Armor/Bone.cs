using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Equipment.Armor.ArmorParts;

namespace App2d.Core.Library.Equipment.Armor;

public sealed partial record ArmorSet
{
    public static ArmorSet Bone { get; } = new("bone", "Bone",
        Fill: "#f4e5bf", Shadow: "#b4a17e", Ink: "#302b35")
    {
        Head = new("bone-helmet", "Bone skull helm", true, Skull),
        CustomPart = BonePart,
    };

    private static RenderGraphic Skull(bool behind)
    {
        var skull = SimplePolygon2D.Create([
            new(-.33f, -.03f), new(-.345f, .098f), new(-.302f, .225f), new(-.209f, .321f),
            new(-.095f, .363f), new(.076f, .368f), new(.212f, .325f), new(.314f, .22f),
            new(.351f, .086f), new(.328f, -.021f), new(.302f, -.064f), new(.317f, -.119f),
            new(.221f, -.183f), new(.207f, -.293f), new(.145f, -.335f), new(-.081f, -.328f),
            new(-.154f, -.285f), new(-.174f, -.18f), new(-.279f, -.142f)]);
        var crown = Bone.Panel(skull, -.141f, [
            Shade(new(-.395f, .288f), new(-.199f, .332f), new(-.241f, .026f), new(-.387f, -.138f)),
            Shade(new(-.36f, .061f), new(-.11f, -.16f), new(-.061f, -.35f), new(-.355f, -.344f))]);
        var lining = Oval(Bone.Ink, -.139f, 0, 0, .31f, .32f);
        var crack = Line(Bone.Shadow, -.143f, .014f, new(-.052f, .35f), new(-.012f, .286f),
            new(-.063f, .261f), new(-.025f, .196f));
        if (behind) return RenderGraphic.Group(lining, crown, crack);

        const string socket = "#221f2a", glow = "#74e7cc";
        return RenderGraphic.Group(lining, crown, crack,
            Polygon(socket, -.144f, new(-.202f, .128f), new(-.139f, .156f), new(-.008f, .082f),
                new(-.012f, .006f), new(-.087f, -.047f), new(-.184f, -.025f), new(-.221f, .043f)),
            Polygon(socket, -.144f, new(.097f, .081f), new(.257f, .147f), new(.291f, .115f),
                new(.282f, .015f), new(.222f, -.038f), new(.135f, -.023f), new(.097f, .023f)),
            Oval(glow, -.146f, -.087f, .047f, .022f, .028f),
            Oval(glow, -.146f, .219f, .047f, .021f, .028f),
            Polygon(socket, -.144f, new(.047f, .009f), new(.105f, -.103f), new(.079f, -.127f),
                new(.043f, -.105f), new(.009f, -.123f), new(-.014f, -.1f)),
            Line(Bone.Shadow, -.144f, .022f, new(-.215f, -.085f), new(-.13f, -.13f), new(-.106f, -.201f)),
            Line(Bone.Shadow, -.144f, .022f, new(.285f, -.088f), new(.207f, -.134f), new(.185f, -.196f)),
            Line(socket, -.146f, .021f, new(-.128f, -.192f), new(-.045f, -.218f), new(.117f, -.223f), new(.196f, -.195f)),
            Line(socket, -.146f, .015f, new(-.069f, -.17f), new(-.073f, -.259f)),
            Line(socket, -.146f, .015f, new(.006f, -.179f), new(.003f, -.273f)),
            Line(socket, -.146f, .015f, new(.08f, -.178f), new(.083f, -.274f)),
            Line(socket, -.146f, .015f, new(.151f, -.166f), new(.155f, -.25f)));
    }

    private static RenderGraphic BonePart(string part, float layer)
    {
        var (ivory, shade, dark) = (Bone.Fill, Bone.Shadow, Bone.Ink);
        var art = part switch
        {
            "cuirass" => RibCage(),
            "fauld" => RenderGraphic.Group(
                Polygon(shade, 0, new(-.201f, .118f), new(0, .08f), new(.203f, .116f), new(.15f, -.064f),
                    new(.061f, -.106f), new(-.065f, -.106f), new(-.172f, -.054f)),
                Line(ivory, -.002f, .06f, new(-.177f, .097f), new(-.078f, .047f), new(.004f, -.056f),
                    new(.083f, .048f), new(.18f, .094f)),
                Oval(dark, -.004f, -.103f, -.019f, .039f, .03f), Oval(dark, -.004f, .105f, -.019f, .039f, .03f)),
            "pauldron" => RenderGraphic.Group(
                Oval(dark, 0, 0, 0, .112f, .112f), Oval(shade, -.002f, 0, 0, .102f, .102f),
                Oval(ivory, -.004f, .012f, .028f, .087f, .074f)),
            "rerebrace" => LongBone(.321f, false),
            "vambrace" => LongBone(.33f, true),
            "cuisse" => LongBone(.397f, false),
            "greave" => LongBone(.395f, true),
            "gauntlet" => RenderGraphic.Group(
                Oval(dark, 0, 0, -.012f, .069f, .083f),
                Line(shade, -.002f, .038f, new(-.052f, .047f), new(.05f, .047f)),
                Line(ivory, -.004f, .023f, new(-.039f, .027f), new(-.044f, -.041f)),
                Line(ivory, -.004f, .023f, new(-.005f, .027f), new(-.008f, -.062f)),
                Line(ivory, -.004f, .023f, new(.029f, .027f), new(.028f, -.051f))),
            "gorget" => RenderGraphic.Group(
                Oval(dark, 0, 0, .052f, .073f, .108f),
                Oval(shade, -.002f, 0, -.004f, .098f, .028f),
                Oval(ivory, -.002f, 0, .056f, .078f, .024f),
                Oval(ivory, -.002f, 0, .115f, .065f, .024f)),
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "Unknown bone armor part."),
        };
        return art.WithLayerOffset(layer);
    }

    private static RenderGraphic RibCage()
    {
        var ribs = new List<RenderGraphic>
        {
            Polygon(Bone.Ink, 0, new(-.188f, .023f), new(-.158f, .57f), new(-.102f, .656f),
                new(.12f, .656f), new(.178f, .554f), new(.186f, .023f)),
            Line(Bone.Shadow, -.002f, .054f, new(.03f, .076f), new(.049f, .584f)),
            Line(Bone.Fill, -.004f, .049f, new(-.137f, .572f), new(.036f, .527f), new(.148f, .579f)),
        };
        for (var i = 0; i < 4; i++)
        {
            var y = .46f - i * .086f;
            var half = .18f - .011f * i;
            ribs.Add(Line(Bone.Fill, -.004f, .036f, new(-half, y - .046f), new(-half * .57f, y + .008f),
                new(.043f, y - .031f), new(half * .78f, y + .007f), new(half, y - .045f)));
        }
        ribs.Add(Line(Bone.Fill, -.006f, .049f, new(.041f, .543f), new(.041f, .269f)));
        return RenderGraphic.Group([.. ribs]);
    }

    // A single long bone above the joint and two thinner bones below it.
    private static RenderGraphic LongBone(float length, bool split) =>
        RenderGraphic.Group(
            Line(Bone.Ink, 0, .093f, new(0, .026f), new(0, length - .026f)),
            Line(Bone.Fill, -.002f, split ? .032f : .059f, new(split ? -.025f : 0, .032f), new(0, length - .031f)),
            split ? Line(Bone.Shadow, -.002f, .024f, new(.022f, .043f), new(.033f, length - .05f)) : RenderGraphic.Empty,
            Oval(Bone.Shadow, -.004f, 0, .02f, .062f, .04f),
            Oval(Bone.Fill, -.006f, -.016f, .029f, .039f, .038f),
            Oval(Bone.Fill, -.004f, 0, length - .016f, .057f, .035f));
}
