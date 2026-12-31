using App2d.Core.Characters;
using App2d.Core.Library.Actors.Toads;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class ToadRenderingTests
{
    [Fact]
    public void GiantToadFoldsKicksAndLands()
    {
        var toad = Roster.GiantToad.Character;
        float[] times = [0, .21f, .41f, .64f];
        const int cell = 460, height = 400, scale = 128;
        int[] centres = [188, 595, 1195, 1585];
        var width = cell * times.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var i = 0; i < times.Length; i++)
            {
                var pose = CharacterPose.Sample(toad.Skeleton, ToadClips.Hop, times[i]);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, toad.Drawn(pose), times[i]);
                var anchor = new Vector2f(centres[i], i == 2 ? 273 : 359);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "giant-toad.png"));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < times.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#ffcf4d"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#f6db86"), pixels);
        }
    }
}
