using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Simulation.Player;
using System.Collections.Immutable;
using static App2d.Cast.Skeletons.PersonSkeleton;

namespace App2d.Views.Hero;

/// <summary>A slot decides what an item replaces. Each attachment decides its own draw order on its mount.</summary>
internal enum WardrobeSlot { Shoes, Gloves, Shins, Thighs, Hips, Torso, Shoulders, UpperArms, Forearms, Neck, Head, LeftWeapon, RightWeapon, Robe, Cape }

/// <summary>
/// Something the player can wear: its attachments on the hero's mounts, and its standalone <see cref="RenderGraphic"/> for an icon.
/// </summary>
internal sealed record WardrobeItem(string Id, string Name, WardrobeSlot Slot, ImmutableArray<Attachment> Worn, RenderGraphic Icon)
{
    public WeaponArt? Weapon { get; init; }
    public bool CoversHeadDetails { get; init; }
    public Action<List<Attachment>, CharacterPose, Vector2f>? Dress { get; init; }
    public bool Fits(WardrobeSlot slot) => Weapon is null ? slot == Slot : slot is WardrobeSlot.LeftWeapon or WardrobeSlot.RightWeapon;
}

/// <summary>
/// The player's inventory and equipped items. The current pose determines where each weapon is drawn.
/// </summary>
internal sealed class Wardrobe
{
    public const int Columns = 6, Rows = 6;

    private readonly WardrobeItem?[] _inventory = new WardrobeItem?[Columns * Rows];
    private readonly WardrobeItem?[] _equipped = new WardrobeItem?[Enum.GetValues<WardrobeSlot>().Length];

    public Wardrobe(HeroMoves moves)
    {
        Moves = moves;
        var cape = new PersonWizardClothing.CapeRig();
        WardrobeItem[] spares =
        [
            Item("boot", "Boot", WardrobeSlot.Shoes, PersonWardrobe.Boot(LeftFootArt), RightFootArt),
            Item("sandal", "Sandal", WardrobeSlot.Shoes, PersonWardrobe.Sandal(LeftFootArt), RightFootArt),
            Item("glove-leather", "Leather glove", WardrobeSlot.Gloves, PersonWardrobe.GloveLeather(LeftHandArt), RightHandArt),
            Item("glove-steel", "Steel glove", WardrobeSlot.Gloves, PersonWardrobe.GloveSteel(LeftHandArt), RightHandArt),
            Item("copper-greaves", "Copper greaves", WardrobeSlot.Shins, PersonWardrobe.CopperGreaves(LeftShinArt), RightShinArt, mirror: true),
            .. WeaponCatalog.All.Where(item => !item.Kind.IsNone && !WeaponLoadout.Starting.Contains(item.Kind)).Select(WeaponArt.Item),
            Item("wizard-hat", "Wizard hat", WardrobeSlot.Head, PersonWizardClothing.Hat(HeadArt)),
            new("wizard-robe", "Wizard robe", WardrobeSlot.Robe, PersonWizardClothing.Robe, PersonWizardClothing.RobeIcon()),
            new("cape", "Crimson cape", WardrobeSlot.Cape, cape.CapeArt.Pieces, PersonWizardClothing.CapeIcon()) { Dress = cape.Dress },
        ];
        WardrobeItem[] plate =
        [
            Item("plate-boot", "Plate boots", WardrobeSlot.Shoes, PersonPlateArmor.Boot(LeftFootArt), RightFootArt),
            Item("plate-greave", "Steel greaves", WardrobeSlot.Shins, PersonPlateArmor.Greave(LeftShinArt), RightShinArt),
            Item("plate-cuisse", "Cuisses", WardrobeSlot.Thighs, PersonPlateArmor.Cuisse(LeftThighArt), RightThighArt),
            Item("plate-fauld", "Fauld", WardrobeSlot.Hips, PersonPlateArmor.Fauld(HipsArt)),
            Item("plate-cuirass", "Cuirass", WardrobeSlot.Torso, PersonPlateArmor.Cuirass(BodyArt)),
            Item("plate-pauldron", "Pauldrons", WardrobeSlot.Shoulders, PersonPlateArmor.Pauldron(LeftShoulderArt), RightShoulderArt),
            Item("plate-rerebrace", "Rerebraces", WardrobeSlot.UpperArms, PersonPlateArmor.Rerebrace(LeftUpperArmArt), RightUpperArmArt),
            Item("plate-vambrace", "Vambraces", WardrobeSlot.Forearms, PersonPlateArmor.Vambrace(LeftForearmArt), RightForearmArt),
            Item("plate-gauntlet", "Gauntlets", WardrobeSlot.Gloves, PersonPlateArmor.Gauntlet(LeftHandArt), RightHandArt),
            Item("plate-gorget", "Gorget", WardrobeSlot.Neck, PersonPlateArmor.Gorget(NeckArt)),
            Item("plate-helmet", "Plate helmet", WardrobeSlot.Head, PersonPlateArmor.Helmet(HeadArt)) with { CoversHeadDetails = true },
        ];
        spares.CopyTo(_inventory, 0);
        foreach (var item in plate) _equipped[(int)item.Slot] = item;
        var left = WeaponArt.Item(WeaponCatalog.Get(WeaponLoadout.Starting.Left));
        var right = WeaponArt.Item(WeaponCatalog.Get(WeaponLoadout.Starting.Right));
        _equipped[(int)WardrobeSlot.LeftWeapon] = left;
        _equipped[(int)WardrobeSlot.RightWeapon] = right;
        Items = [.. spares, .. plate, left, right];
    }

    private static WardrobeItem Item(string id, string name, WardrobeSlot slot, Attachment piece, MountId? other = null, bool mirror = false)
    {
        if (other is null) return new(id, name, slot, [piece], piece.Visual);
        var pair = piece with { Mount = other.Value };
        return new(id, name, slot, [piece, mirror ? pair.Transformed(Similarity2D.FlipX) : pair], piece.Visual);
    }

    public HeroMoves Moves { get; }
    public IReadOnlyList<WardrobeItem> Items { get; }
    public IReadOnlyList<WardrobeItem?> Inventory => _inventory;
    public WardrobeItem? Equipped(WardrobeSlot slot) => ValidSlot(slot) ? _equipped[(int)slot] : null;
    public WeaponLoadout Weapons => new(Equipped(WardrobeSlot.LeftWeapon)?.Weapon?.Kind ?? WeaponId.None,
        Equipped(WardrobeSlot.RightWeapon)?.Weapon?.Kind ?? WeaponId.None);
    public event Action? Changed;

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
        var covered = Equipped(WardrobeSlot.Head) is { CoversHeadDetails: true };
        drawn.Clear();
        Moves.Hero.AppendDrawn(drawn, pose, covered
            ? static worn => worn.Mount is not (SwordHand or BowHand or HeadArt)
            : static worn => worn.Mount is not (SwordHand or BowHand));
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
