using App2d.Animation;
using App2d.Cast.Armor;
using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Rendering;
using App2d.Simulation.Player;
using System.Collections.Immutable;
using static App2d.Cast.Skeletons.PersonSkeleton;

namespace App2d.Views.Hero;

/// <summary>A slot decides what an item replaces. Each attachment decides its own draw order on its mount.</summary>
internal enum WardrobeSlot { Head, Neck, Body, Arms, Gloves, Legs, LeftWeapon, RightWeapon, Robe, Cape }

/// <summary>
/// Something the player can wear: its attachments on the hero's mounts, and its standalone <see cref="RenderGraphic"/> for an icon.
/// </summary>
internal sealed record WardrobeItem(string Id, string Name, WardrobeSlot Slot, ImmutableArray<Attachment> Worn, RenderGraphic Icon)
{
    public WeaponArt? Weapon { get; init; }
    public Headgear? Headgear { get; init; }
    public Action<List<Attachment>, CharacterPose, Vector2f>? Dress { get; init; }
    public bool Fits(WardrobeSlot slot) => Weapon is null ? slot == Slot : slot is WardrobeSlot.LeftWeapon or WardrobeSlot.RightWeapon;
}

/// <summary>
/// The player's inventory and equipped items. The current pose determines where each weapon is drawn.
/// </summary>
internal sealed class Wardrobe
{
    public const int Columns = 6, Rows = 10;

    private readonly WardrobeItem?[] _inventory = new WardrobeItem?[Columns * Rows];
    private readonly WardrobeItem?[] _equipped = new WardrobeItem?[Enum.GetValues<WardrobeSlot>().Length];

    public Wardrobe(HeroMoves moves)
    {
        Moves = moves;
        var cape = new PersonWizardClothing.CapeRig();
        var hat = PersonWizardClothing.Hat(HeadArt);
        WardrobeItem?[] spares =
        [
            .. ArmorSet.All.SelectMany(ArmorArt.Row),
            .. WeaponCatalog.All.Where(item => !item.Kind.IsNone && !WeaponLoadout.Starting.Contains(item.Kind)).Select(WeaponArt.Item),
            new("wizard-hat", "Wizard hat", WardrobeSlot.Head, [hat], hat.Visual),
            new("wizard-robe", "Wizard robe", WardrobeSlot.Robe, PersonWizardClothing.Robe, PersonWizardClothing.RobeIcon()),
            new("cape", "Crimson cape", WardrobeSlot.Cape, cape.CapeArt.Pieces, PersonWizardClothing.CapeIcon()) { Dress = cape.Dress },
            .. ExtraHelmets.All.Select(ArmorArt.HeadItem),
        ];
        spares.CopyTo(_inventory, 0);
        var left = WeaponArt.Item(WeaponCatalog.Get(WeaponLoadout.Starting.Left));
        var right = WeaponArt.Item(WeaponCatalog.Get(WeaponLoadout.Starting.Right));
        _equipped[(int)WardrobeSlot.LeftWeapon] = left;
        _equipped[(int)WardrobeSlot.RightWeapon] = right;
        Items = [.. spares.OfType<WardrobeItem>(), left, right];
    }

