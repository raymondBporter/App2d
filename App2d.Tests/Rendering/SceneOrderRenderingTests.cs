using App2d.Core.Characters;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Rendering;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Tests.Rendering;

/// <summary>What ends up on top: layers among things, the order of parts within one thing, and characters among both.</summary>
[Collection("Graphics")]
public sealed class SceneOrderRenderingTests
{
    private static WorldObject2D Square(float size, Color4b color, Vector2f position = default) =>
        new(Rectangle2D.Builder.CreateFromSize(size, size), new SolidColorShader(color)) { Position = position };

    private static Color4b At(Color4b[] pixels, int x, int y) => pixels[y * 128 + x];

    private static Color4b[] Render(GraphicsTestContext graphics, Renderer2D renderer, Scene2D scene)
    {
        renderer.BeginFrame(128, 128, default);
        renderer.Clear(Color4b.White);
        renderer.Draw(scene);
        renderer.EndFrame();
        return graphics.ReadPixels();
    }

    [Fact]
    public void ThingsAreDrawnByLayerAndThenInTheOrderTheyWereAdded()
    {
        var (a, b, c, d) = (Square(1, Color4b.Red), Square(1, Color4b.Lime), Square(1, Color4b.Blue), Square(1, Color4b.Black));
        var scene = new Scene2D { { a, 5 }, { b, 1 }, { c, 5 }, d };

        Assert.Equal([d, b, a, c], scene);
        Assert.Equal((0, 1, 5), (scene.LayerOf(d), scene.LayerOf(b), scene.LayerOf(c)));
        Assert.True(scene.Remove(a));
        Assert.False(scene.Remove(a));
        scene.Add(a, 1);
        Assert.Equal([d, b, a, c], scene);
        Assert.ThrowsAny<ArgumentException>(() => scene.Add(a, 9));
    }

    [Fact]
    public void AHigherLayerCoversALowerOneWhicheverWasAddedFirst()
    {
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        var scene = new Scene2D { { Square(40, Color4b.Lime), 2 }, { Square(80, Color4b.Red), 1 }, Square(120, Color4b.Blue) };

        var pixels = Render(graphics, renderer, scene);

        Assert.Equal(Color4b.Lime, At(pixels, 64, 64));
        Assert.Equal(Color4b.Red, At(pixels, 64, 30));
        Assert.Equal(Color4b.Blue, At(pixels, 64, 8));
    }

    [Fact]
    public void ThePartsOfOneThingStayTogetherAndKeepTheirOwnOrder()
    {
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        // Two things side by side on one layer, each a dark edge under a light fill. With the parts of each kept together the
        // second thing's edge covers the first thing's fill where they overlap; were all edges drawn before all fills it could not.
        RenderGroup2D Mark(float x) => [Square(40, Color4b.Black, new(x, 0)), Square(30, Color4b.Yellow, new(x, 0))];
        var (first, second) = (Mark(-10), Mark(10));
        var scene = new Scene2D { first, second };

        var pixels = Render(graphics, renderer, scene);

        Assert.Equal(Color4b.Yellow, At(pixels, 50, 64));
        Assert.Equal(Color4b.Black, At(pixels, 57, 64));
        Assert.Equal(Color4b.Yellow, At(pixels, 74, 64));
        Assert.Equal(4, scene.WorldObjects.Count());

        second.IsVisible = false;
        Assert.Equal(Color4b.Yellow, At(Render(graphics, renderer, scene), 57, 64));
    }

    [Fact]
    public void ACharacterCoversWhatIsDrawnBeforeItAndIsCoveredByWhatIsDrawnAfter()
    {
        using var graphics = new GraphicsTestContext(DepthFormat.Depth24);
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        var character = Roster.ClubCaveman.Character;
        var pose = CharacterPose.Sample(character.Skeleton, character.Action("attack")!.Clip, 0).At(Vector2f.Zero, 1);
        var figure = new CharacterVisual2D { Pose = pose, Scale = 30, Position = new(0, -30) };
        character.AppendDrawn(figure.Drawn, pose);

        var alone = Render(graphics, renderer, new Scene2D { figure });
        var inked = Enumerable.Range(0, alone.Length).Where(i => alone[i] != Color4b.White).ToArray();
        Assert.True(inked.Length > 200, "The character should cover a fair part of the frame.");

        // A plain shape drawn first is still waiting in the renderer's batch when the character is drawn.
        var behind = Render(graphics, renderer, new Scene2D { Square(120, Color4b.Red), { figure, 1 } });
        Assert.All(inked, i => Assert.Equal(alone[i], behind[i]));
        Assert.Equal(Color4b.Red, At(behind, 6, 6));

        var inFront = Render(graphics, renderer, new Scene2D { figure, { Square(120, Color4b.Red), 1 } });
        Assert.All(inked, i => Assert.Equal(Color4b.Red, inFront[i]));

        figure.IsVisible = false;
        Assert.All(Render(graphics, renderer, new Scene2D { figure }), pixel => Assert.Equal(Color4b.White, pixel));
    }
}
