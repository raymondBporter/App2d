using App2d.Simulation.Player;

namespace App2d.Simulation.Equipment;

internal enum EquipmentSlot { Head, Neck, Body, Arms, Gloves, Legs, LeftWeapon, RightWeapon, Robe, Cape }

/// <summary>Slot is a weapon's preferred hand. The player can move it to either hand.</summary>
internal sealed record EquipmentItem(string Id, EquipmentSlot Slot, WeaponId Weapon = default)
{
    public bool Fits(EquipmentSlot slot) => Weapon.IsNone ? slot == Slot : slot is EquipmentSlot.LeftWeapon or EquipmentSlot.RightWeapon;
}

/// <summary>One player's inventory, worn gear and spell slots. Rearranging the bag leaves active actions alone.</summary>
internal sealed class EquipmentState
{
    public const int Columns = 6, Rows = 10;
    private readonly EquipmentItem?[] _inventory = new EquipmentItem?[Columns * Rows];
    private readonly EquipmentItem?[] _equipped = new EquipmentItem?[Enum.GetValues<EquipmentSlot>().Length];

    public EquipmentState(IReadOnlyList<EquipmentItem?> inventory, EquipmentItem? left = null, EquipmentItem? right = null)
    {
        if (inventory.Count > _inventory.Length) throw new ArgumentException("Starting inventory exceeds capacity.", nameof(inventory));
        if (left?.Fits(EquipmentSlot.LeftWeapon) == false) throw new ArgumentException("Expected a weapon.", nameof(left));
        if (right?.Fits(EquipmentSlot.RightWeapon) == false) throw new ArgumentException("Expected a weapon.", nameof(right));
        for (var i = 0; i < inventory.Count; i++) _inventory[i] = inventory[i];
        Inventory = Array.AsReadOnly(_inventory);
        _equipped[(int)EquipmentSlot.LeftWeapon] = left;
        _equipped[(int)EquipmentSlot.RightWeapon] = right;
    }

    public IReadOnlyList<EquipmentItem?> Inventory { get; }
    public EquipmentItem? Equipped(EquipmentSlot slot) => ValidSlot(slot) ? _equipped[(int)slot] : null;
    public WeaponLoadout Weapons => new(Equipped(EquipmentSlot.LeftWeapon)?.Weapon ?? WeaponId.None,
        Equipped(EquipmentSlot.RightWeapon)?.Weapon ?? WeaponId.None);
    public SpellLoadout Spells { get; private set; } = SpellLoadout.Starting;
    public event Action? LoadoutChanged;

    public bool EquipSpell(SpellId spell, int slot)
    {
        if (slot is < 0 or >= SpellLoadout.SlotCount) return false;
        if (spell == SpellId.None) return UnequipSpell(slot);

        var current = Spells[slot];
        if (current == spell) return false;

        var existing = Spells.IndexOf(spell);
        var updated = Spells.With(slot, spell);
        if (existing >= 0) updated = updated.With(existing, current);
        Spells = updated;
        LoadoutChanged?.Invoke();
        return true;
    }

    public bool UnequipSpell(int slot)
    {
        if (slot is < 0 or >= SpellLoadout.SlotCount || Spells[slot] == SpellId.None) return false;
        Spells = Spells.With(slot, SpellId.None);
        LoadoutChanged?.Invoke();
        return true;
    }

    public bool SwapSpells(int fromSlot, int toSlot)
    {
        if (fromSlot == toSlot || fromSlot is < 0 or >= SpellLoadout.SlotCount || toSlot is < 0 or >= SpellLoadout.SlotCount)
            return false;
        var a = Spells[fromSlot];
        var b = Spells[toSlot];
        if (a == b) return false;
        Spells = Spells.With(fromSlot, b).With(toSlot, a);
        LoadoutChanged?.Invoke();
        return true;
    }

    public bool Equip(int cell)
    {
        if (!ValidCell(cell) || _inventory[cell] is not { } item) return false;
        var slot = item.Slot;
        if (!item.Weapon.IsNone && Equipped(slot) is not null)
        {
            var other = slot == EquipmentSlot.LeftWeapon ? EquipmentSlot.RightWeapon : EquipmentSlot.LeftWeapon;
            if (Equipped(other) is null) slot = other;
        }
        return Equip(cell, slot);
    }

    public bool Equip(int cell, EquipmentSlot slot)
    {
        if (!ValidSlot(slot) || !ValidCell(cell) || _inventory[cell] is not { } item || !item.Fits(slot)) return false;
        (_inventory[cell], _equipped[(int)slot]) = (_equipped[(int)slot], item);
        LoadoutChanged?.Invoke();
        return true;
    }

    public bool Unequip(EquipmentSlot slot, int cell = -1)
    {
        if (!ValidSlot(slot)) return false;
        if (cell == -1) cell = Array.FindIndex(_inventory, item => item is null);
        if (!ValidCell(cell) || _equipped[(int)slot] is not { } worn || (_inventory[cell] is { } replacement && !replacement.Fits(slot)))
            return false;
        (_inventory[cell], _equipped[(int)slot]) = (worn, _inventory[cell]);
        LoadoutChanged?.Invoke();
        return true;
    }

    public bool Move(int from, int to)
    {
        if (!ValidCell(from) || !ValidCell(to) || from == to || _inventory[from] is null)
            return false;
        (_inventory[from], _inventory[to]) = (_inventory[to], _inventory[from]);
        return true;
    }

    public bool SwapEquipped(EquipmentSlot from, EquipmentSlot to)
    {
        if (from == to ||
            !ValidSlot(to) ||
            Equipped(from) is not { } item ||
            !item.Fits(to) ||
            (Equipped(to) is { } other && !other.Fits(from)))
        {
            return false;
        }

        (_equipped[(int)from], _equipped[(int)to]) = (_equipped[(int)to], item);
        LoadoutChanged?.Invoke();
        return true;
    }

    private bool ValidSlot(EquipmentSlot slot) => (uint)slot < (uint)_equipped.Length;
    private static bool ValidCell(int cell) => cell >= 0 && cell < Columns * Rows;
}
