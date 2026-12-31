using App2d.Core.Assets;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Library.Equipment;
using App2d.Core.Library.Equipment.Armor;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Library.Equipment.Weapons;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;

namespace App2d.Tests.Characters;

public sealed class EquipmentLibraryTests
{
    private static ResourceCatalog2D EmptyCatalog()
    {
        var catalog = new ResourceCatalog2D(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
        catalog.DefineKind<CharacterPart>("parts", readsJson: false);
        catalog.DefineKind<RenderMaterial2D>("materials", readsJson: false);
        return catalog;
    }

    [Fact]
    public void EveryPartDrawsWithoutGameFilesOrCollisionLayers()
    {
        using var catalog = EmptyCatalog();
        var art = new EquipmentArt(catalog);
        var pose = CharacterPose.Rest(PersonSkeleton.Skeleton);
        var mesh = new LayeredMesh();
        var parts = catalog.Snapshot().Where(item => item.Type == typeof(CharacterPart));
        Assert.Contains(parts, item => item.Key == "parts/" + WeaponParts.FalchionKey);
        foreach (var item in parts)
        {
            var part = Assert.IsType<CharacterPart>(catalog.Load(item.Key));
            Assert.Empty(part.Colliders);
            Assert.Same(part, art.Part(item.Key["parts/".Length..]));
            mesh.Clear();
            part.Bind(PersonSkeleton.RightGrip).Paint(mesh, pose.Posed);
            Assert.True(mesh.Count > 0, item.Key);
        }
    }

    [Fact]
    public void AHostCanGiveOnlyTheBucklerASensor()
    {
        using var catalog = EmptyCatalog();
        var buckler = ShieldArt.Buckler;
        var mask = CollisionMask.Layer(12);
        var art = new EquipmentArt(catalog, key => key == buckler.PartKey
            ? [PartCollider.Of("sensor", mask, buckler.Rim(.6f))]
            : []);

        var left = art.Part(buckler.PartKey).Bind(PersonSkeleton.LeftGrip);
        var right = art.Part(buckler.PartKey).Bind(PersonSkeleton.RightGrip);
        Assert.Same(left.Visual, right.Visual);
        Assert.Equal(mask, Assert.Single(left.Colliders).Collision);
        Assert.Empty(art.Part(ShieldArt.Round.PartKey).Colliders);
        Assert.Empty(art.Part("weapons/sword").Colliders);
        Assert.Empty(EquipmentArt.Standard.Part(buckler.PartKey).Colliders);
    }

    [Fact]
    public void StandaloneOutfitsShareArtAcrossMountsAndKeepBothViews()
    {
        var plate = ArmorSet.Platemail;
        var left = plate.Bind("gauntlet", PersonSkeleton.LeftHandArt);
        var right = plate.Bind("gauntlet", PersonSkeleton.RightHandArt);
        Assert.Same(left.Visual, right.Visual);
        Assert.NotEqual(left.Mount, right.Mount);
        Assert.Empty(WeaponParts.Falchion(PersonSkeleton.RightGrip).Colliders);
        Assert.NotEmpty(PersonWizardClothing.Robe);
        Assert.NotEmpty(new PersonWizardClothing.CapeRig().CapeArt.Behind);
        Assert.NotEmpty(PersonHair.Short(PersonSkeleton.HeadArt).Behind);
        foreach (var head in ArmorSet.All.Select(set => set.Head).OfType<Headgear>().Concat(ExtraHelmets.All))
        {
            var helmet = head.Wear();
            Assert.Equal(PersonSkeleton.HeadArt, Assert.Single(helmet.Pieces).Mount);
            Assert.Equal(PersonSkeleton.HeadArt, Assert.Single(helmet.Behind).Mount);
        }
    }
}
