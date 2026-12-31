using App2d.Core.Library.Equipment.Armor;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;

namespace App2d.Cast;

/// <summary>Starting bag order and slot assignments, shared by new sessions and the equipment preview.</summary>
internal static class EquipmentCatalog
{
    private static readonly EquipmentItem?[] Spares =
    [
        .. ArmorSet.All.SelectMany(ArmorRow),
        .. WeaponCatalog.Kinds.Where(kind => !kind.IsNone && !WeaponLoadout.Starting.Contains(kind)).Select(Weapon),
        new("wizard-hat", EquipmentSlot.Head),
        new("wizard-robe", EquipmentSlot.Robe),
        new("cape", EquipmentSlot.Cape),
        .. ExtraHelmets.All.Select(head => new EquipmentItem(head.Id, EquipmentSlot.Head))
    ];
    private static readonly EquipmentItem Left = Weapon(WeaponLoadout.Starting.Left);
    private static readonly EquipmentItem Right = Weapon(WeaponLoadout.Starting.Right);
    private static readonly Dictionary<string, EquipmentItem> Items =
        Spares.OfType<EquipmentItem>().Append(Left).Append(Right).ToDictionary(item => item.Id);

    public static EquipmentState CreateStarting() => new(Spares, Left, Right);
    public static EquipmentItem Get(string id) => Items[id];

    private static EquipmentItem Weapon(WeaponId kind) => new(kind.Id,
        WeaponCatalog.Rules(kind).Rig.PreferredHand == WeaponHand.Right ? EquipmentSlot.RightWeapon : EquipmentSlot.LeftWeapon, kind);

    private static EquipmentItem?[] ArmorRow(ArmorSet set) =>
    [
        set.Head is { } head ? new(head.Id, EquipmentSlot.Head) : null,
        new($"{set.Id}-neck", EquipmentSlot.Neck),
        new($"{set.Id}-body", EquipmentSlot.Body),
        new($"{set.Id}-arms", EquipmentSlot.Arms),
        new($"{set.Id}-gloves", EquipmentSlot.Gloves),
        new($"{set.Id}-legs", EquipmentSlot.Legs)
    ];
}
