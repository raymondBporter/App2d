using App2d.Core.Assets;
using App2d.Core.Characters.Attachments;
using App2d.Core.Library.Equipment.Armor;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Library.Equipment.Weapons;
using App2d.Core.Rendering;
using System.Collections.Immutable;

namespace App2d.Core.Library.Equipment;

/// <summary>Shared clothing, armor, weapons and props. Each catalog builds each part once.</summary>
public sealed class EquipmentArt
{
    private static readonly Lazy<EquipmentArt> BuiltIns = new(CreateStandard);
    private readonly ResourceCatalog2D _catalog;
    private readonly Func<string, ImmutableArray<PartCollider>>? _contacts;

    /// <summary>Ready to draw with built-in materials and no colliders.</summary>
    public static EquipmentArt Standard => BuiltIns.Value;

    private static EquipmentArt CreateStandard()
    {
        var catalog = new ResourceCatalog2D(AppContext.BaseDirectory);
        catalog.DefineKind<RenderMaterial2D>("materials/render", readsJson: false);
        catalog.DefineKind<CharacterPart>("characters/parts", readsJson: false);
        return new(catalog);
    }

    /// <summary>
    /// Adds the art to a host catalog that defines CharacterPart and RenderMaterial2D.
    /// The host owns the catalog and can supply contacts by part key.
    /// </summary>
    public EquipmentArt(ResourceCatalog2D catalog, Func<string, ImmutableArray<PartCollider>>? contacts = null)
    {
        _catalog = catalog;
        _contacts = contacts;
        PersonHair.Register(this);
        ArmorParts.Register(this);
        PersonWardrobe.Register(this);
        PersonWizardClothing.Register(this);
        WeaponParts.Register(this);
        ShieldArt.Register(this);
    }

    public CharacterPart Part(string key) => _catalog.Get<CharacterPart>(key);

    internal RenderMaterial2D Material(string key) => _catalog.Get<RenderMaterial2D>(key);

    internal bool HasMaterial(string key) => _catalog.IsRegistered<RenderMaterial2D>(key);

    internal void RegisterMaterial(string key, Func<RenderMaterial2D> create, string source) =>
        _catalog.Register(key, create, source);

    internal void RegisterPart(string key, Func<CharacterPart> create, string source) =>
        _catalog.Register(key, () =>
        {
            var part = create();
            var contacts = _contacts?.Invoke(key) ?? [];
            return contacts.IsDefaultOrEmpty ? part : part with { Colliders = contacts };
        }, source);
}
