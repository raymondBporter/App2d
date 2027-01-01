using App2d.Core.Characters;
using App2d.Core.Kinematics;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class QuadrupedCoatRenderingTests
{
    [Fact]
    public void BearCoatsRenderOnTheSameRig() =>
        CheckCoats("bears.png", QuadrupedSkeleton.Bear, 200,
            [Roster.Bear, Roster.BlackBear, Roster.GrizzlyBear, Roster.PolarBear],
            ["#744832", "#222733", "#463331", "#fff9e6"]);

    [Fact]
    public void WolfCoatsRenderOnTheSameRig() =>
        CheckCoats("wolves.png", QuadrupedSkeleton.Wolf, 231,
            [Roster.DireWolf, Roster.TimberWolf, Roster.Wolf, Roster.WhiteWolf],
            ["#484452", "#bd8350", "#91969c", "#edf5fc"]);

    private static void CheckCoats(string file, Skeleton2D skeleton, int originX, EnemyType[] animals, string[] coats)
    {
        const int cell = 390, height = 260, scale = 119;
        var width = cell * animals.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var mesh = new LayeredMesh { PixelsPerUnit = scale };
        var pose = CharacterPose.Sample(skeleton, QuadrupedClips.Idle, .3f);
        using (graphics.Device.UseRenderTarget(target, new Color4b(112, 139, 155)))
        {
            for (var i = 0; i < animals.Length; i++)
            {
                var actor = animals[i].Character;
                Assert.Same(skeleton, actor.Skeleton);
                mesh.Clear();
                AttachmentPainter.Paint(mesh, pose.Posed, actor.Drawn(pose), .3f);
                var anchor = new Vector2f(cell * i + originX, height - 27);
                renderer.DrawActor(mesh, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, file));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < animals.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb(coats[i]), pixels);
        }
    }
}
