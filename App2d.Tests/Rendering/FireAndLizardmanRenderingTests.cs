using App2d.Core.Characters;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class FireAndLizardmanRenderingTests
{
    [Fact]
    public void FireElementalBlazesAcrossIdleAndCast()
    {
        const int cell = 280, height = 380, scale = 132;
        var actor = Roster.FireElemental.Character;
        (App2d.Core.Animation.SkeletonClip2D Clip, float Time)[] frames =
        [
            (HumanoidClips.Idle, 0.0f),
            (HumanoidClips.Idle, 0.22f),
            (HumanoidClips.Idle, 0.44f),
            (HumanoidClips.EnergyBlast, 0.45f),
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
            target.SavePng(Path.Combine(directory, "fire-elemental.png"));
        }

        var pixels = new Color4b[cell * height];
        for (var i = 0; i < frames.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(pixels, c => c.R > 220 && c.G > 110 && c.B < 60);
            Assert.Contains(pixels, c => c.R > 240 && c.G > 235 && c.B > 170);
        }
    }

    [Fact]
    public void LizardmenShowTheirScalesEyesTailsAndRingmail()
    {
        const int cell = 420, height = 380, scale = 135;
        EnemyType[] variants = [Roster.Lizardman.Loadout!(1), Roster.Lizardman.Loadout!(4), Roster.Lizardman.Loadout!(9)];
        var width = cell * variants.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };

        using (graphics.Device.UseRenderTarget(target, new Color4b(34, 42, 58)))
        {
            for (var i = 0; i < variants.Length; i++)
            {
                var actor = variants[i].Character;
                var pose = CharacterPose.Sample(actor.Skeleton, actor.Clip("idle")!, 0.35f);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), 0.35f);
                var anchor = new Vector2f(i * cell + cell * 0.56f, height - 34);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "lizardman.png"));
        }

        var pixels = new Color4b[cell * height];
        for (var i = 0; i < variants.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#4e8c4c"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#ffbf2e"), pixels);
        }
    }
}
