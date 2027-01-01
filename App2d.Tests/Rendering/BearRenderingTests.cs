using App2d.Core.Characters;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class BearRenderingTests
{
    [Fact]
    public void BearCoatsRenderOnTheSameRig()
    {
        const int cell = 390, height = 260, scale = 119;
        EnemyType[] bears = [Roster.Bear, Roster.GrizzlyBear, Roster.PolarBear];
        string[] coats = ["#744832", "#463331", "#fff9e6"];
        var width = cell * bears.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var mesh = new LayeredMesh { PixelsPerUnit = scale };
        var pose = CharacterPose.Sample(QuadrupedSkeleton.Bear, QuadrupedClips.Idle, .3f);
        using (graphics.Device.UseRenderTarget(target, new Color4b(112, 139, 155)))
        {
            for (var i = 0; i < bears.Length; i++)
            {
                var actor = bears[i].Character;
                Assert.Same(QuadrupedSkeleton.Bear, actor.Skeleton);
                mesh.Clear();
                AttachmentPainter.Paint(mesh, pose.Posed, actor.Drawn(pose), .3f);
                var anchor = new Vector2f(cell * i + 200, height - 27);
                renderer.DrawActor(mesh, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "bears.png"));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < bears.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb(coats[i]), pixels);
        }
    }
}
