using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using Microsoft.Xna.Framework.Graphics;
using System.Runtime.InteropServices;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class UndeadRenderingTests
{
    [Fact]
    public void SkullAndBonesRemainVisibleWithWeaponsAndRobe()
    {
        EnemyType[] cast = [Roster.Skeleton, Roster.SkeletonKnight.Loadout!(3), Roster.SkeletonMage, Roster.SkeletonArcher.Loadout!(6)];
        const int cell = 340, height = 460, scale = 175;
        var width = cell * cast.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var drawn = new List<Attachment>();
        var scene = new LayeredMesh();
        using (graphics.Device.UseRenderTarget(target, new Color4b(39, 49, 68)))
        {
            for (var i = 0; i < cast.Length; i++)
            {
                var character = cast[i].Character;
                var clip = i switch
                {
                    0 => HumanoidClips.Walk,
                    1 => character.Clip(CharacterAnimator.Idle)!,
                    _ => character.Action(CharacterAnimator.Attack)!.Clip,
                };
                var time = clip.Duration * (i switch { 0 => .12f, 2 => .93f, 3 => .5f, _ => .34f });
                var pose = CharacterPose.Sample(character.Skeleton, clip, time);
                drawn.Clear();
                character.AppendDrawn(drawn, pose);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, CollectionsMarshal.AsSpan(drawn), time);
                var anchor = new Vector2f(i * cell + 131, height - 35);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "skeletons.png"));
        }
        var pixels = new Color4b[cell * height];
        for (var i = 0; i < cast.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cell, 0, cell, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb("#fff1cc"), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb("#ff893e"), pixels);
        }
    }
}
