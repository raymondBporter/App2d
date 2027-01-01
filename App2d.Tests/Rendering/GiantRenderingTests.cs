using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Equipment.Clothing;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class GiantRenderingTests
{
    [Fact]
    public void GiantsWearTheirOutfitsThroughWindupAndImpact()
    {
        const int width = 1350, rowHeight = 460, scale = 106;
        EnemyType[] giants = [Roster.Jotun, Roster.Ogre, Roster.IceOgre, Roster.Troll, Roster.IceTroll];
        var height = rowHeight * giants.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        using (graphics.Device.UseRenderTarget(target, new Color4b(59, 71, 86)))
        {
            for (var row = 0; row < giants.Length; row++)
            {
                var actor = giants[row].Character;
                var slam = actor.Action("attack")!.Clip;
                var floor = row * rowHeight + 435;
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
        var pixels = new Color4b[250 * rowHeight];
        for (var row = 0; row < giants.Length; row++)
        {
            var outfit = ColorExtensions.FromHexRgb(row switch
            {
                0 => GiantBody.JotunShirtColor,
                1 => PersonWardrobe.HideOchre,
                2 => GiantBody.IceOgreWrapColor,
                3 => PersonWardrobe.HideRusset,
                _ => GiantBody.IceTrollWrapColor,
            });
            var boot = ColorExtensions.FromHexRgb("#754c38");
            var iceOgreSkin = ColorExtensions.FromHexRgb(GiantBody.IceOgreSkinColor);
            var iceTrollSkin = ColorExtensions.FromHexRgb(GiantBody.IceTrollSkinColor);
            foreach (var x in new[] { 325, 765, 1025 })
            {
                var area = new Microsoft.Xna.Framework.Rectangle(x - 125, row * rowHeight, 250, rowHeight);
                target.GetData(0, area, pixels, 0, pixels.Length);
                Assert.Contains(outfit, pixels);
                if (row == 0) Assert.Contains(boot, pixels);
                if (row == 2) Assert.Contains(iceOgreSkin, pixels);
                if (row == 4) Assert.Contains(iceTrollSkin, pixels);
            }
        }
    }
}
