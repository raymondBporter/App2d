using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Equipment.Armor.ArmorParts;

namespace App2d.Core.Library.Equipment.Armor;

/// <summary>Helmets that can be worn independently of the armor sets.</summary>
public static class ExtraHelmets
{
    public static ImmutableArray<Headgear> All { get; } =
    [
        new("bascinet", "Bascinet", true, Bascinet),
        new("norse-helmet", "Norse helmet", false, Norse),
        new("helmet", "Helmet", false, Helmet),
        new("close-helmet", "Close helmet", true, CloseHelmet),
    ];

    private const string Dark = "#1b2738", Light = "#e2edf2", Brass = "#d5a451";
    private static ArmorSet Steel => ArmorSet.Platemail;

    private static RenderGraphic Bascinet(bool behind)
    {
        var shell = SimplePolygon2D.Create([
            new(-.325f, -.214f), new(-.317f, .126f), new(-.28f, .222f), new(-.198f, .308f),
            new(-.09f, .36f), new(.002f, .37f), new(.109f, .352f), new(.215f, .295f),
            new(.285f, .21f), new(.319f, .107f), new(.342f, -.204f), new(.198f, -.304f),
            new(.047f, -.334f), new(-.178f, -.302f)]);
        var dome = Steel.Panel(shell, -.14f, [
            Shade(new(-.36f, -.35f), new(-.37f, .313f), new(-.079f, .361f), new(-.189f, -.35f)),
            Shade(new(-.35f, -.209f), new(.344f, -.276f), new(.344f, -.35f), new(-.35f, -.35f))]);
        if (behind) return dome;
        return RenderGraphic.Group(dome,
            Line(Light, -.142f, .021f, new(-.054f, .322f), new(.048f, .319f), new(.141f, .284f)),
            Line(Steel.Ink, -.142f, .018f, new(-.208f, .158f), new(.099f, .128f), new(.312f, .164f)),
            Polygon(Dark, -.143f, new(-.157f, .102f), new(.306f, .103f), new(.304f, .053f),
                new(.078f, .021f), new(-.146f, .048f)),
            Oval(Dark, -.143f, -.049f, -.046f, .022f, .022f),
            Oval(Dark, -.143f, .046f, -.067f, .022f, .022f),
            Oval(Dark, -.143f, .141f, -.067f, .022f, .022f),
            Oval(Dark, -.143f, .236f, -.046f, .022f, .022f),
            Oval(Dark, -.143f, .001f, -.137f, .022f, .022f),
            Oval(Dark, -.143f, .095f, -.153f, .022f, .022f),
            Oval(Dark, -.143f, .189f, -.137f, .022f, .022f));
    }

    private static RenderGraphic Norse(bool behind)
    {
        var crown = SimplePolygon2D.Create([
            new(-.386f, .04f), new(-.313f, .133f), new(-.26f, .253f), new(-.152f, .334f),
            new(-.008f, .399f), new(.144f, .347f), new(.244f, .273f), new(.307f, .161f),
            new(.375f, .11f), new(.332f, .092f), new(.111f, .156f), new(-.119f, .147f), new(-.29f, .043f)]);
        return RenderGraphic.Group(
            Steel.Panel(crown, -.14f, [Shade(new(-.398f, .004f), new(-.303f, .354f), new(-.038f, .412f), new(-.163f, .01f))]),
            Line(Steel.Ink, -.142f, .064f, new(-.337f, .08f), new(-.108f, .168f), new(.108f, .18f), new(.333f, .126f)),
            Line(Brass, -.143f, .041f, new(-.337f, .08f), new(-.108f, .168f), new(.108f, .18f), new(.333f, .126f)),
            Line(Brass, -.144f, .043f, new(-.009f, .391f), new(.039f, .297f), new(.062f, .181f)),
            behind ? RenderGraphic.Empty : Polygon(Paints.Paint(Brass, .012f), -.145f,
                new(.013f, .196f), new(.106f, .196f), new(.098f, .048f), new(.116f, -.022f),
                new(.065f, -.076f), new(.014f, -.032f), new(.03f, .045f)),
            Oval(Light, -.146f, .06f, .17f, .021f, .021f));
    }

    private static RenderGraphic Helmet(bool behind)
    {
        var bowl = SimplePolygon2D.Create([
            new(-.327f, .12f), new(-.297f, .207f), new(-.223f, .279f), new(-.112f, .334f),
            new(.018f, .35f), new(.141f, .327f), new(.242f, .275f), new(.302f, .207f),
            new(.324f, .137f), new(.127f, .154f), new(-.099f, .151f)]);
        return RenderGraphic.Group(
            Steel.Panel(bowl, -.14f, [Shade(new(-.34f, .04f), new(-.31f, .318f), new(-.042f, .361f), new(-.126f, .069f))]),
            Line(Steel.Ink, -.142f, .043f, new(-.32f, .126f), new(-.074f, .162f), new(.105f, .165f), new(.32f, .14f)),
            Line(Light, -.143f, .018f, new(-.038f, .302f), new(.054f, .298f), new(.131f, .272f)));
    }

    private static RenderGraphic CloseHelmet(bool behind)
    {
        var shell = RenderGraphic.Shape(Ellipse2D.Create(new(.333f, .356f)), Steel.Material, -.14f);
        var trim = Line(Steel.Shadow, -.142f, .04f, new(-.283f, .106f), new(-.277f, -.055f),
            new(-.225f, -.183f), new(-.127f, -.269f), new(-.016f, -.301f));
        if (behind) return RenderGraphic.Group(shell, trim);
        var visor = SimplePolygon2D.Create([
            new(-.213f, .053f), new(-.154f, .145f), new(-.009f, .19f), new(.173f, .194f),
            new(.319f, .165f), new(.352f, .123f), new(.308f, .081f), new(.334f, .031f),
            new(.39f, -.038f), new(.345f, -.122f), new(.259f, -.224f), new(.152f, -.283f),
            new(.059f, -.257f), new(-.04f, -.192f), new(-.112f, -.068f)]);
        return RenderGraphic.Group(shell, trim,
            Steel.Panel(visor, -.143f, [Shade(new(-.258f, .052f), new(.397f, -.07f), new(.338f, -.32f), new(-.095f, -.313f))]),
            Line(Light, -.145f, .02f, new(-.095f, .292f), new(.002f, .313f), new(.126f, .287f)),
            Line(Dark, -.146f, .053f, new(-.087f, .084f), new(.034f, .056f), new(.159f, .047f), new(.31f, .078f)),
            Line(Light, -.147f, .013f, new(.025f, -.106f), new(.151f, -.154f), new(.24f, -.155f), new(.321f, -.115f)),
            Oval(Dark, -.148f, -.18f, .066f, .061f, .061f),
            Oval(Brass, -.149f, -.18f, .066f, .036f, .036f));
    }
}
