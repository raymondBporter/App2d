using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Characters.Skeletons;
using App2d.Core.Kinematics;
using System.Collections.Immutable;
using static App2d.Core.Characters.Skeletons.PersonSkeleton;

namespace App2d.Views;

internal enum WardrobeSlot { Shoes, Gloves, Shins, Thighs, Hips, Torso, Shoulders, UpperArms, Forearms, Neck, Head }

/// <summary>
/// Something the player can wear: its pieces on the hero's mounts, and the same thing on its own for an icon.
/// </summary>
internal sealed record WardrobeItem(string Id, string Name, WardrobeSlot Slot, ImmutableArray<Attachment> Worn, ImmutableArray<Attachment> Icon);

/// <summary>
/// What the player owns and wears, and what is drawn on the hero for it: the body and face, hair, the sword and pistol where
/// the clip puts them, and the equipped items.
/// </summary>
internal sealed class Wardrobe
{
    public const int Columns = 6, Rows = 6;
    /// <summary>A skeleton of one joint with one mount, for drawing a thing on its own.</summary>
    public static Skeleton2D IconSkeleton { get; } = new(new Joint2D("item", Skeleton2D.NoParent, default)) { Mounts = [Mount2D.On("item", 0)] };

    private readonly WardrobeItem?[] _inventory = new WardrobeItem?[Columns * Rows];
    private readonly WardrobeItem?[] _equipped = new WardrobeItem?[Enum.GetValues<WardrobeSlot>().Length];
    // The sword rides on the back until a clip draws it; seen from behind it is worn across the back.
    private readonly ImmutableArray<Attachment> _swordOnBack = PersonWardrobe.Sword(Back), _swordAcrossBack = PersonWardrobe.Sword(BackView);

    public Wardrobe(HeroMoves moves)
    {
        Moves = moves;
        WardrobeItem[] spares =
        [
            // Shoes and gloves are one shape on both sides; greaves are flipped for the right shin.
            new("boot", "Boot", WardrobeSlot.Shoes, [.. PersonWardrobe.Boot(LeftFootArt), .. PersonWardrobe.Boot(RightFootArt)], PersonWardrobe.Boot(0)),
            new("sandal", "Sandal", WardrobeSlot.Shoes, [.. PersonWardrobe.Sandal(LeftFootArt), .. PersonWardrobe.Sandal(RightFootArt)], PersonWardrobe.Sandal(0)),
            new("glove-leather", "Leather glove", WardrobeSlot.Gloves, [.. PersonWardrobe.GloveLeather(LeftHandArt), .. PersonWardrobe.GloveLeather(RightHandArt)], PersonWardrobe.GloveLeather(0)),
            new("glove-steel", "Steel glove", WardrobeSlot.Gloves, [.. PersonWardrobe.GloveSteel(LeftHandArt), .. PersonWardrobe.GloveSteel(RightHandArt)], PersonWardrobe.GloveSteel(0)),
            new("copper-greaves", "Copper greaves", WardrobeSlot.Shins,
                [.. PersonWardrobe.CopperGreaves(LeftShinArt), .. PersonWardrobe.CopperGreaves(RightShinArt).Select(piece => piece.Mirrored())], PersonWardrobe.CopperGreaves(0)),
        ];
        WardrobeItem[] plate =
        [
            PlateItem("Plate boots", WardrobeSlot.Shoes, PersonPlateArmor.Boot, LeftFootArt, RightFootArt),
            PlateItem("Steel greaves", WardrobeSlot.Shins, PersonPlateArmor.Greave, LeftShinArt, RightShinArt),
            PlateItem("Cuisses", WardrobeSlot.Thighs, PersonPlateArmor.Cuisse, LeftThighArt, RightThighArt),
            PlateItem("Fauld", WardrobeSlot.Hips, PersonPlateArmor.Fauld, HipsArt),
            PlateItem("Cuirass", WardrobeSlot.Torso, PersonPlateArmor.Cuirass, BodyArt),
            PlateItem("Pauldrons", WardrobeSlot.Shoulders, PersonPlateArmor.Pauldron, LeftShoulderArt, RightShoulderArt),
            PlateItem("Rerebraces", WardrobeSlot.UpperArms, PersonPlateArmor.Rerebrace, LeftUpperArmArt, RightUpperArmArt),
            PlateItem("Vambraces", WardrobeSlot.Forearms, PersonPlateArmor.Vambrace, LeftForearmArt, RightForearmArt),
            PlateItem("Gauntlets", WardrobeSlot.Gloves, PersonPlateArmor.Gauntlet, LeftHandArt, RightHandArt),
            PlateItem("Gorget", WardrobeSlot.Neck, PersonPlateArmor.Gorget, NeckArt),
            PlateItem("Plate helmet", WardrobeSlot.Head, PersonPlateArmor.Helmet, HeadArt),
        ];
        spares.CopyTo(_inventory, 0);
        foreach (var item in plate) _equipped[(int)item.Slot] = item;
        Items = [.. spares, .. plate];
    }

