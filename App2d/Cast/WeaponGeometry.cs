using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Shapes;
using System.Collections.Immutable;
using static App2d.Core.Library.Equipment.Weapons.WeaponShapes;

namespace App2d.Cast;

/// <summary>Assigns combat roles to grip-local shapes and adds the spear's reach sensor.</summary>
internal static class WeaponGeometry
{
    public static readonly ImmutableArray<PartCollider> Sword = [PartCollider.Of("sword/mesh-2", Layers.AttackRole, SwordBlade)];
    public static readonly ImmutableArray<PartCollider> Falchion = [PartCollider.Of("falchion/blade", Layers.AttackRole, FalchionBlade)];
    public static readonly ImmutableArray<PartCollider> Hammer = [PartCollider.Of("hammer/mesh-4", Layers.AttackRole, HammerHead)];
    public static readonly ImmutableArray<PartCollider> Axe = [PartCollider.Of("axe/head", Layers.AttackRole, AxeHead)];
    public static readonly ImmutableArray<PartCollider> WoodenClub = [PartCollider.Of("weapons/wooden-club", Layers.AttackRole, WoodenClubOutline)];
    public static readonly ImmutableArray<PartCollider> ShortSpear = [PartCollider.Of("short-spear/head", Layers.AttackRole, ShortSpearHead)];
    public static readonly ImmutableArray<PartCollider> Spear =
    [
        PartCollider.Of("spear/mesh-4", Layers.AttackRole, Triangle2D.Create(new(.45f, -.076f), SpearTip, new(.45f, .076f))),
        PartCollider.Of("reach", Layers.Trigger, Circle2D.Create(.35f), SpearTip)
    ];
}
