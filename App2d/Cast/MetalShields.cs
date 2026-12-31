using App2d.Core.Characters.Attachments;
using App2d.Core.Library.Equipment.Weapons;
using App2d.Simulation.Player;
using System.Collections.Immutable;

namespace App2d.Cast;

/// <summary>Guard and bash share the rim projected at the raised grip.</summary>
internal static class MetalShields
{
    internal sealed record Design(WeaponId Kind, string Name, ShieldArt Art, float GuardWidth)
    {
        public string PartKey => Art.PartKey;
        public ImmutableArray<PartCollider> Colliders { get; } = MakeColliders(Kind, Art, GuardWidth);
    }

    public static ImmutableArray<Design> All { get; } =
    [
        new(WeaponId.Buckler, "Steel buckler", ShieldArt.Buckler, .58f),
        new(WeaponId.RoundShield, "Round shield", ShieldArt.Round, .48f),
        new(WeaponId.HeaterShield, "Heater shield", ShieldArt.Heater, .48f),
        new(WeaponId.TowerShield, "Tower shield", ShieldArt.Tower, .47f),
    ];

    private static ImmutableArray<PartCollider> MakeColliders(WeaponId kind, ShieldArt art, float width)
    {
        var rim = art.Rim(width);
        return [new($"{kind.Id}/rim", Layers.GuardRole, rim), new($"{kind.Id}/bash", Layers.AttackRole, rim, new(.28f, 0))];
    }
}
