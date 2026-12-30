using App2d.Core;
using App2d.Core.Characters;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Hosting;
using App2d.Core.Input;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Physics;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Rendering;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class GameRenderPassTests
{
    [Fact]
    public void GameCanReplaceItsPhysicsWorld()
    {
        using var game = new TestGame();
        Assert.Null(game.PhysicsWorld);
        var world = new PhysicsWorld2D();
        game.AttachWorld(world);
        Assert.Same(world, game.PhysicsWorld);

        var next = new PhysicsWorld2D();
        game.AttachWorld(next);
        Assert.Same(next, game.PhysicsWorld);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DebugGridOverlaysGameAndStaysBelowUiEvenWhenGameGraphicsAreHidden(bool drawGraphics)
    {
        using var graphics = new GraphicsTestContext();
        using var game = new TestGame();
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        game.DrawGraphics = drawGraphics;
        var background = drawGraphics ? Color4b.Red : new Color4b(24, 27, 36);

        // The grid starts disabled, and its toggle is independent of the graphics toggle.
        var withoutGrid = Render();
        Assert.Equal(background, At(withoutGrid, 64, 80));
        game.DrawGrid = true;
        var withGrid = Render();
        Assert.True(At(withGrid, 64, 80).G > background.G);
        Assert.Equal(background, At(withGrid, 80, 80));
        Assert.Equal(Color4b.Blue, At(withGrid, 64, 16)); // UI covers the grid's vertical axis.
        Assert.Equal(drawGraphics ? ["game", "debug", "ui"] : ["debug", "ui"], game.Passes);

        // World diagnostics use the game camera; screen UI does not move with it.
        game.Camera.Position = new Vector2f(13, 9);
        var moved = Render();
        Assert.True(At(moved, 51, 80).G > background.G);
        Assert.Equal(background, At(moved, 64, 80));
        Assert.Equal(Color4b.Blue, At(moved, 64, 16));

        game.DrawGrid = false;
        Assert.Equal(background, At(Render(), 51, 80));

        Color4b[] Render()
        {
            game.Passes.Clear();
            renderer.BeginFrame(128, 128);
            game.RenderFrame(renderer, default);
            renderer.EndFrame();
            return graphics.ReadPixels();
        }
    }

    [Fact]
    public void TheCollisionOverlayDrawsEveryColliderThatIsOnWithSolidAndSensorApart()
    {
        using var graphics = new GraphicsTestContext();
        using var game = new TestGame { DrawGraphics = false, DrawCollisionShapes = true };
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        var world = new PhysicsWorld2D();
        game.AttachWorld(world);
        world.AddBody(Rectangle2D.FromSize(20, 20), Similarity2D.FromTranslation(new(-40, 0)), BodyMotionType2D.Static);
        // Not a body at all: the overlay shows what the collision system holds, whoever put it there.
        var sensor = world.CollisionSystem.AddCollider(Rectangle2D.FromSize(20, 20), ColliderMobility2D.Dynamic);
        sensor.IsSensor = true;
        var off = world.CollisionSystem.AddCollider(Rectangle2D.FromSize(20, 20), Similarity2D.FromTranslation(new(40, 0)));
        off.IsEnabled = false;

        renderer.BeginFrame(128, 128);
        game.RenderFrame(renderer, default);
        renderer.EndFrame();
        var pixels = graphics.ReadPixels();

        var background = new Color4b(24, 27, 36);
        var (solid, sensed) = (At(pixels, 24, 64), At(pixels, 64, 64));
        Assert.True(solid.G > solid.R + 20, $"A solid collider is tinted green, not {solid}.");
        Assert.True(sensed.R > sensed.B + 10 && sensed.R > solid.R + 10, $"A sensor is tinted amber, not {sensed}.");
        Assert.Equal(background, At(pixels, 104, 64));

        game.DrawCollisionShapes = false;
        renderer.BeginFrame(128, 128);
        game.RenderFrame(renderer, default);
        renderer.EndFrame();
        Assert.Equal(background, At(graphics.ReadPixels(), 24, 64));
    }

    [Fact]
    public void SkeletonOverlayFollowsTheDisplayedPoseWithGraphicsOff()
    {
        using var graphics = new GraphicsTestContext();
        using var game = new TestGame { DrawGraphics = false, DrawSkeletons = true };
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        var skeleton = new Skeleton2D(new("root", Skeleton2D.NoParent, default),
            new("tip", (JointId)0, new(new(8, 0))));
        var pose = CharacterPose.Rest(skeleton).At(new(5, 4), mirror: true);
        var character = new CharacterVisual2D { Pose = pose, Scale = 4 };
        var group = new RenderGroup2D { character };
        game.Scene.Add(group);

        var pixels = Render();
        Assert.Equal(DebugTheme.SkeletonJoint, At(pixels, 84, 48));
        Assert.Equal(DebugTheme.SkeletonBone, At(pixels, 68, 48));
        Assert.Equal(DebugTheme.SkeletonJoint, At(pixels, 52, 48));

        pose.At(new(5, 4), mirror: false);
        pixels = Render();
        Assert.Equal(DebugTheme.Background, At(pixels, 52, 48));
        Assert.Equal(DebugTheme.SkeletonJoint, At(pixels, 116, 48));

        group.IsVisible = false;
        Assert.Equal(DebugTheme.Background, At(Render(), 84, 48));
        group.IsVisible = true;
        game.DrawSkeletons = false;
        Assert.Equal(DebugTheme.Background, At(Render(), 84, 48));

        Color4b[] Render()
        {
            renderer.BeginFrame(128, 128);
            game.RenderFrame(renderer, default);
            renderer.EndFrame();
            return graphics.ReadPixels();
        }
    }

    private static Color4b At(Color4b[] pixels, int x, int y) => pixels[y * 128 + x];

    private sealed class TestGame : Game2D
    {
        public List<string> Passes { get; } = [];

        public void AttachWorld(PhysicsWorld2D world) => PhysicsWorld = world;

        public TestGame() => Scene.Add(new WorldObject2D(
            Rectangle2D.FromSize(512, 512), new SolidColorShader(Color4b.Red)));

        public override void Update(FrameTime time, InputState input)
        {
        }

        public override void Render(Renderer2D renderer)
        {
            Passes.Add("game");
            base.Render(renderer);
        }

        public override void RenderWorldDebug(Renderer2D renderer)
        {
            Passes.Add("debug");
            base.RenderWorldDebug(renderer);
        }

        public override void RenderUI(Renderer2D renderer, FrameTime time)
        {
            Passes.Add("ui");
            renderer.DrawScreenRoundedRectangle(new(56, 0, 72, 32), 0, Color4b.Blue);
            base.RenderUI(renderer, time);
        }
    }
}
