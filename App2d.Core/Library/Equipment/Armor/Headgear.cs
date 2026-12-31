using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;

namespace App2d.Core.Library.Equipment.Armor;

/// <summary>Armor on the head replaces hair. Only a closed helm replaces the animated face.</summary>
public sealed record Headgear(string Id, string Name, bool CoversFace, Func<bool, RenderGraphic> Build)
{
    private string Key => $"armor/{Id}";

    internal void Register(EquipmentArt resources)
    {
        resources.RegisterPart(Key, () => new CharacterPart(Key, Build(false)), nameof(Headgear));
        resources.RegisterPart(Key + "-back", () => new CharacterPart(Key + "-back", Build(true)), nameof(Headgear));
    }

    public Worn Wear(EquipmentArt? art = null)
    {
        const MountId mount = PersonSkeleton.HeadArt;
        art ??= EquipmentArt.Standard;
        var front = art.Part(Key).Bind(mount, name: Id);
        var back = art.Part(Key + "-back").Bind(mount, name: Id + "-back");
        return new(Id, mount, front, Behind: [back]);
    }
}
