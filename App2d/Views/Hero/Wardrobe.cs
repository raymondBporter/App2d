using App2d.Animation;
using App2d.Cast.Clips;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Simulation.Player;
using System.Collections.Immutable;
using static App2d.Cast.Skeletons.PersonSkeleton;

namespace App2d.Views.Hero;

internal enum WardrobeSlot { Shoes, Gloves, Shins, Thighs, Hips, Torso, Shoulders, UpperArms, Forearms, Neck, Head, LeftWeapon, RightWeapon }

/// <summary>
/// Something the player can wear: its pieces on the hero's mounts, and the same thing on its own for an icon.
/// </summary>
internal sealed record WardrobeItem(string Id, string Name, WardrobeSlot Slot, ImmutableArray<Attachment> Worn, ImmutableArray<Attachment> Icon)
{
    public WeaponArt? Weapon { get; init; }
    public bool Fits(WardrobeSlot slot) => Weapon is null ? slot == Slot : slot is WardrobeSlot.LeftWeapon or WardrobeSlot.RightWeapon;
}

internal sealed record WeaponArt(WeaponId Kind, ImmutableArray<Attachment> RightHand, ImmutableArray<Attachment> LeftHand, ImmutableArray<Attachment> StowedFromBehind)
{
    public ImmutableArray<Attachment> RightHandAtSide { get; init; } = RightHand;
    public ImmutableArray<ImmutableArray<Attachment>> DrawRight { get; init; } = [];
    public ImmutableArray<ImmutableArray<Attachment>> DrawLeft { get; init; } = [];
}

/// <summary>
/// The player's inventory and equipped items. The current pose determines where each weapon is drawn.
/// </summary>
internal sealed class Wardrobe
{
    public const int Columns = 6, Rows = 6;
    /// <summary>A skeleton of one joint with one mount, for drawing a thing on its own.</summary>
    public static Skeleton2D IconSkeleton { get; } = new(new Joint2D("item", Skeleton2D.NoParent, default)) { Mounts = [Mount2D.On("item", 0)] };

