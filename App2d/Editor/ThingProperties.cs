using System.ComponentModel;

namespace App2d.Editor;

internal sealed class ThingDefinitionProperties
{
    [Category("Definition"), DisplayName("Name"), Description("Name shown in this level's thing palette.")]
    public string Name { get; set; } = "New definition";

    public static ThingDefinitionProperties From(ThingDefinition record) =>
        new()
        {
            Name = record.Name
        };
}

internal class PlacedThingProperties
{
    public PlacedThingProperties() { }

    protected PlacedThingProperties(PlacedThing record)
    {
        Name = record.Name;
        Enabled = record.Enabled;
        PositionX = record.X;
        PositionY = record.Y;
        Asset = record.Asset;
    }

    [Category("Thing"), DisplayName("Name"), Description("Optional name for this placed instance.")]
    public string? Name { get; set; }

    [Category("Thing"), DisplayName("Enabled")]
    public bool Enabled { get; set; } = true;

    [Category("Transform"), DisplayName("Position X")]
    public float PositionX { get; set; }

    [Category("Transform"), DisplayName("Position Y")]
    public float PositionY { get; set; }

    [Category("Thing"), DisplayName("Asset"), ReadOnly(true), Description("The object file this thing places; change it on the definition.")]
    public string? Asset { get; set; }

    public static PlacedThingProperties From(PlacedThing record) =>
        ThingTypes.Require(record.TypeKey).IsObject ? new PlacedObjectProperties(record) : new PlacedThingProperties(record);
}

internal sealed class PlacedObjectProperties(PlacedThing record) : PlacedThingProperties(record)
{
    [Browsable(false)]
    public float Rotation { get; private set; } = record.Rotation;

    [Category("Transform"), DisplayName("Rotation (degrees)"), Description("Counter-clockwise rotation of the object and its motion path about the placement origin.")]
    public float RotationDegrees
    {
        get => float.RadiansToDegrees(Rotation);
        set => Rotation = float.DegreesToRadians(value);
    }
}
