using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Library.Actors.Elementals;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class WaterElementalRenderingTests
{
    [Fact]
    public void WaterElementalFlowsAcrossIdleBlastAndPunch()
    {
        const int cell = 280, height = 360, scale = 135;
        var actor = Roster.WaterElemental.Character;
        (App2d.Core.Animation.SkeletonClip2D Clip, float Time)[] frames =
        [
            (HumanoidClips.Idle, 0.0f),
            (HumanoidClips.Idle, 0.35f),
            (HumanoidClips.Idle, 0.70f),
            (HumanoidClips.EnergyBlast, 0.45f),
            (HumanoidClips.RightPunch, 0.32f),
        ];

        var width = cell * frames.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };

        using (graphics.Device.UseRenderTarget(target, new Color4b(34, 42, 58)))
        {
            for (var i = 0; i < frames.Length; i++)
            {
                var (clip, time) = frames[i];
                var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
                var anchor = new Vector2f(i * cell + cell * 0.5f, height - 42);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "water-elemental.png"));
        }

        var pixels = new Color4b[cell * height];
        for (var i = 0; i < frames.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(pixels, c => c.B > 180 && c.G > 140 && c.R < 150);
            Assert.Contains(pixels, c => c.B > 230 && c.G > 230 && c.R > 210);
        }
    }

    [Fact]
    public void WaterShotFlowsAcrossTime()
    {
        const int cell = 180, height = 120, scale = 150;
        float[] times = [0f, 0.15f, 0.30f];
        var width = cell * times.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        var shot = ElementalBodies.WaterShot();

        using (graphics.Device.UseRenderTarget(target, new Color4b(34, 42, 58)))
        {
            for (var i = 0; i < times.Length; i++)
            {
                scene.Clear();
                shot.Paint(scene, Frame3D.Identity, 0f, new RenderContext(Time: times[i]));
                var anchor = new Vector2f(i * cell + cell * 0.58f, height * 0.5f);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "water-shot.png"));
        }

        var pixels = new Color4b[cell * height];
        for (var i = 0; i < times.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(pixels, c => c.B > 180 && c.G > 140 && c.R < 150);
        }
    }
}
