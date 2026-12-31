using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Rendering;
using Microsoft.Xna.Framework.Graphics;
using System.Numerics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class CharacterLayerRenderingTests
{
    [Fact]
    public void PackedVerticesKeepTheirAttributesAndUseTheCurrentDepthMapping()
    {
        var mesh = new LayeredMesh { Depth = new(2f, .5f) };
        mesh.Vertex(new Vector3f(3, -4, 6), Color4b.Red, new(.25f, .75f), -1);
        mesh.Vertex(new Vector3f(1, 2, -3), Color4b.Blue, default, 2);

        var first = mesh.Buffer[0];
        Assert.Equal(new Microsoft.Xna.Framework.Vector3(3, -4, 1), first.Position);
        Assert.Equal(Color4b.Red, first.Color);
        Assert.Equal(new Microsoft.Xna.Framework.Vector2(.25f, .75f), first.TextureCoordinate);
        Assert.Equal((1f, 2.5f), mesh.DepthRange);
        mesh.Depth = LayerDepth.Real3D;
        Assert.Equal((-1f, 5f), mesh.DepthRange);
        Assert.Equal(6f, mesh.Vertices[0].Position.Z);
        mesh.Clear();
        Assert.Equal((0f, 0f), mesh.DepthRange);
    }

    [Fact]
    public void FixedCameraEncodesLayersWithoutMovingStoredGeometry()
    {
        var drawing = new LayeredMesh
        {
            Layer = -.3f
        };
        drawing.Triangle(new(-16, -16, 0), new(16, -16, 0), new(0, 16, 0), Color4b.Red);
        drawing.Layer = .3f;
        drawing.Triangle(new(-16, -16, 0), new(16, -16, 0), new(0, 16, 0), Color4b.Blue);
        Assert.All(drawing.Vertices.ToArray(), v => Assert.Equal(0, v.Position.Z));
        Assert.Equal(0, drawing.Min.Z);
        Assert.Equal(0, drawing.Max.Z);

        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, 128, 128, DepthFormat.Depth24, 0);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        using (graphics.Device.UseRenderTarget(target, Color4b.White))
            renderer.Draw(drawing, LayeredMeshRenderer.Projection(128, 128, new(64), 1), Matrix.Identity);
        var pixels = new Color4b[128 * 128];
        target.GetData(pixels);
        Assert.Equal(Color4b.Red, pixels[64 * 128 + 64]);
    }

    [Fact]
    public void LayerOrderBeatsPhysicalZBetweenLayersWhilePhysicalZResolvesReliefWithinALayer()
    {
        var drawing = new LayeredMesh
        {
            // A 3D prop reaching 1m toward the camera on a back arm layer (+0.1) must not poke through a flat torso layer (0).
            Layer = .1f
        };
        drawing.Triangle(new(-44, -16, -1), new(-12, -16, -1), new(-28, 16, -1), Color4b.Blue);
        drawing.Layer = 0;
        drawing.Triangle(new(-44, -16), new(-12, -16), new(-28, 16), Color4b.Red);

        // Within the same layer, physical Z still resolves 3D front-vs-back self-occlusion.
        drawing.Layer = .1f;
        drawing.Triangle(new(12, -16, .2f), new(44, -16, .2f), new(28, 16, .2f), Color4b.Blue);
        drawing.Triangle(new(12, -16, -.2f), new(44, -16, -.2f), new(28, 16, -.2f), Color4b.Lime);

        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, 128, 128, DepthFormat.Depth24, 0);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        using (graphics.Device.UseRenderTarget(target, Color4b.White))
            renderer.Draw(drawing, LayeredMeshRenderer.Projection(128, 128, new(64), 1), Matrix.Identity);
        var pixels = new Color4b[128 * 128];
        target.GetData(pixels);
        Assert.Equal(Color4b.Red, pixels[64 * 128 + 36]);
        Assert.Equal(Color4b.Lime, pixels[64 * 128 + 92]);
    }

    [Fact]
    public void CopySpatialToMapsFlatLayersAnd3DSolidsIntoRealWorldZForPerspectiveRendering()
    {
        var pose = Core.Characters.CharacterPose.Rest(PersonSkeleton.Skeleton);
        var mesh = new LayeredMesh();
        AttachmentPainter.Paint(mesh, pose.Posed, Roster.Hero.Drawn(pose));

        var spatial = new TriangleMeshBuilder3D<VertexPositionColorTexture, Color4b, ColoredVertexFactory>();
        mesh.CopySpatialTo(spatial);
        Assert.Equal(mesh.Count, spatial.Count);
        Assert.True(spatial.Max.Z - spatial.Min.Z > .25f);

        using var graphics = new GraphicsTestContext(DepthFormat.Depth24);
        using var renderer = new Renderer3D(graphics.Device);
        var camera = Camera3D.Perspective(new(.4f, 1.1f, 3.2f), new(0, .9f, 0), Vector3f.UnitY, 1f);
        renderer.Clear(Color4b.Black);
        renderer.Draw(spatial, Frame3D.Identity, camera);
        Assert.Contains(graphics.ReadPixels(), pixel => pixel != Color4b.Black);
    }

    [Fact]
    public void GraphicVisual2DRendersComposite2DAnd3DGraphicsWithoutASkeleton()
    {
        var backdrop = RenderGraphic.Shape(Circle2D.Create(24f), new() { Fill = "#0000ff" }, layer: .2f);
        var relief = RenderGraphic.Extrude(Rectangle2D.FromSize(20f, 20f), new() { Fill = "#ff0000" }, 10f, layer: -.1f);
        var visual = new GraphicVisual2D(RenderGraphic.Group(backdrop, relief))
        {
            Rotation3D = Quaternion.CreateFromAxisAngle(Vector3.UnitY, .35f)
        };
        var scene = new Scene2D
        {
            visual
        };

        using var graphics = new GraphicsTestContext(DepthFormat.Depth24);
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        renderer.BeginFrame(128, 128);
        renderer.Clear(Color4b.White);
        scene.Draw(renderer);
        renderer.EndFrame();

        var pixels = graphics.ReadPixels();
        var center = pixels[64 * 128 + 64];
        Assert.True(center.R > 120 && center.B == 0);
        Assert.Contains(pixels, pixel => pixel == Color4b.Blue);
    }

    [Fact]
    public void ScissorRectClipsDrawsAndMultiActorFramesShareOneDepthClearWhilePreservingDrawOrder()
    {
        using var graphics = new GraphicsTestContext(DepthFormat.Depth24);
        using var charRenderer = new PointCharacterRenderer(graphics.Device);
        var fullQuad = new LayeredMesh();
        fullQuad.Triangle(new(0, 0, 0), new(128, 0, 0), new(128, 128, 0), Color4b.Red);
        fullQuad.Triangle(new(0, 0, 0), new(128, 128, 0), new(0, 128, 0), Color4b.Red);

        var savedScissor = new Microsoft.Xna.Framework.Rectangle(4, 5, 60, 70);
        graphics.Device.ScissorRectangle = savedScissor;
        graphics.Device.Clear(Color4b.White);
        charRenderer.Draw(fullQuad, LayeredMeshRenderer.DeviceProjection(128, 128), Matrix.Identity,
            writeDepth: false, scissor: new(32, 32, 32, 32));
        Assert.Equal(savedScissor, graphics.Device.ScissorRectangle);
        var clippedPixels = graphics.ReadPixels();
        Assert.Equal(Color4b.Red, clippedPixels[48 * 128 + 48]);
        Assert.Equal(Color4b.White, clippedPixels[16 * 128 + 16]);
        Assert.Equal(Color4b.White, clippedPixels[80 * 128 + 80]);

        // Three actors in one Renderer2D frame: back actor with near relief (-0.4 layer), overlapping front actor
        // whose far layer (+0.4) must still paint over the back actor, one disjoint actor, and one offscreen actor.
        var backActor = new GraphicVisual2D(RenderGraphic.Group(
            RenderGraphic.Shape(Rectangle2D.FromSize(36f, 36f), new() { Fill = "#0000ff" }, layer: -.4f),
            RenderGraphic.Shape(Rectangle2D.FromSize(36f, 36f), new() { Fill = "#00ffff" }, layer: .2f)))
        {
            Transform = Similarity2D.FromTranslation(new(-18f, 0f))
        };
        var overlappingFrontActor = new GraphicVisual2D(RenderGraphic.Group(
            RenderGraphic.Shape(Rectangle2D.FromSize(36f, 36f), new() { Fill = "#ff0000" }, layer: .4f),
            RenderGraphic.Shape(Rectangle2D.FromSize(16f, 16f), new() { Fill = "#00ff00" }, layer: -.1f)))
        {
            Transform = Similarity2D.FromTranslation(new(-6f, 0f))
        };
        var disjointActor = new GraphicVisual2D(RenderGraphic.Shape(Rectangle2D.FromSize(18f, 18f), new() { Fill = "#ffff00" }))
        {
            Transform = Similarity2D.FromTranslation(new(42f, 0f))
        };
        var offscreenActor = new GraphicVisual2D(RenderGraphic.Shape(Rectangle2D.FromSize(20f, 20f), new() { Fill = "#ff00ff" },
            effects: [new WaveEffect2D(new(2, 0), default, 0, MathF.PI / 2)]))
        {
            Transform = Similarity2D.FromTranslation(new(400f, 0f))
        };

        var scene = new Scene2D
        {
            { backActor, 0 },
            { overlappingFrontActor, 0 },
            { disjointActor, 0 },
            { offscreenActor, 0 }
        };

        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        renderer.BeginFrame(128, 128);
        renderer.Clear(Color4b.White);
        scene.Draw(renderer);
        renderer.EndFrame();

        Assert.NotNull(renderer.CharacterRenderer);
        Assert.Equal(1, renderer.CharacterRenderer!.DepthClearCount);
        Assert.Equal(3, renderer.CharacterRenderer.MeshUploadCount);

        var framePixels = graphics.ReadPixels();
        // Overlap center at world (-6, 0) -> screen (58, 64): front actor's near green (-0.1) beats its far red (+0.4) and back actor's blue (-0.4).
        Assert.Equal(Color4b.Lime, framePixels[64 * 128 + 58]);
        // Overlap rim at world (8, 0) -> screen (72, 64): front actor's far red (+0.4) still paints over back actor's near blue (-0.4).
        Assert.Equal(Color4b.Red, framePixels[64 * 128 + 72]);
        // Uncovered left side of back actor at world (-30, 0) -> screen (34, 64): back actor's near blue (-0.4) beats its far cyan (+0.2).
        Assert.Equal(Color4b.Blue, framePixels[64 * 128 + 34]);
        // Disjoint actor at world (42, 0) -> screen (106, 64): yellow.
        Assert.Equal(new Color4b(255, 255, 0), framePixels[64 * 128 + 106]);
    }
}
