using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class GiantRenderingTests
{
    [Fact]
    public void GiantsWearTheirHidesThroughWindupAndImpact()
    {
        const int width = 1350, height = 920, scale = 106;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        EnemyType[] giants = [Roster.Jotun, Roster.Troll];
        using (graphics.Device.UseRenderTarget(target, new Color4b(59, 71, 86)))
        {
            for (var row = 0; row < giants.Length; row++)
            {
                var actor = giants[row].Character;
                var slam = actor.Action("attack")!.Clip;
                var floor = row * height / 2 + 435;
                Draw(Roster.Hero, Roster.Hero.Clip("idle")!, 0, 85);
                Draw(actor, actor.Clip("idle")!, 0, 325);
                Draw(actor, slam, slam.Marker("strike")!.Value - .1f, 765);
                Draw(actor, slam, slam.Marker("recover")!.Value, 1025);

                void Draw(Combatant character, SkeletonClip2D clip, float time, int x)
                {
                    var pose = CharacterPose.Sample(character.Skeleton, clip, time);
                    scene.Clear();
                    AttachmentPainter.Paint(scene, pose.Posed, character.Drawn(pose), time);
                    renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, new(x, floor), scale), Matrix.Identity);
                }
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "giants.png"));
        }
        var pixels = new Color4b[250 * height / 2];
        for (var row = 0; row < giants.Length; row++)
        {
            var hide = ColorExtensions.FromHexRgb(row == 0 ? PersonWardrobe.HideOchre : PersonWardrobe.HideRusset);
            foreach (var x in new[] { 325, 765, 1025 })
            {
                var area = new Microsoft.Xna.Framework.Rectangle(x - 125, row * height / 2, 250, height / 2);
                target.GetData(0, area, pixels, 0, pixels.Length);
                Assert.Contains(hide, pixels);
            }
        }
    }
}