    public HeroMoves Moves { get; }
    public IReadOnlyList<WardrobeItem> Items { get; }
    public IReadOnlyList<WardrobeItem?> Inventory => _inventory;
    public WardrobeItem? Equipped(WardrobeSlot slot) => ValidSlot(slot) ? _equipped[(int)slot] : null;
    public WeaponLoadout Weapons => new(Equipped(WardrobeSlot.LeftWeapon)?.Weapon?.Kind ?? WeaponId.None,
        Equipped(WardrobeSlot.RightWeapon)?.Weapon?.Kind ?? WeaponId.None);
    public SpellLoadout Spells { get; private set; } = SpellLoadout.Starting;
    public event Action? Changed;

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
        Changed?.Invoke();
        return true;
    }

    public bool UnequipSpell(int slot)
    {
        if (slot is < 0 or >= SpellLoadout.SlotCount || Spells[slot] == SpellId.None) return false;
        Spells = Spells.With(slot, SpellId.None);
        Changed?.Invoke();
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
        Changed?.Invoke();
        return true;
    }

    public bool Equip(int cell)
    {
        if (!ValidCell(cell) || _inventory[cell] is not { } item) return false;
        var slot = item.Slot;
        if (item.Weapon is not null && Equipped(slot) is not null)
        {
            var other = slot == WardrobeSlot.LeftWeapon ? WardrobeSlot.RightWeapon : WardrobeSlot.LeftWeapon;
            if (Equipped(other) is null) slot = other;
        }
        return Equip(cell, slot);
    }

    public bool Equip(int cell, WardrobeSlot slot)
    {
        if (!ValidSlot(slot) || !ValidCell(cell) || _inventory[cell] is not { } item || !item.Fits(slot)) return false;
        (_inventory[cell], _equipped[(int)slot]) = (_equipped[(int)slot], item);
        Changed?.Invoke();
        return true;
    }

    public bool Unequip(WardrobeSlot slot, int cell = -1)
    {
        if (!ValidSlot(slot)) return false;
        if (cell == -1) cell = Array.FindIndex(_inventory, item => item is null);
        if (!ValidCell(cell) || _equipped[(int)slot] is not { } worn || (_inventory[cell] is { } replacement && !replacement.Fits(slot)))
            return false;
        (_inventory[cell], _equipped[(int)slot]) = (worn, _inventory[cell]);
        Changed?.Invoke();
        return true;
    }

    public bool Move(int from, int to)
    {
        if (!ValidCell(from) || !ValidCell(to) || from == to || _inventory[from] is null) return false;
        (_inventory[from], _inventory[to]) = (_inventory[to], _inventory[from]);
        return true;
    }

    public bool SwapEquipped(WardrobeSlot from, WardrobeSlot to)
    {
        if (from == to || !ValidSlot(to) || Equipped(from) is not { } item || !item.Fits(to)) return false;
        (_equipped[(int)from], _equipped[(int)to]) = (_equipped[(int)to], item);
        Changed?.Invoke();
        return true;
    }

    private bool ValidSlot(WardrobeSlot slot) => (uint)slot < (uint)_equipped.Length;
    private static bool ValidCell(int cell) => cell >= 0 && cell < Columns * Rows;

    /// <summary>
    /// Fills <paramref name="drawn"/> with everything drawn for a pose, replacing what it held: the hero and what is
    /// equipped, with the active weapon in its equipped hand. Stowed weapons ride on the back.
    /// </summary>
    public void Dress(List<Attachment> drawn, CharacterPose pose, SkeletonClip2D clip, float seconds, WeaponId gear, Vector2f capeAirflow = default)
    {
        drawn.Clear();
        Moves.Hero.AppendDrawn(drawn, pose, Equipped(WardrobeSlot.Head)?.Headgear switch
        {
            null => static worn => worn.Mount is not (SwordHand or BowHand),
            { CoversFace: true } => static worn => worn.Mount is not (SwordHand or BowHand or HeadArt),
            _ => static worn => worn.Mount is not (SwordHand or BowHand or HeadArt) || worn.Name == PersonFace.Slot,
        });
        for (var i = 0; i < _equipped.Length; i++)
        {
            if (_equipped[i] is not { } item) continue;
            if (item.Weapon is { } weapon)
                weapon.AppendDrawn(drawn, pose, clip, seconds, gear, (WardrobeSlot)i == WardrobeSlot.LeftWeapon, item.Worn);
            else if (item.Dress is { } dress)
                dress(drawn, pose, capeAirflow);
            else
                drawn.AddRange(item.Worn.AsSpan());
        }
    }
}
