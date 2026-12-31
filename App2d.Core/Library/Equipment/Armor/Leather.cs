using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using static App2d.Core.Library.Art;
using static App2d.Core.Library.Equipment.Armor.ArmorParts;

namespace App2d.Core.Library.Equipment.Armor;

public sealed partial record ArmorSet
{
    public static ArmorSet Leather { get; } = new("leather", "Leather",
        Fill: "#aa693d", Shadow: "#70432a", Ink: "#3e291f")
    {
        Head = new("leather-cap", "Leather cap", false, LeatherCap),
    };

    private static RenderGraphic LeatherCap(bool behind) => Leather.Cap(behind);

    // Both caps use the same crown, leather band and short cheek flap.
    private RenderGraphic Cap(bool behind)
    {
        Vector2f[] hem = behind
            ? [new(.318f, -.22f), new(.22f, -.295f), new(-.16f, -.304f)]
            : [new(.263f, .141f), new(.03f, .164f), new(-.118f, .14f), new(-.157f, .057f),
                new(-.139f, -.104f), new(-.196f, -.148f), new(-.22f, -.26f)];
        var cap = SimplePolygon2D.Create([
            new(-.31f, -.278f), new(-.328f, .014f), new(-.296f, .17f), new(-.21f, .278f),
            new(-.085f, .335f), new(.074f, .339f), new(.199f, .297f), new(.274f, .235f),
            new(.306f, .162f), .. hem]);
        return RenderGraphic.Group(
            Panel(cap, -.14f, [Shade(new(-.35f, .28f), new(-.221f, .3f), new(-.235f, -.32f), new(-.36f, -.32f))]),
            Line(Shadow, -.142f, .036f, new(-.291f, .135f), new(-.098f, .181f), new(.057f, .193f), new(.272f, .17f)),
            Line(Ink, -.144f, .012f, new(-.305f, .11f), new(-.108f, .155f), new(.052f, .17f), new(.27f, .15f)),
            Oval("#e2b478", -.145f, -.221f, .054f, .023f, .023f));
    }
}
