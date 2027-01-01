using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Library.Actors.Spiders;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class SpiderRenderingTests
{
    [Fact]
    public void GiantSpiderShowsAllPosesAndScaleBesideHero()
    {
        const int cell = 380, height = 340, scale = 115, cells = 6, width = cell * cells;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };

        var spider = Roster.GiantSpider.Character;
        var hero = Roster.Hero;
        (SkeletonClip2D Clip, float Time)[] poses =
        [
            (SpiderClips.Idle, 0f),
            (SpiderClips.Walk, .15f),
            (SpiderClips.Bite, .26f),
            (SpiderClips.Bite, .44f),
            (SpiderClips.Death, .50f),
        ];

        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            // Cell 0: Hero beside Giant Spider to verify 3/4 height scale.
            var heroPose = CharacterPose.Sample(hero.Skeleton, hero.Clip("idle")!, 0f);
            scene.Clear();
            AttachmentPainter.Paint(scene, heroPose.Posed, hero.Drawn(heroPose), 0f);
            renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, new Vector2f(58, height - 34), scale), Matrix.Identity);

            var spiderRest = CharacterPose.Sample(spider.Skeleton, SpiderClips.Idle, 0f);
            scene.Clear();
            AttachmentPainter.Paint(scene, spiderRest.Posed, spider.Drawn(spiderRest), 0f);
            renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, new Vector2f(248, height - 34), scale), Matrix.Identity);

            // Cells 1..5: Idle, Walk, Bite rear-up, Bite lunge, Death.
            for (var i = 0; i < poses.Length; i++)
            {
                var (clip, time) = poses[i];
                var pose = CharacterPose.Sample(spider.Skeleton, clip, time);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, spider.Drawn(pose), time);
                var anchor = new Vector2f(cell * (i + 1) + cell / 2f, height - 34);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "giant-spider.png"));
        }

        var pixels = new Color4b[cell * height];
        for (var i = 0; i < cells; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * i, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#342d3d"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#ff4a2b"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#c43b3b"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#84df3c"), pixels);
        }
    }
}
