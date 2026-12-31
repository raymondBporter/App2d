using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Library.Actors.Dragons;
using App2d.Core.Library.Actors.Elementals;

namespace App2d.Cast;

/// <summary>Maps ammunition to its standalone artwork once per catalog. The pivot only affects drawing.</summary>
internal sealed class ProjectileArt(CharacterPart part)
{
    public CharacterPart Part { get; } = part;
    public Vector2f Center { get; } = part.Bounds().Center;

    internal static void Register(GameResources resources)
    {
        void Bind(ProjectileId id, string partKey) =>
            resources.Register(id.Name, () => new ProjectileArt(resources.Get<CharacterPart>(partKey)), nameof(ProjectileArt));

        Bind(ProjectileId.Arrow, "props/arrow");
        Bind(ProjectileId.Bolt, "props/crossbow-bolt");
        Bind(ProjectileId.HeavyBolt, "props/heavy-crossbow-bolt");
        Bind(ProjectileId.Rock, "weapons/throwing-rock");
        resources.Register(ProjectileId.Water.Name, () => new ProjectileArt(new CharacterPart("water-shot", ElementalBodies.WaterShot())), nameof(ProjectileArt));
        resources.Register(ProjectileId.DragonFire.Name, () => new ProjectileArt(new CharacterPart("dragon-fire", DragonBody.FireBreath())), nameof(ProjectileArt));
        resources.Register(ProjectileId.DragonIce.Name, () => new ProjectileArt(new CharacterPart("dragon-ice", DragonBody.IceBreath())), nameof(ProjectileArt));
        resources.Register(ProjectileId.DragonBone.Name, () => new ProjectileArt(new CharacterPart("dragon-bone", DragonBody.BoneBreath())), nameof(ProjectileArt));
        Bind(ProjectileId.Javelin, "weapons/short-spear");
    }
}
