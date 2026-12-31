namespace App2d.Core.Library.Equipment.Armor;

public sealed partial record ArmorSet
{
    public static ArmorSet Ringmail { get; } = new("ringmail", "Ringmail",
        Fill: "#917155", Shadow: "#594233", Ink: "#392e26")
    {
        Mark = new("#e0b774", Pitch: .10f, Radius: .04f, Hole: .026f),
    };
}
