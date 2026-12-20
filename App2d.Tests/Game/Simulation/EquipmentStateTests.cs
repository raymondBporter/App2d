using App2d.Simulation.Equipment;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class EquipmentStateTests
{
    [Fact]
    public void MovingItemsAndRejectingBadSwapsLeavesTheActiveLoadoutAlone()
    {
        var hat = new EquipmentItem("hat", EquipmentSlot.Head);
        var boots = new EquipmentItem("boots", EquipmentSlot.Legs);
        var equipment = new EquipmentState([hat, boots]);
        var changes = 0;
        equipment.LoadoutChanged += () => changes++;

        Assert.True(equipment.Move(0, 2));
        Assert.Same(hat, equipment.Inventory[2]);
        Assert.False(equipment.Equip(2, EquipmentSlot.Legs));
        Assert.False(equipment.Equip(-1));
        Assert.Equal(0, changes);

        Assert.True(equipment.Equip(2));
        Assert.False(equipment.Unequip(EquipmentSlot.Head, 1));
        Assert.Same(hat, equipment.Equipped(EquipmentSlot.Head));
        Assert.Same(boots, equipment.Inventory[1]);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void AutoEquipUsesAnEmptyHandBeforeReplacingAWeapon()
    {
        var sword = new EquipmentItem("sword", EquipmentSlot.LeftWeapon, WeaponId.Sword);
        var spear = new EquipmentItem("spear", EquipmentSlot.LeftWeapon, WeaponId.Spear);
        var equipment = new EquipmentState([spear], left: sword);

        Assert.True(equipment.Equip(0));
        Assert.Equal(new WeaponLoadout(WeaponId.Sword, WeaponId.Spear), equipment.Weapons);
        Assert.True(equipment.SwapEquipped(EquipmentSlot.LeftWeapon, EquipmentSlot.RightWeapon));
        Assert.Equal(new WeaponLoadout(WeaponId.Spear, WeaponId.Sword), equipment.Weapons);
        Assert.True(equipment.Unequip(EquipmentSlot.LeftWeapon));
        Assert.Same(spear, equipment.Inventory[0]);
        Assert.True(equipment.Weapons.Left.IsNone);
    }

    [Fact]
    public void StartingEquipmentIsIndependentAndEquippingAnExistingSpellSwapsItOnce()
    {
        var first = EquipmentCatalog.CreateStarting();
        var second = EquipmentCatalog.CreateStarting();
        var changes = 0;
        first.LoadoutChanged += () => changes++;

        Assert.True(first.EquipSpell(SpellLoadout.Starting[0], 2));
        Assert.Equal(SpellLoadout.Starting[2], first.Spells[0]);
        Assert.False(first.EquipSpell(first.Spells[2], 2));
        Assert.Equal(1, changes);
        Assert.True(first.Unequip(EquipmentSlot.LeftWeapon));
        Assert.Equal(WeaponLoadout.Starting, second.Weapons);
        Assert.Equal(SpellLoadout.Starting, second.Spells);
    }
}