    private readonly WardrobeItem?[] _inventory = new WardrobeItem?[Columns * Rows];
    private readonly WardrobeItem?[] _equipped = new WardrobeItem?[Enum.GetValues<WardrobeSlot>().Length];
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
                [.. PersonWardrobe.CopperGreaves(LeftShinArt), .. PersonWardrobe.CopperGreaves(RightShinArt, localTransform: Similarity2D.FlipX)], PersonWardrobe.CopperGreaves(0)),
            .. WeaponCatalog.All.Where(item => !item.Kind.IsNone && !WeaponLoadout.Starting.Contains(item.Kind)).Select(WeaponItem),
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
        var left = WeaponItem(WeaponCatalog.Get(WeaponLoadout.Starting.Left));
        var right = WeaponItem(WeaponCatalog.Get(WeaponLoadout.Starting.Right));
        _equipped[(int)WardrobeSlot.LeftWeapon] = left;
        _equipped[(int)WardrobeSlot.RightWeapon] = right;
        Items = [.. spares, .. plate, left, right];
    }

    private static WardrobeItem WeaponItem(WeaponDefinition item)
    {
        var (grip, leftGrip, stowed, behind) = item.Style switch
        {
            SwingStyle.Thrust => (RightGrip, LeftGrip, SpearSling, SpearSlingBackView),
            SwingStyle.Bow => (BowHand, LeftWeaponHand, SpearSling, SpearSlingBackView),
            SwingStyle.Shield or SwingStyle.Throw => (RightGrip, LeftGrip, Back, BackView),
            _ => (SwordHand, LeftWeaponHand, Back, BackView)
        };
        // What a weapon comes with (a sheath, a quiver, a bag) is worn the whole time the weapon is equipped: where it says,
        // or wherever the weapon is put away. A weapon put away inside one that hides it is not drawn.
        ImmutableArray<Attachment> Carrier(MountId put) => item.Carrier is { } worn ? worn.Part.Bind(worn.Mount ?? put) : [];
        ImmutableArray<Attachment> Held(MountId hand) => item.Art(hand).AddRange(Carrier(stowed));
        ImmutableArray<Attachment> Stowed(MountId put) => item.Carrier is { HidesWeapon: true } ? Carrier(put) : item.Art(put).AddRange(Carrier(put));
        // On the far (right) arm, tuck a resting shield behind the torso/legs at the hero's side, and bring it forward
        // in front of the torso, far arm, and both legs (behind the near arm) whenever raised in guard or bashing.
        var rightAtSide = Held(grip);
        var rightPieces = item is { Style: SwingStyle.Shield, Part: { } shieldPart }
            ? shieldPart.Bind(grip, layerOffset: -0.242f)
            : rightAtSide;
        var art = new WeaponArt(item.Kind, rightPieces, Held(leftGrip), Stowed(behind))
        {
            RightHandAtSide = rightAtSide
        };
        if (item.Style == SwingStyle.Bow)
        {
            art = art with { DrawRight = DrawFrames(grip), DrawLeft = DrawFrames(leftGrip) };
        }
        var slot = item.Style == SwingStyle.Bow ? WardrobeSlot.RightWeapon : WardrobeSlot.LeftWeapon;
        // Its icon is what is seen of it put away: the weapon, or what hides it.
        var icon = item.Carrier is { HidesWeapon: true } hides ? hides.Part.Bind(0) : item.Art(0);
        return new(item.Id, item.Name, slot, Stowed(stowed), icon) { Weapon = art };

        ImmutableArray<ImmutableArray<Attachment>> DrawFrames(MountId mount) =>
            [.. Enumerable.Range(0, 9).Select(i => PersonWardrobe.Bow(mount, i / 8f, true).AddRange(Carrier(stowed)))];
    }

    private static WardrobeItem PlateItem(string name, WardrobeSlot slot, Func<MountId, ImmutableArray<Attachment>> make, MountId mount, MountId? otherMount = null)
    {
        var icon = make(0);
        ImmutableArray<Attachment> worn = otherMount is { } other ? [.. make(mount), .. make(other)] : make(mount);
        return new(icon[0].Name, name, slot, worn, icon);
    }

    public HeroMoves Moves { get; }
    public IReadOnlyList<WardrobeItem> Items { get; }
    public IReadOnlyList<WardrobeItem?> Inventory => _inventory;
    public WardrobeItem? Equipped(WardrobeSlot slot) => Enum.IsDefined(slot) ? _equipped[(int)slot] : null;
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
        if (!Enum.IsDefined(slot) || !ValidCell(cell) || _inventory[cell] is not { } item || !item.Fits(slot)) return false;
        (_inventory[cell], _equipped[(int)slot]) = (_equipped[(int)slot], item);
        Changed?.Invoke();
        return true;
    }

    public bool Unequip(WardrobeSlot slot, int cell = -1)
    {
        if (!Enum.IsDefined(slot)) return false;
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
        if (from == to || !Enum.IsDefined(to) || Equipped(from) is not { } item || !item.Fits(to)) return false;
        (_equipped[(int)from], _equipped[(int)to]) = (_equipped[(int)to], item);
        Changed?.Invoke();
        return true;
    }

    private static bool ValidCell(int cell) => cell >= 0 && cell < Columns * Rows;

    /// <summary>
    /// Fills <paramref name="drawn"/> with everything drawn for a pose, replacing what it held: the hero and what is
    /// equipped, with the active weapon in its equipped hand. Stowed weapons ride on the back.
    /// </summary>
    public void Dress(List<Attachment> drawn, CharacterPose pose, SkeletonClip2D clip, float seconds, WeaponId gear)
    {
        var helmetOn = Equipped(WardrobeSlot.Head) is not null;
        drawn.Clear();
        Moves.Hero.AppendDrawn(drawn, pose, helmetOn
            ? static worn => worn.Mount is not (SwordHand or BowHand or HeadArt)
            : static worn => worn.Mount is not (SwordHand or BowHand));
        foreach (var item in _equipped)
        {
            if (item is null) continue;
            var pieces = item.Worn;
            if (item.Weapon is { } weapon)
            {
                var style = WeaponCatalog.Get(weapon.Kind).Style;
                var inHand = style == SwingStyle.Shield || (weapon.Kind == gear && style switch
                {
                    SwingStyle.Slash => clip.SwordInHand(seconds),
                    // What is thrown is in the hand from where it is carried until the throw lets it go.
                    SwingStyle.Throw => clip.Marker("grab") <= seconds && seconds < clip.Marker("release"),
                    _ => true
                });
                if (inHand)
                {
                    var left = ReferenceEquals(item, Equipped(WardrobeSlot.LeftWeapon));
                    // Either face can be visible at rest. Only a nearly edge-on shield is raised.
                    var rightShieldAtRest = !left && style == SwingStyle.Shield && weapon.Kind != gear
                        && MathF.Abs(pose.MountFrame(RightGrip).ZAxis.Z) > MathF.Cos(1.08f);
                    pieces = left ? weapon.LeftHand : rightShieldAtRest ? weapon.RightHandAtSide : weapon.RightHand;
                    if (style == SwingStyle.Bow && clip.Name == Moves[HeroMoves.BowDraw].Name)
                    {
                        var frames = left ? weapon.DrawLeft : weapon.DrawRight;
                        pieces = frames[(int)MathF.Round(Realf.Clamp01(seconds / EnemyClips.BowReleaseTime) * (frames.Length - 1))];
                    }
                }
                else if (clip.SeenFromBehind(seconds))
                {
                    pieces = weapon.StowedFromBehind;
                }
            }
            drawn.AddRange(pieces.AsSpan());
        }
    }
}
