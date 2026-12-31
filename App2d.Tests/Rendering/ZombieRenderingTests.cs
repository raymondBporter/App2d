using App2d.Core.Characters;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class ZombieRenderingTests
{
    [Fact]
    public void ZombieShowsItsEyeAndBandagesWhileIdleWalkingAndSwiping()
    {
        const int cell = 310, height = 380, scale = 158, width = cell * 3;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        var actor = Roster.Zombie.Character;
        var samples = new[] { (ZombieClips.Idle, 0f), (ZombieClips.Walk, .32f), (ZombieClips.Swipe, .48f) };
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var i = 0; i < samples.Length; i++)
            {
                var (clip, time) = samples[i];
                var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
                var anchor = new Vector2f(i * cell + 94, height - 28);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "zombie.png"));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < samples.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * i, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#ffe354"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#e6d7ae"), pixels);
        }
    }
}
