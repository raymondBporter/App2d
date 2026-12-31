using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Library.Humanoid;
using App2d.Core.Rendering;

namespace App2d.Cast.Armor;

/// <summary>Armor on the head replaces hair. Only a closed helm replaces the animated face.</summary>
internal sealed record Headgear(string Id, string Name, bool CoversFace, Func<bool, RenderGraphic> Build)
{
    private string Key => $"armor/{Id}";

    public void Register(GameResources resources)
    {
        resources.Register(Key, () => new CharacterPart(Key, Build(false)), nameof(Headgear));
        resources.Register(Key + "-back", () => new CharacterPart(Key + "-back", Build(true)), nameof(Headgear));
    }

    public Worn Wear()
    {
        const MountId mount = PersonSkeleton.HeadArt;
        var front = GameResources.Shared.Get<CharacterPart>(Key).Bind(mount, name: Id);
        var back = GameResources.Shared.Get<CharacterPart>(Key + "-back").Bind(mount, name: Id + "-back");
        return new(Id, mount, front, Behind: [back]);
    }
}
