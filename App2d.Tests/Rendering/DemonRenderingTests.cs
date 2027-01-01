using App2d.Core.Animation;
using App2d.Core.Characters;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Effects.Spells;
using App2d.Simulation.Level;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class DemonRenderingTests
{
    [Fact]
    public void HornsAndWingsStayVisibleThroughWalkCastDiveAndSlash()
    {
        const int cell = 530, height = 445, width = cell * 3, scale = 82;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height * 3);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        var actor = Roster.Demon.Character;
        var swing = actor.Action("close-attack")!.Clip;
        using (graphics.Device.UseRenderTarget(target, new Color4b(62, 74, 91)))
        {
            Draw(0, actor.Clip("idle")!, 0);
            Draw(1, actor.Clip("walk")!, .28f);
            Draw(2, DemonClips.Cast, .95f);
            Draw(3, DemonClips.Swoop, .36f);
            Draw(4, DemonClips.Swoop, .88f);
            Draw(5, DemonClips.Swoop, .96f);
            Draw(6, swing, .23f);
            Draw(7, swing, .4f);
            Draw(8, swing, swing.Marker("recover")!.Value);
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } dir)
        {
            Directory.CreateDirectory(dir);
            target.SavePng(Path.Combine(dir, "demon.png"));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < 9; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i % 3 * cell, i / 3 * height, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#fff3cd"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#9e2b27"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#dc302a"), pixels);
        }

        void Draw(int i, SkeletonClip2D clip, float time)
        {
            var pose = CharacterPose.Sample(actor.Skeleton, clip, time);
            scene.Clear();
            AttachmentPainter.Paint(scene, pose.Posed, actor.Drawn(pose), time);
            var origin = new Vector2f(i % 3 * cell + 265, i / 3 * height + 414);
            renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, target.Height, origin, scale), Matrix.Identity);
            if (clip == DemonClips.Cast)
            {
                const float pixels = scale / WorldUnits.WorldUnitsPerAuthoredUnit;
                var effects = new LayeredMesh { PixelsPerUnit = pixels };
                FireballArt.DrawCast(effects, pose.MountPoint(Roster.Demon.CastMount, default) * WorldUnits.WorldUnitsPerAuthoredUnit, time);
                renderer.DrawActor(effects, LayeredMeshRenderer.Projection(width, target.Height, origin, pixels), Matrix.Identity);
            }
        }
    }
}
