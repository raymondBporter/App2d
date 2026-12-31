using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using System.Runtime.InteropServices;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class MetalShieldRenderingTests
{
    [Fact]
    public void KnightsCarryTheSameFourShieldsAtGuard()
    {
        int[] seeds = [8, 12, 6, 4];
        var shields = WeaponCatalog.All.Where(item => item.IsShield).ToArray();
        const int cell = 300, height = 680, scale = 156;
        var width = seeds.Length * cell;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        var drawn = new List<Attachment>();
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var i = 0; i < seeds.Length; i++)
            {
                var knight = Roster.SkeletonKnight.Loadout!(seeds[i]).Character;
                var face = shields[i].Part!.Visual;
                Assert.Same(face, Assert.Single(Assert.Single(knight.Worn).Pieces).Visual);
                var x = i * cell + cell / 2;
                scene.Clear();
                face.Paint(scene, Frame3D.Identity);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, new(x, 145), 174), Matrix.Identity);
                var pose = CharacterPose.Sample(knight.Skeleton, knight.Clip(CharacterAnimator.Idle)!, .3f);
                drawn.Clear();
                knight.AppendDrawn(drawn, pose);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, CollectionsMarshal.AsSpan(drawn), .3f);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, new(x - 31, height - 28), scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "shield-knights.png"));
        }
    }

    [Fact]
    public void AllFourShieldsHaveSolidFacesEdgesAndBacks()
    {
        var shields = WeaponCatalog.All.Where(item => item.IsShield).ToArray();
        Assert.Equal(4, shields.Length);
        float[] angles = [0, -1.16f, -MathF.PI / 2, -MathF.PI];
        const int cell = 300, row = 300, scale = 185;
        int width = shields.Length * cell, height = angles.Length * row;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh { PixelsPerUnit = scale };
        var background = new Color4b(31, 40, 55);
        using (graphics.Device.UseRenderTarget(target, background))
        {
            for (var i = 0; i < shields.Length; i++)
                for (var j = 0; j < angles.Length; j++)
                {
                    scene.Clear();
                    shields[i].Part!.Visual.Paint(scene, Frame3D.FromRotation(new(0, angles[j], 0)));
                    var anchor = new Vector2f(i * cell + cell / 2, j * row + row / 2);
                    renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
                }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "metal-shields.png"));
        }
        var pixels = new Color4b[cell * row];
        for (var i = 0; i < shields.Length; i++)
            for (var j = 0; j < angles.Length; j++)
            {
                target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, j * row, cell, row), pixels, 0, pixels.Length);
                Assert.True(pixels.Count(pixel => pixel != background) > 900, $"{shields[i].Name} disappeared at {angles[j]}.");
            }
    }
}
