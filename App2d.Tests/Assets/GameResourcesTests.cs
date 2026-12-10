using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Core.Animation;
using App2d.Core.Audio;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using App2d.Core.IO;
using App2d.Core.Kinematics;
using App2d.Core.Objects;
using App2d.Core.Physics;
using App2d.Core.Rendering;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Views.Audio;

namespace App2d.Tests.Assets;

public sealed class GameResourcesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "app2d-resources-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void ClashingCodeAndDiskDefinitionsThrowInsteadOfSilentlyShadowing()
    {
        var clashPath = Path.Combine(_root, "characters", "clips", "hero", "idle.json");
        AtomicFile.WriteAllText(clashPath, """{"name":"override","duration":1}""");
        using var resources = new GameResources(_root);

        var error = Assert.Throws<InvalidOperationException>(() => resources.Get<SkeletonClip2D>("hero/idle"));
        Assert.Contains("characters/clips/hero/idle", error.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(HeroClips), error.Message, StringComparison.Ordinal);

        File.Delete(clashPath);
        var idle = resources.Get<SkeletonClip2D>("hero/idle");
        Assert.Equal("player-idle", idle.Name);
        Assert.Same(idle, resources.Get<Combatant>("hero").Roles["idle"]);
        Assert.Same(resources.Get<Skeleton2D>("person"), resources.Get<Combatant>("hero").Skeleton);
    }

    [Fact]
    public void SharedCatalogResolvesCastMaterialsWeaponsAudioAndTuning()
    {
        var shared = GameResources.Shared;
        Assert.Same(shared.Get<SkeletonClip2D>("hero/idle"), HeroClips.Idle);
        Assert.Same(HeroClips.Idle, Roster.Hero.Roles["idle"]);
        Assert.Same(shared.Get<EnemyType>("spear-guard"), Roster.SpearGuard);
        Assert.Same(PhysicsMaterial2D.Stone, shared.Get<PhysicsMaterial2D>("stone"));
        Assert.True(shared.Get<SurfaceMaterial>("stone").BlocksBlades);
        Assert.False(shared.Get<SurfaceMaterial>("ice").IsWallGrippable);
        Assert.Same(SoundEffectCues.Cues[SoundEffect.HammerImpact], shared.Get<SoundCue2D>("hammer-impact"));
        Assert.Equal(90, shared.Get<SpellTuning>("player-spells").MaximumEnergy);
        Assert.Equal(Roster.HeroHealth, shared.Get<PlayerTuning>("player-tuning").MaximumHealth);
    }

    [Fact]
    public void FileClipCanBeFixedAfterAMissOrParseErrorAndIsSharedOnceLoaded()
    {
        using var resources = new GameResources(_root);
        const string name = "custom/nod";
        var path = Path.Combine(_root, "characters", "clips", "custom", "nod.json");
        Assert.Throws<FileNotFoundException>(() => resources.Get<SkeletonClip2D>(name));
        AtomicFile.WriteAllText(path, "{");
        var error = Assert.Throws<InvalidDataException>(() => resources.Get<SkeletonClip2D>(name));
        Assert.Contains(path, error.Message, StringComparison.OrdinalIgnoreCase);

        AtomicFile.WriteAllText(path, """
            {"name":"nod","duration":2,"joints":[{"joint":0,"turn":{"rule":"linear",
              "keys":[{"time":0,"value":0},{"time":2,"value":4}]}}]}
            """);
        var clip = resources.Get<SkeletonClip2D>(name);
        Assert.Equal(2f, Assert.Single(clip.Joints).Turn!.Sample(1f));
        File.Delete(path);
        Assert.Same(clip, resources.Get<SkeletonClip2D>(name));
    }

    [Fact]
    public void ResolvingAMeshChecksItsTriangleIndices()
    {
        var path = Path.Combine(_root, "characters", "meshes", "test", "triangle.json");
        const string vertices = """[{"x":0,"y":0,"z":0},{"x":1,"y":0,"z":0},{"x":0,"y":1,"z":0}]""";
        using var resources = new GameResources(_root);
        AtomicFile.WriteAllText(path, $$"""{"vertices":{{vertices}},"triangles":[0,1,3]}""");
        Assert.Throws<InvalidDataException>(() => resources.Get<IndexedMesh3D>("test/triangle"));
        AtomicFile.WriteAllText(path, $$"""{"vertices":{{vertices}},"triangles":[0,1,2]}""");
        Assert.Equal(1, resources.Get<IndexedMesh3D>("test/triangle").FaceCount);
    }

    [Fact]
    public void TwoFalchionMountsShareCharacterPartExtrudedShapesAndRenderMaterials()
    {
        var part = GameResources.Shared.Get<CharacterPart>(FalchionAssets.Key);
        var right = PersonWardrobe.Falchion(PersonSkeleton.RightGrip);
        var left = PersonWardrobe.Falchion(PersonSkeleton.LeftGrip);
        Assert.Equal(new Vector2f(.85f, .09f), part.Tip);

        foreach (var piece in right.OfType<MountedShape>())
        {
            var other = Assert.IsType<MountedShape>(left.Single(item => item.Name == piece.Name));
            Assert.Equal(PersonSkeleton.RightGrip, piece.Mount);
            Assert.Equal(PersonSkeleton.LeftGrip, other.Mount);
            Assert.True(piece.Thickness > 0);
            Assert.NotNull(piece.ExtrudedSolid);
            Assert.Same(piece.Shape, other.Shape);
            Assert.Same(piece.ExtrudedSolid, other.ExtrudedSolid);
        }
        foreach (var piece in right)
        {
            Assert.Same(GameResources.Shared.Get<RenderMaterial2D>(piece.Name), piece.Material);
            Assert.Same(piece.Material, left.Single(item => item.Name == piece.Name).Material);
        }
        Assert.Equal("#c4dcde", right.Single(piece => piece.Name == "falchion/blade").Material.Fill);
    }

    [Fact]
    public void RenderAndPhysicsMaterialsApplyToWorldObjectsAndBodies()
    {
        var gradient = new RenderMaterial2D
        {
            Fill = "#4488ff",
            GradientEnd = "#112244",
            Outline = new("#081018", 2f)
        };
        var asset = new ObjectAsset2D
        {
            Id = "pillar",
            Shapes = [new() { Shape = Rectangle2D.FromSize(16, 32), Material = gradient }],
            Physics = new() { MotionType = BodyMotionType2D.Dynamic, Material = PhysicsMaterial2D.Ice }
        };
        asset.Validate();
        var paint = Assert.Single(new ObjectShader2D(asset).Paints);
        Assert.IsType<LinearGradientShader>(paint.Fill);
        Assert.Equal(2f, paint.OutlineWidth);

        var world = new PhysicsWorld2D();
        var body = asset.Physics!.CreateBody(world, asset.CollisionShape());
        Assert.Equal(PhysicsMaterial2D.Ice.Friction, body.Friction);
        Assert.Equal(PhysicsMaterial2D.Ice.Restitution, body.Restitution);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}
