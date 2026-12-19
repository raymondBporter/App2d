using App2d.Animation;
using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Views.Hero;

/// <summary>Prebound hand and carrier art for a weapon in the hero's inventory.</summary>
internal sealed record WeaponArt(
    WeaponDefinition Definition,
    Worn RightHand,
    Worn LeftHand,
    ImmutableArray<Attachment> Carrier,
    ImmutableArray<Attachment> StowedFromBehind)
{
    public WeaponId Kind => Definition.Kind;
    public Worn RightHandAtSide { get; init; } = RightHand;

    public static WardrobeItem Item(WeaponDefinition item)
    {
        var rig = item.Rig;
        var (grip, leftGrip, stowed, behind) = (rig.RightHand, rig.LeftHand, rig.Stow, rig.StowBehind);
        // What a weapon comes with (a sheath, a quiver, a bag) is worn the whole time the weapon is equipped: where it says,
        // or wherever the weapon is put away. A weapon put away inside one that hides it is not drawn.
        ImmutableArray<Attachment> Carrier(MountId put) => item.Carrier is { } worn ? [worn.Part.Bind(worn.Mount ?? put)] : [];
        ImmutableArray<Attachment> Stowed(MountId put) => put == MountId.None ? [] : item.Carrier is { HidesWeapon: true } ? Carrier(put) : item.Art(put).AddRange(Carrier(put));
        // On the far (right) arm, tuck a resting shield behind the torso/legs at the hero's side, and bring it forward
        // in front of the torso, far arm, and both legs (behind the near arm) whenever raised in guard or bashing.
        var rightAtSide = item.InHand(grip);
        var right = item is { IsShield: true, Part: { } shieldPart }
            ? shieldPart.Wear(grip, item.Id, layerOffset: -0.242f)
            : rightAtSide;
        var art = new WeaponArt(item, right, item.InHand(leftGrip), Carrier(stowed), Stowed(behind))
        {
            RightHandAtSide = rightAtSide
        };
        var slot = rig.PreferredHand == WeaponHand.Right ? WardrobeSlot.RightWeapon : WardrobeSlot.LeftWeapon;
        // Its icon is what is seen of it put away: the weapon, or what hides it.
        var icon = item.Carrier is { HidesWeapon: true } hidden ? hidden.Part.Visual : item.Icon;
        return new(item.Id, item.Name, slot, Stowed(stowed), icon) { Weapon = art };
    }

    public void AppendDrawn(List<Attachment> drawn, CharacterPose pose, SkeletonClip2D clip, float seconds,
        WeaponId active, bool left, ImmutableArray<Attachment> stowed)
    {
        var presence = Definition.Rig.Presence;
        var inHand = presence == WeaponPresence.AlwaysInHand ||
            (Kind == active && (presence != WeaponPresence.Sheathed || clip.SwordInHand(seconds)));
        if (!inHand)
        {
            drawn.AddRange((pose.SeenFromBehind ? StowedFromBehind : stowed).AsSpan());
            return;
        }

        // Either face can be visible at rest. Only a nearly edge-on shield is raised.
        var rightShieldAtRest = !left && Definition.IsShield && Kind != active
            && MathF.Abs(pose.MountFrame(Definition.Rig.RightHand).ZAxis.Z) > MathF.Cos(1.08f);
        var held = left ? LeftHand : rightShieldAtRest ? RightHandAtSide : RightHand;
        held.AppendDrawn(drawn, pose);
        drawn.AddRange(Carrier.AsSpan());
    }
}
