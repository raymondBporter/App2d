using App2d.Core.Characters;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class OrcRenderingTests
{
    [Fact]
    public void OrcsShowTheirTusksEyesAndStaff()
    {
        const int cell = 410, height = 460, scale = 168, width = cell * 3;
        EnemyType[] types = [Roster.Orc, Roster.OrcKnight, Roster.OrcMagi];
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var i = 0; i < types.Length; i++)
            {
                var actor = types[i].Character;
                var pose = CharacterPose.Sample(actor.Skeleton, actor.Clip("idle")!, .35f);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), .35f);
                var anchor = new Vector2f(i * cell + 151, height - 36);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "orcs.png"));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < types.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#fff0bd"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb(i == 2 ? "#7effdf" : "#ffbf39"), pixels);
            if (i == 2) Assert.Contains(ColorExtensions.FromHexRgb("#3ec7b6"), pixels);
        }
    }
}
