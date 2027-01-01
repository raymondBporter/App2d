using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Views.Hero;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class CharacterEffectCullingTests
{
    private static CharacterVisual2D Figure(float x, bool mirror = false)
    {
        var skeleton = new Skeleton2D(new Joint2D("root", Skeleton2D.NoParent, default))
        {
            Mounts = [Mount2D.On("body", 0)]
        };
        return new() { Pose = CharacterPose.Rest(skeleton).At(new(x, 0), mirror) };
    }

    [Fact]
    public void RendererSkipsPaintingAnOffscreenFigureUntilItsArtReachesTheView()
    {
        using var graphics = new GraphicsTestContext(DepthFormat.Depth24);
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        var character = Figure(68);
        var calls = 0;
        void Paint(LayeredMesh mesh, Frame3D frame, float layer, in RenderContext context) => calls++;
        character.Drawn.Add(Attachment.Graphic("body", 0, RenderGraphic.Dynamic(Rect2f.FromSize(new Vector2f(2)), Paint)));

        renderer.BeginFrame(128, 128);
        Assert.True(character.WorldBounds.Intersects(renderer.View.VisibleWorldBounds));
        renderer.Draw(character);
        Assert.Equal(0, calls);
        character.Pose!.Position = new(64.5f, 0);
        renderer.Draw(character);
        Assert.Equal(1, calls);
        renderer.EndFrame();
    }

    [Fact]
    public void MirroredEquipmentCanReachPastTheNominalExtentAndBeHiddenAgain()
    {
        var character = Figure(8, mirror: true);
        character.Scale = 2;
        var view = Rect2f.FromSize(new Vector2f(2));
        var blade = RenderGraphic.Shape(Circle2D.Create(.25f), new() { Fill = "#ff0000" });
        var weapon = RenderGraphic.Group(blade, blade.Transformed(Similarity2D.FromTranslation(new(7, 0))));
        character.Drawn.Add(Attachment.Graphic("weapon", 0, weapon, stateSlot: "hand")
            .Transformed(Similarity2D.FromTranslation(new(1, 0))));
        Assert.False(character.WorldBounds.Intersects(view));
        Assert.True(character.MayDrawIn(view));
        character.Pose!.SetHidden("hand");
        Assert.False(character.MayDrawIn(view));
        character.Pose.At(new(8, 0), false).SetHidden("hand", false);
        Assert.False(character.MayDrawIn(view));
    }

    [Fact]
    public void StrokeWidthAndTiltedDepthCanReachPastFlatBounds()
    {
        var view = Rect2f.FromSize(new Vector2f(2));
        var shape = Rectangle2D.FromSize(1, 1);
        var paint = new RenderMaterial2D { Outline = new("#ffffff", 2) };
        var placed = Frame3D.FromRotation(new(0, MathF.PI / 2, 0), new(3, 0, 0));
        Assert.False(RenderGraphic.Shape(shape, paint).MayDrawIn(placed, view));
        Assert.True(RenderGraphic.Extrude(shape, paint, 6).MayDrawIn(placed, view));
        Assert.True(RenderGraphic.Solid(MeshGenerators3D.Extrude(shape, 6), paint).MayDrawIn(placed, view));
        var small = RenderGraphic.Place(Frame3D.Identity.WithOrigin(new(1.9f, 0, 0)), Similarity2D.FromScale(.1f));
        Assert.True(RenderGraphic.Shape(shape, paint).MayDrawIn(small, view));
    }

    [Fact]
    public void LimbAndSkinSpanningTheScreenSurviveEvenWithAllAnchorsOutside()
    {
        var skeleton = new Skeleton2D(new Joint2D("root", Skeleton2D.NoParent, default),
            new Joint2D("tip", 0, new(new(-8, 0))))
        { Mounts = [Mount2D.On("base", 0), Mount2D.On("tip", (JointId)1)] };
        var character = new CharacterVisual2D { Pose = CharacterPose.Rest(skeleton).At(new(4, 0), false) };
        var view = Rect2f.FromSize(new Vector2f(2));
        var material = new RenderMaterial2D { Fill = "#ff0000", StrokeWidth = .1f };
        var outline = SimplePolygon2D.Create([new(0, 0), new(1, 0), new(0, 1)]);
        Attachment[] pieces = [
            Attachment.Limb("arm", [0, (JointId)1], material),
            Attachment.Skin("wing", outline, [new(0, default), new((MountId)1, default), new(0, new(0, 1))], material)];
        foreach (var piece in pieces)
        {
            character.Drawn.Clear();
            character.Drawn.Add(piece);
            character.Pose.Position = new(4, 0);
            Assert.True(character.MayDrawIn(view));
            character.Pose.Position = new(12, 0);
            Assert.False(character.MayDrawIn(view));
        }
    }

    [Fact]
    public void AVisibleBladeTrailKeepsTheCharacterPassAlive()
    {
        var character = Figure(20);
        var view = Rect2f.FromSize(new Vector2f(2));
        var trail = new BladeSwoosh();
        character.Underlay = trail;
        Assert.False(character.MayDrawIn(view));
        trail.Record(0, new(-20, 0), new(-19, 0), true);
        trail.Record(.01f, new(-20, 0), new(-20, 1), true);
        Assert.True(character.MayDrawIn(view));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VertexEffectsCanMoveOffscreenCharacterArtIntoView(bool skinned)
    {
        using var graphics = new GraphicsTestContext(DepthFormat.Depth24);
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        var skeleton = new Skeleton2D(new Joint2D("root", Skeleton2D.NoParent, default)) { Mounts = [Mount2D.On("body", 0)] };
        var character = new CharacterVisual2D { Pose = CharacterPose.Rest(skeleton).At(new(100, 0), false) };
        var wave = new WaveEffect2D(new(-100, 0), default, 0, MathF.PI / 2);
        var shape = SimplePolygon2D.Create([new(-4, -4), new(4, -4), new(0, 4)]);
        var paint = new RenderMaterial2D { Fill = "#ff0000" };
        character.Drawn.Add(skinned
            ? Attachment.Skin("wing", shape, [.. shape.Vertices.ToArray().Select(p => new SkinCorner(0, p))], paint, effects: [wave])
            : Attachment.Shape("badge", 0, shape, paint, effects: [wave]));

        renderer.BeginFrame(128, 128);
        Assert.False(character.WorldBounds.Intersects(renderer.View.VisibleWorldBounds));
        renderer.Clear(Color4b.White);
        renderer.Draw(character);
        renderer.EndFrame();

        Assert.Equal(Color4b.Red, graphics.ReadPixels()[64 * 128 + 64]);
    }
}
