using App2d.Core.Characters;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class AlligatorRenderingTests
{
    [Fact]
    public void AlligatorShowsItsEyeAndTeethThroughTheSnap()
    {
        const int cell = 560, height = 246, scale = 103, width = 2 * cell;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        var actor = Roster.Alligator.Character;
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var i = 0; i < 2; i++)
            {
                var (clip, time) = i == 0 ? (QuadrupedClips.Idle, 0f) : (QuadrupedClips.Chomp, .3f);
                var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
                var anchor = new Vector2f(i * cell + 318, height - 37);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "alligator.png"));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < 2; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * i, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#ffca36"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#ffebc3"), pixels);
        }
    }
}
