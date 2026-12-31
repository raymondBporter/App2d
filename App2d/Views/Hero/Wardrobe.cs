using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Library.Equipment.Armor;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Rendering;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using System.Collections;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

namespace App2d.Views.Hero;

/// <summary>
/// Something the player can wear: its attachments on the hero's mounts, and its standalone <see cref="RenderGraphic"/> for an icon.
/// </summary>
internal sealed record WardrobeItem(string Id, string Name, ImmutableArray<Attachment> Worn, RenderGraphic Icon)
{
    public WeaponArt? Weapon { get; init; }
    public Headgear? Headgear { get; init; }
    public Action<List<Attachment>, CharacterPose, Vector2f>? Dress { get; init; }
    public EquipmentSlot Slot => EquipmentCatalog.Get(Id).Slot;
}

/// <summary>Projects equipment IDs onto icons and attachments for one hero.</summary>
internal sealed class Wardrobe
{
    private static readonly EquipmentSlot[] Slots = Enum.GetValues<EquipmentSlot>();
    private readonly Dictionary<string, WardrobeItem> _art;

    public Wardrobe(HeroMoves moves, EquipmentState? equipment = null)
    {
        Moves = moves;
        Equipment = equipment ?? EquipmentCatalog.CreateStarting();
        var cape = new PersonWizardClothing.CapeRig();
        var art = GameResources.Shared.Equipment;
        var hat = PersonWizardClothing.Hat(HeadArt, art);
        Items =
        [
            .. ArmorSet.All.SelectMany(ArmorArt.Row).OfType<WardrobeItem>(),
            .. WeaponCatalog.All.Where(item => !item.Kind.IsNone).Select(WeaponArt.Item),
            new("wizard-hat", "Wizard hat", [hat], hat.Visual),
            new("wizard-robe", "Wizard robe", PersonWizardClothing.Robe, PersonWizardClothing.RobeIcon(art)),
            new("cape", "Crimson cape", cape.CapeArt.Pieces, PersonWizardClothing.CapeIcon(art)) { Dress = cape.Dress },
            .. ExtraHelmets.All.Select(ArmorArt.HeadItem),
        ];
        _art = Items.ToDictionary(item => item.Id);
        Inventory = new InventoryArt(this);
    }

    public HeroMoves Moves { get; }
    public EquipmentState Equipment { get; }
    public IReadOnlyList<WardrobeItem> Items { get; }
    public IReadOnlyList<WardrobeItem?> Inventory { get; }
    public WardrobeItem? Equipped(EquipmentSlot slot) => Art(Equipment.Equipped(slot));
    private WardrobeItem? Art(EquipmentItem? item) => item is null ? null : _art[item.Id];

    private sealed class InventoryArt(Wardrobe wardrobe) : IReadOnlyList<WardrobeItem?>
    {
        public int Count => wardrobe.Equipment.Inventory.Count;
        public WardrobeItem? this[int index] => wardrobe.Art(wardrobe.Equipment.Inventory[index]);
        public IEnumerator<WardrobeItem?> GetEnumerator() => wardrobe.Equipment.Inventory.Select(wardrobe.Art).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>
    /// Fills <paramref name="drawn"/> with everything drawn for a pose, replacing what it held: the hero and what is
    /// equipped, with the active weapon in its equipped hand. Stowed weapons ride on the back.
    /// </summary>
    public void Dress(List<Attachment> drawn, CharacterPose pose, SkeletonClip2D clip, float seconds, WeaponId gear, Vector2f capeAirflow = default)
    {
        drawn.Clear();
        Moves.Hero.AppendDrawn(drawn, pose, Equipped(EquipmentSlot.Head)?.Headgear switch
        {
            null => static worn => worn.Mount is not (SwordHand or BowHand),
            { CoversFace: true } => static worn => worn.Mount is not (SwordHand or BowHand or HeadArt),
            _ => static worn => worn.Mount is not (SwordHand or BowHand or HeadArt) || worn.Name == PersonFace.Slot,
        });
        foreach (var slot in Slots)
        {
            if (Equipped(slot) is not { } item) continue;
            if (item.Weapon is { } weapon)
                weapon.AppendDrawn(drawn, pose, clip, seconds, gear, slot == EquipmentSlot.LeftWeapon, item.Worn);
            else if (item.Dress is { } dress)
                dress(drawn, pose, capeAirflow);
            else
                drawn.AddRange(item.Worn.AsSpan());
        }
    }
}
