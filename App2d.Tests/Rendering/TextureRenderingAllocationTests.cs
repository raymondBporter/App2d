using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Rendering;
using Microsoft.Xna.Framework.Graphics;
using Texture2D = App2d.Core.Rendering.Textures.Texture2D;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class TextureRenderingAllocationTests
{
    [Fact]
    public void WarmRetainedMeshDrawsDoNotAllocateManagedMemory()
    {
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        using var characters = new Core.Rendering.Characters.PointCharacterRenderer(graphics.Device);
        var mesh = Core.Geometry.Meshes.TriangleMesh2D.Create(
            [new(-8, -8), new(8, -8), new(0, 8)], [0, 1, 2]);
        var character = new LayeredMesh(3);
        character.Triangle(new(-8, -8, 0), new(8, -8, 0), new(0, 8, 0), Color4b.White);
        var material = new SolidColorShader(Color4b.White);
        var projection = LayeredMeshRenderer.Projection(128, 128, new(64), 1);
        void Draw()
        {
            for (var iteration = 0; iteration < 300; iteration++)
            {
                renderer.DrawMesh(mesh, material);
                characters.Draw(character, projection, Microsoft.Xna.Framework.Matrix.Identity, writeDepth: false);
            }
        }
        renderer.BeginFrame(128, 128);
        Draw();
        renderer.EndFrame();
        Allocations.AssertNoneMeasured(() =>
        {
            renderer.BeginFrame(128, 128);
            return Allocations.Measure(() =>
            {
                Draw();
                renderer.EndFrame();
            });
        }, "Drawing retained meshes");
        Assert.Equal(1, renderer.MeshUploadCount);
        Assert.Equal(1, characters.MeshUploadCount);
    }

    [Fact]
    public void WarmTextureDrawDoesNotAllocateManagedMemory()
    {
        using var texture = Texture2D.Load(TestAssets.GetPath("Runtime", "environments", "tilesets", "ink-medieval-ground", "fill.png"));
        var worldObject = new WorldObject2D(Rectangle2D.FromSize(64f, 64f),
            new SpriteShader2D(texture, TextureFilter.Point));
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        // Prime MonoGame's dynamic vertex buffer at the measured batch size as well as the texture.
        renderer.BeginFrame(128, 128);
        for (var iteration = 0; iteration < 1_000; iteration++)
        {
            renderer.Draw(worldObject);
        }

        renderer.EndFrame();

        Allocations.AssertNoneMeasured(() =>
        {
            renderer.BeginFrame(128, 128);
            return Allocations.Measure(() =>
            {
                for (var iteration = 0; iteration < 1_000; iteration++)
                {
                    renderer.Draw(worldObject);
                }

                renderer.EndFrame();
            });
        }, "Drawing a texture 1,000 times");
    }
}
