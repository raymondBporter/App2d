using App2d.Core.Library.Equipment.Armor;
using App2d.Views.Hero;

namespace App2d.Tests.Characters;

internal static class TestArmor
{
    public static void EquipSet(Wardrobe wardrobe, string set)
    {
        if (ArmorSet.All.Single(armor => armor.Id == set).Head is { } head) Equip(head.Id);
        foreach (var part in new[] { "neck", "body", "arms", "gloves", "legs" }) Equip($"{set}-{part}");

        void Equip(string id)
        {
            var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == id);
            Assert.True(wardrobe.Equipment.Equip(cell), id);
        }
    }
}
