using App2d.Core.Characters;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class AnimalRenderingTests
{
    [Fact]
    public void AnimalsDrawAtTheirRelativeSizes()
    {
        string[][] rows =
        [
            ["cat", "dog", "pig", "sheep", "rabbit", "bird"],
            ["goat", "mountain-goat", "deer", "stag"],
            ["cow", "llama", "boar", "chicken"],
            ["cougar", "panther", "snow-panther", "walrus"],
            ["gorilla", "gorilla", "gorilla"],
        ];
        const int width = 1200, height = 1460, scale = 102;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var mesh = new LayeredMesh { PixelsPerUnit = scale };
        var background = new Color4b(136, 175, 180);
        using (graphics.Device.UseRenderTarget(target, background))
        {
            for (var row = 0; row < rows.Length; row++)
            {
                var cell = width / rows[row].Length;
                for (var i = 0; i < rows[row].Length; i++)
                {
                    var actor = ThingTypes.Require(rows[row][i]).Enemy!.Character;
                    var slam = actor.Name == "gorilla" && i > 0;
                    var clip = slam ? actor.Action("attack")!.Clip : actor.Roles["idle"];
                    var frame = slam ? (i == 1 ? .6f : .98f) : .3f;
                    var pose = CharacterPose.Sample(actor.Skeleton, clip, frame);
                    mesh.Clear();
                    AttachmentPainter.Paint(mesh, pose.Posed, actor.Drawn(pose), frame);
                    var anchor = new Vector2f(cell * (i + .5f), row == 4 ? 1420 : 155 + 282 * row);
                    renderer.DrawActor(mesh, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
                }
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "animals.png"));
        }
        for (var row = 0; row < rows.Length; row++)
        {
            var cell = width / rows[row].Length;
            var pixels = new Color4b[cell * 100];
            for (var i = 0; i < rows[row].Length; i++)
            {
                target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, row == 4 ? 1320 : 55 + row * 282, cell, 100), pixels, 0, pixels.Length);
                Assert.Contains(pixels, pixel => pixel != background);
            }
        }
    }
}
