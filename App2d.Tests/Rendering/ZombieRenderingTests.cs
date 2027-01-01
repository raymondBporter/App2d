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

    [Fact]
    public void LichRendersHunchedInTatteredGreyRobesWithGnarledStaff()
    {
        const int cell = 330, height = 400, scale = 158, cols = 4, width = cell * cols;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };

        var hero = Roster.Hero;
        var lich = Roster.Lich.Character;
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            Draw(hero, hero.Clip("idle")!, 0f, 0);
            Draw(lich, LichClips.Idle, 0f, 1);
            Draw(lich, LichClips.Walk, .32f, 2);
            Draw(lich, LichClips.Cast, .35f, 3);

            void Draw(Combatant actor, Core.Animation.SkeletonClip2D clip, float time, int col)
            {
                var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
                var anchor = new Vector2f(col * cell + 115, height - 30);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "lich.png"));
        }

        var pixels = new Color4b[cell * height];
        for (var col = 1; col < cols; col++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * col, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb(LichBody.RobeLight), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb(LichBody.RobeMid), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb(LichBody.EyeGlow), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#3ec7b6"), pixels);
        }
    }

    [Fact]
    public void SkeletonMagiIsRedTintedAndUnrobed()
    {
        var magi = Roster.SkeletonMagi.Character;
        Assert.DoesNotContain(magi.Body, part => part.Name.StartsWith("robe-", StringComparison.Ordinal));
        Assert.Empty(magi.Worn);

        const int cell = 280, height = 380, scale = 158, cols = 3, width = cell * cols;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };

        Combatant[] cast = [Roster.Skeleton.Character, Roster.SkeletonMage.Character, magi];
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var col = 0; col < cols; col++)
            {
                var actor = cast[col];
                var clip = col == 2 ? HumanoidClips.EnergyBlast : HumanoidClips.Idle;
                var time = col == 2 ? .3f : 0f;
                var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
                var anchor = new Vector2f(col * cell + cell / 2f, height - 28);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "skeleton-magi.png"));
        }

        var pixels = new Color4b[cell * height];
        target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * 2, 0, cell, height), pixels, 0, pixels.Length);
        Assert.Contains(ColorExtensions.FromHexRgb(UndeadBody.RedIvory), pixels);
        Assert.Contains(ColorExtensions.FromHexRgb(UndeadBody.RedShade), pixels);
        Assert.Contains(ColorExtensions.FromHexRgb(UndeadBody.RedEmber), pixels);
    }
}
