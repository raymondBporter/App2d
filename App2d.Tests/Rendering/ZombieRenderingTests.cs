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

    [Fact]
    public void DiseasedCorpseAndHeadlessMutantRenderAcrossTheirPoses()
    {
        const int cell = 310, rowHeight = 380, scale = 158, cols = 4, width = cell * cols, height = rowHeight * 2;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };

        var zombie = Roster.Zombie.Character;
        var corpse = Roster.DiseasedCorpse.Character;
        var mutant = Roster.Mutant.Character;
        var hero = Roster.Hero;

        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            // Row 0: Zombie reference, then Diseased Corpse idle / walk / swipe.
            Draw(zombie, ZombieClips.Idle, 0f, 0, 0);
            Draw(corpse, ZombieClips.Idle, 0f, 1, 0);
            Draw(corpse, ZombieClips.Walk, .32f, 2, 0);
            Draw(corpse, ZombieClips.Swipe, .48f, 3, 0);

            // Row 1: Hero reference, then Mutant idle / walk / right punch strike.
            Draw(hero, hero.Clip("idle")!, 0f, 0, 1);
            Draw(mutant, HumanoidClips.Idle, 0f, 1, 1);
            Draw(mutant, HumanoidClips.HeavyWalk, .32f, 2, 1);
            Draw(mutant, HumanoidClips.RightPunch, .10f, 3, 1);

            void Draw(Combatant actor, Core.Animation.SkeletonClip2D clip, float time, int col, int row)
            {
                var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
                var anchor = new Vector2f(col * cell + 110, (row + 1) * rowHeight - 28);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "diseased-and-mutant.png"));
        }

        var pixels = new Color4b[cell * rowHeight];
        for (var col = 1; col < cols; col++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * col, 0, cell, rowHeight), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#649c49"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#a8e838"), pixels);

            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * col, rowHeight, cell, rowHeight), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb(MutantBody.Flesh), pixels);
        }
    }
}
