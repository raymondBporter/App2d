using App2d.Core.Rendering;

namespace App2d.Core.Library.Equipment.Armor;

public sealed partial record ArmorSet
{
    public static ArmorSet StuddedLeather { get; } = new("studded-leather", "Studded leather",
        Fill: "#70432e", Shadow: "#482b23", Ink: "#301f1b")
    {
        Head = new("studded-leather-cap", "Studded leather cap", false, StuddedCap),
        Mark = new("#f3c77c", Pitch: .12f, Radius: .018f),
    };

    private static RenderGraphic StuddedCap(bool behind) => StuddedLeather.Cap(behind);
}
