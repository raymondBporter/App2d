using App2d.Core.Characters;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Library.Actors.Snakes;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class RatAndSnakeRenderingTests
{
    [Fact]
    public void GiantRatAndBothRatmenShowTheirEyesAndTails()
    {
        const int cell = 486, height = 384, scale = 130, width = cell * 3;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        EnemyType[] types = [Roster.GiantRat, Roster.Ratman.Loadout!(2), Roster.Ratman.Loadout(621)];
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var i = 0; i < types.Length; i++)
            {
                var actor = types[i].Character;
                var pose = CharacterPose.Sample(actor.Skeleton, actor.Clip("idle")!, .4f);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), .4f);
                var anchor = new Vector2f(i * cell + (i == 0 ? 277 : 196), height - 30);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "ratman.png"));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < types.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * i, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#ff582d"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#b27265"), pixels);
        }
    }

    [Fact]
    public void RatAndSnakeKeepTheirMarkingsThroughApproachAndBite() =>
        CheckBites("giant-rat-and-snake.png", [Roster.GiantRat, Roster.GiantSnake]);

    [Fact]
    public void IceSerpentKeepsItsBlueScalesAndFrostDiamondsThroughTheBite() =>
        CheckBites("ice-serpent.png", [Roster.IceSerpent]);

    private static void CheckBites(string file, EnemyType[] types)
    {
        const int cell = 456, row = 242, scale = 96, width = 3 * cell;
        var height = row * types.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var i = 0; i < types.Length * 3; i++)
            {
                var type = types[i / 3];
                var actor = type.Character;
                var (clip, time) = (type == Roster.GiantRat, i % 3) switch
                {
                    (true, 0) => (QuadrupedClips.Idle, 0f),
                    (true, 1) => (QuadrupedClips.Run, .13f),
                    (true, _) => (QuadrupedClips.Snap, .23f),
                    (false, 0) => (SnakeClips.Slither, .24f),
                    (false, 1) => (SnakeClips.Bite, .4f),
                    _ => (SnakeClips.Bite, .59f)
                };
                var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
                var anchor = new Vector2f(cell * (i % 3) + cell / 2, row * (1 + i / 3) - 22);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, file));
        }
        var pixels = new Color4b[cell * row];
        for (var i = 0; i < types.Length * 3; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(cell * (i % 3), row * (i / 3), cell, row), pixels, 0, pixels.Length);
            var type = types[i / 3];
            Assert.Contains(ColorExtensions.FromHexRgb(type == Roster.GiantRat ? "#ff582d" : "#ffbb39"), pixels);
            if (type == Roster.IceSerpent)
            {
                Assert.Contains(ColorExtensions.FromHexRgb("#409dd2"), pixels);
                Assert.Contains(ColorExtensions.FromHexRgb("#9ff6ff"), pixels);
            }
            else
                Assert.Contains(ColorExtensions.FromHexRgb(type == Roster.GiantRat ? "#776959" : "#418c60"), pixels);
        }
    }
}
