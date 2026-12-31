namespace App2d.Core.Library.Materials;

/// <summary>Reference values for simulation. Each caller can scale or adjust its own copy.</summary>
public static class MaterialProfiles
{
    public static MaterialProfile Get(Material kind) => kind switch
    {
        Material.Flesh => new(kind, 72, .53f, 1.03f, .48f, 37, .09f, 50),
        Material.Hide => new(kind, 14, .66f, 1.16f, .15f, 20, .39f, 38),
        Material.Wood => new(kind, 19, .55f, 1.95f, .04f, 20, .74f, 42),
        Material.Rope => new(kind, 3, .81f, 1.51f, .03f, 20, .86f, 14),
        Material.Leaf => new(kind, .3f, .63f, 3.4f, .08f, 20, .92f, 5),
        Material.Stone => new(kind, 70, .69f, .39f, .08f, 17, 0, 115),
        Material.Iron => new(kind, 95, .31f, .13f, .92f, 19, 0, 175),
        Material.Copper => new(kind, 58, .35f, .11f, 1, 19, 0, 105),
        Material.Glass => new(kind, 8, .24f, .41f, .02f, 20, 0, 9),
        Material.Powder => new(kind, 24, .58f, 1.22f, .12f, 20, 1, 22),
        Material.Ice => new(kind, 36, .025f, 1.09f, .08f, -8, 0, 31),
        Material.Water => new(kind, 42, .11f, 1, .81f, 12, 0, 90),
        Material.Soil => new(kind, 59, .87f, .59f, .27f, 18, 0, 60),
        Material.Cloth => new(kind, 2, .76f, 1.45f, .02f, 20, .89f, 13),
        Material.Gold => new(kind, 128, .34f, .052f, .96f, 19, 0, 88),
        Material.Bone => new(kind, 10, .51f, .54f, .09f, 20, .08f, 55),
        Material.Air => new(kind, .04f, 0, 4, .01f, 20, 0, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