    private static WardrobeItem PlateItem(string name, WardrobeSlot slot, Func<int, ImmutableArray<Attachment>> make, int mount, int? otherMount = null)
    {
        var icon = make(0);
        ImmutableArray<Attachment> worn = otherMount is { } other ? [.. make(mount), .. make(other)] : make(mount);
        return new(icon[0].Name, name, slot, worn, icon);
    }

    public HeroMoves Moves { get; }
    public IReadOnlyList<WardrobeItem> Items { get; }
    public IReadOnlyList<WardrobeItem?> Inventory => _inventory;
    public WardrobeItem? Equipped(WardrobeSlot slot) => Enum.IsDefined(slot) ? _equipped[(int)slot] : null;
    public event Action? Changed;

    public bool Equip(int cell, WardrobeSlot slot)
    {
        if (!Enum.IsDefined(slot) || !ValidCell(cell) || _inventory[cell] is not { } item || item.Slot != slot) return false;
        (_inventory[cell], _equipped[(int)slot]) = (_equipped[(int)slot], item);
        Changed?.Invoke();
        return true;
    }

    public bool Unequip(WardrobeSlot slot, int cell = -1)
    {
        if (!Enum.IsDefined(slot)) return false;
        if (cell == -1) cell = Array.FindIndex(_inventory, item => item is null);
        if (!ValidCell(cell) || _equipped[(int)slot] is not { } worn || (_inventory[cell] is { } replacement && replacement.Slot != slot))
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

    private static bool ValidCell(int cell) => cell >= 0 && cell < Columns * Rows;

    /// <summary>
    /// Everything drawn on the hero for a pose. <paramref name="clip"/> at <paramref name="seconds"/> is the clip that decides
    /// where the sword is: in the hand between its draw and sheathe markers, otherwise on the back. The pistol is in the hand
    /// whenever carried. A closed helmet covers the face and hair.
    /// </summary>
    public ImmutableArray<Attachment> Dress(CharacterPose pose, SkeletonClip2D clip, float seconds, HeroGear gear)
    {
        var inHand = gear == HeroGear.Sword && clip.SwordInHand(seconds);
        var helmetOn = Equipped(WardrobeSlot.Head) is not null;
        var drawn = ImmutableArray.CreateBuilder<Attachment>();
        drawn.AddRange(Moves.Hero.Drawn(helmetOn ? pose.Showing("", pose.Clock) : pose, worn => worn.Mount switch
        {
            SwordHand => inHand,
            GunHand => gear == HeroGear.Gun,
            HeadArt => !helmetOn,
            _ => true,
        }));
        if (gear != HeroGear.None && !inHand) drawn.AddRange(clip.SeenFromBehind(seconds) ? _swordAcrossBack : _swordOnBack);
        foreach (var item in _equipped)
        {
            if (item is not null) drawn.AddRange(item.Worn);
        }
        return drawn.ToImmutable();
    }
}
