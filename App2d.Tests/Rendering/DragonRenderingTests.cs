using App2d.Core.Characters;
using App2d.Core.Library.Actors.Dragons;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class DragonRenderingTests
{
    [Fact]
    public void FireIceAndBoneDragonsRenderDistinctlyAcrossFlightBreathAndSwoop()
    {
        const int cell = 420, row = 340, scale = 82;
        EnemyType[] cast = [Roster.FireDragon, Roster.IceDragon, Roster.BoneDragon, Roster.Drake];
        (string Label, App2d.Core.Animation.SkeletonClip2D Clip, float Time)[] poses =
        [
            ("upstroke", DragonClips.Hover, 0.30f),
            ("downstroke", DragonClips.Hover, 0.72f),
            ("breath", DragonClips.Breath, 0.52f),
            ("swoop", DragonClips.Swoop, 0.85f),
        ];

        var width = cell * poses.Length;
        var height = row * cast.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };

        using (graphics.Device.UseRenderTarget(target, new Color4b(34, 42, 58)))
        {
            for (var r = 0; r < cast.Length; r++)
            {
                var actor = cast[r].Character;
                for (var c = 0; c < poses.Length; c++)
                {
                    var (_, clip, time) = poses[c];
                    var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
                    scene.Clear();
                    AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
                    var anchor = new Vector2f(c * cell + cell * 0.54f, r * row + row - 46);
                    renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
                }
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "dragons.png"));
        }

        string[] expectedHex = ["#c8362a", "#eef6fd", "#fff1cc", "#8c5c38"];
        string[] eyeHex = ["#ffd23c", "#2be0ff", "#ff893e", "#c8e03c"];
        var pixels = new Color4b[cell * row];
        for (var r = 0; r < cast.Length; r++)
        {
            for (var c = 0; c < poses.Length; c++)
            {
                target.GetData(0, new Microsoft.Xna.Framework.Rectangle(c * cell, r * row, cell, row), pixels, 0, pixels.Length);
                Assert.Contains(ColorExtensions.FromHexRgb(expectedHex[r]), pixels);
                Assert.Contains(ColorExtensions.FromHexRgb(eyeHex[r]), pixels);
            }
        }
    }

    [Fact]
    public void DragonBreathProjectilesRenderDistinctly()
    {
        const int cell = 220, height = 140, scale = 140;
        RenderGraphic[] shots = [DragonBody.FireBreath(), DragonBody.IceBreath(), DragonBody.BoneBreath()];
        var width = cell * shots.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };

        using (graphics.Device.UseRenderTarget(target, new Color4b(34, 42, 58)))
        {
            for (var i = 0; i < shots.Length; i++)
            {
                scene.Clear();
                shots[i].Paint(scene, Frame3D.Identity);
                var anchor = new Vector2f(i * cell + cell * 0.56f, height * 0.5f);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }

        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "dragon-projectiles.png"));
        }

        string[] expectedHex = ["#f3471e", "#ffffff", "#c5c8cf"];
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < shots.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb(expectedHex[i]), pixels);
        }
    }
}
