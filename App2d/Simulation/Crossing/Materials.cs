namespace App2d.Simulation.Crossing;

public enum Material : byte
{
    Flesh, Hide, Wood, Rope, Leaf, Stone, Iron, Copper, Glass, Powder,
    Ice, Water, Soil, Cloth, Gold, Bone, Air
}

/// <summary>Reference mass is in game kilograms. Buoyancy is displaced water mass / body mass at full immersion.
/// Friction, conductivity and flammability are ratios. Temperature is in degrees Celsius.</summary>
public readonly record struct MaterialProfile(Material Kind, float Mass, float Friction, float Buoyancy,
    float Conductivity, float Temperature, float Flammability, float Durability)
{
    public float Weight => Mass * 9.81f;
    public float BuoyantAcceleration(float immersion) => Math.Clamp(immersion, 0, 1) * Buoyancy - 1;
    public MaterialProfile Scaled(float volume) => this with { Mass = Mass * Math.Clamp(volume, .01f, 1000) };
}

/// <summary>Shared by props, terrain, equipment, wildlife, people and cargo. Constants are gameplay values.</summary>
public static class Materials
{
    public static MaterialProfile Get(Material kind) => kind switch
    {
        Material.Flesh  => new(kind, 72, .53f, 1.03f, .48f, 37, .09f, 50),
        Material.Hide   => new(kind, 14, .66f, 1.16f, .15f, 20, .39f, 38),
        Material.Wood   => new(kind, 19, .55f, 1.95f, .04f, 20, .74f, 42),
        Material.Rope   => new(kind, 3, .81f, 1.51f, .03f, 20, .86f, 14),
        Material.Leaf   => new(kind, .3f, .63f, 3.4f, .08f, 20, .92f, 5),
        Material.Stone  => new(kind, 70, .69f, .39f, .08f, 17, 0, 115),
        Material.Iron   => new(kind, 95, .31f, .13f, .92f, 19, 0, 175),
        Material.Copper => new(kind, 58, .35f, .11f, 1, 19, 0, 105),
        Material.Glass  => new(kind, 8, .24f, .41f, .02f, 20, 0, 9),
        Material.Powder => new(kind, 24, .58f, 1.22f, .12f, 20, 1, 22),
        Material.Ice    => new(kind, 36, .025f, 1.09f, .08f, -8, 0, 31),
        Material.Water  => new(kind, 42, .11f, 1, .81f, 12, 0, 90),
        Material.Soil   => new(kind, 59, .87f, .59f, .27f, 18, 0, 60),
        Material.Cloth  => new(kind, 2, .76f, 1.45f, .02f, 20, .89f, 13),
        Material.Gold   => new(kind, 128, .34f, .052f, .96f, 19, 0, 88),
        Material.Bone   => new(kind, 10, .51f, .54f, .09f, 20, .08f, 55),
        Material.Air    => new(kind, .04f, 0, 4, .01f, 20, 0, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    /// <summary>Fallback for content identified by an existing level, item or roster key.</summary>
    public static MaterialProfile For(string key)
    {
        var k = key.ToLowerInvariant();
        bool Has(string token) => k.Contains(token, StringComparison.Ordinal);
        if (Has("coin") || Has("gold")) return Get(Material.Gold);
        if (Has("rope") || Has("vine")) return Get(Material.Rope);
        if (Has("water") || Has("river") || Has("lake")) return Get(Material.Water);
        if (Has("ice") || Has("snow")) return Get(Material.Ice);
        if (Has("copper") || Has("wire")) return Get(Material.Copper);
        if (Has("powder") || Has("bomb")) return Get(Material.Powder);
        if (Has("leaf") || Has("grass") || Has("herb")) return Get(Material.Leaf);
        if (Has("potion") || Has("glass")) return Get(Material.Glass);
        if (Has("cloth") || Has("cape") || Has("wool")) return Get(Material.Cloth);
        if (Has("hide") || Has("leather")) return Get(Material.Hide);
        if (Has("skeleton") || Has("bone")) return Get(Material.Bone);
        if (Has("tree") || Has("wood") || Has("plank") || Has("chest") || Has("log") || Has("timber") ||
            Has("cart") || Has("bridge") || Has("barrel") || Has("crate") || Has("gate") || Has("bow") ||
            Has("house") || Has("ladder") || Has("arrow") || Has("door") || Has("pen-")) return Get(Material.Wood);
        if (Has("ore") || Has("ingot") || Has("iron") || Has("metal") || Has("armor") || Has("armour") ||
            Has("sword") || Has("axe") || Has("hammer") || Has("shield") || Has("spear") || Has("trap")) return Get(Material.Iron);
        if (Has("ground") || Has("mud") || Has("soil") || Has("dirt") || Has("sand")) return Get(Material.Soil);
        if (Has("boulder") || Has("wall") || Has("stone") || k == "rock" || Has("tile") || Has("ledge")) return Get(Material.Stone);
        if (Has("air-") || Has("wind")) return Get(Material.Air);
        if (Has("calf") || Has("baby")) return Get(Material.Flesh).Scaled(.65f);
        if (Has("horse") || Has("mount")) return Get(Material.Flesh).Scaled(5);
        if (Has("triceratops") || Has("adult")) return Get(Material.Flesh).Scaled(12);
        return Get(Material.Flesh);
    }
}
