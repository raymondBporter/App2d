using App2d.Core.Library.Materials;
using static App2d.Core.Library.Materials.MaterialProfiles;

namespace App2d.Simulation.Level;

internal static class ContentMaterials
{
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
