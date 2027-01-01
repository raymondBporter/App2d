using App2d.Core;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Hosting;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Core.Tiles;
using App2d.Rendering;
using App2d.Simulation;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Tests.Rendering;
using System.Drawing;
using System.Drawing.Imaging;

namespace App2d.Tests.Game.Simulation;

[Collection("Graphics")]
public sealed class GhostDeathTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "app2d-ghost-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void DyingInGhostModeStaysInPlaceCanWalkAndJumpAndResurrectsAtAnyShrine()
    {
        var world = CreateWorld(ghostDeath: true);
        using (world)
        {
            // Walk right past the first shrine to an open stretch of ground.
            for (var i = 0; i < 40; i++) world.Step(default(PlayerCommand) with { MoveX = 1f });
            var deathPos = world.Player.Position;

            Assert.True(world.Player.TakeDamage(world.Player.Health.Maximum, Vector2f.Zero));
            world.Step(default);

            Assert.False(world.Player.IsAlive);
            Assert.True(world.Player.IsGhost);
            Assert.Equal(0f, world.RestartSeconds);
            Assert.True((world.Player.Position - deathPos).Length() < 40f, "Dying should leave the player where they died instead of teleporting.");

            // Wait past the old respawn duration: the ghost must NOT auto-respawn.
            for (var i = 0; i < 90; i++) world.Step(default);
            Assert.True(world.Player.IsGhost);
            Assert.False(world.Player.IsAlive);

            // Ghost can jump and walk, but cannot attack or take damage.
            var beforeJumpY = world.Player.Position.Y;
            world.Step(default(PlayerCommand) with { JumpHeld = true, LeftWeaponHeld = true });
            for (var i = 0; i < 8; i++) world.Step(default(PlayerCommand) with { JumpHeld = true });
            Assert.True(world.Player.Position.Y > beforeJumpY + 10f, "Ghost must be able to jump.");
            Assert.Equal(AttackKind.Melee, world.Player.CaptureState().Action.Kind);
            Assert.False(world.Player.CaptureState().Action.IsActive, "Ghost must not be able to attack.");
            Assert.False(world.Player.TakeDamage(1, new(100f, 100f)), "Ghost must not take damage.");

            // Land and walk right to the second shrine (at x = 520).
            for (var i = 0; i < 40; i++) world.Step(default);
            var resurrected = false;
            for (var i = 0; i < 300 && !resurrected; i++)
            {
                world.Step(default(PlayerCommand) with { MoveX = 1f });
                resurrected = world.Events.OfType<PlayerResurrected>().Any();
            }

            Assert.True(resurrected, "Touching a shrine as a ghost should resurrect the player.");
            Assert.True(world.Player.IsAlive);
            Assert.False(world.Player.IsGhost);
            Assert.Equal(world.Player.Health.Maximum, world.Player.Health.Current);
            Assert.All(world.Level.SavePoints, shrine => Assert.False(shrine.IsActive));
        }
    }

    [Fact]
    public void PassingAShrineWhileAliveDoesNotLightItUpOrActivateACheckpoint()
    {
        using var world = CreateWorld(ghostDeath: true);
        var activated = false;
        for (var i = 0; i < 200; i++)
        {
            world.Step(default(PlayerCommand) with { MoveX = 1f });
            if (world.Events.OfType<CheckpointActivated>().Any()) activated = true;
        }

        Assert.False(activated);
        Assert.All(world.Level.SavePoints, shrine => Assert.False(shrine.IsActive));
    }

    [Fact]
    public void NonGhostModeStillAutoRespawnsLeavingOtherGamesUnchanged()
    {
        using var world = CreateWorld(ghostDeath: false);
        Assert.True(world.Player.TakeDamage(world.Player.Health.Maximum, Vector2f.Zero));
        world.Step(default);

        Assert.False(world.Player.IsAlive);
        Assert.False(world.Player.IsGhost);
        Assert.True(world.RestartSeconds > 0f);

        var respawned = false;
        for (var i = 0; i < 120 && !respawned; i++)
        {
            world.Step(default);
            respawned = world.Events.OfType<PlayerRespawned>().Any();
        }

        Assert.True(respawned);
        Assert.True(world.Player.IsAlive);
        Assert.False(world.Player.IsGhost);
    }

    [Fact]
    public void GreyscaleWorldDesaturatesWorldAndTexturesWhileKeepingOverlayAndHudColored()
    {
        Directory.CreateDirectory(_folder);
        var pngPath = Path.Combine(_folder, "green.png");
        using (var bitmap = new Bitmap(4, 4, PixelFormat.Format32bppArgb))
        {
            using var g = Graphics.FromImage(bitmap);
            g.Clear(System.Drawing.Color.FromArgb(255, 40, 220, 70));
            bitmap.Save(pngPath, ImageFormat.Png);
        }

        using var graphics = new GraphicsTestContext();
        using var game = new DesaturationTestGame(pngPath);
        using var renderer = new Renderer2D(game.Camera, graphics.Device);

        game.Desaturate = true;
        renderer.BeginFrame(128, 128);
        game.RenderFrame(renderer, default);
        renderer.EndFrame();
        var pixels = graphics.ReadPixels();

        // Background pixel (top-left) is desaturated to single-channel greyscale.
        var bg = Pixel(pixels, 8, 110);
        Assert.Equal(bg.R, bg.G);
        Assert.Equal(bg.G, bg.B);

        // Textured world sprite in the middle-left is desaturated to greyscale.
        var sprite = Pixel(pixels, 32, 64);
        Assert.Equal(sprite.R, sprite.G);
        Assert.Equal(sprite.G, sprite.B);

        // World overlay (shrine glow) on the middle-right stays vivid cyan!
        var overlay = Pixel(pixels, 96, 64);
        Assert.True(overlay.B > overlay.R + 80, $"Expected colored overlay, got {overlay}");

        // HUD bar at the top stays vivid red!
        var hud = Pixel(pixels, 64, 12);
        Assert.True(hud.R > hud.G + 80 && hud.R > hud.B + 80, $"Expected colored HUD, got {hud}");

        static Color4b Pixel(Color4b[] buffer, int x, int y) => buffer[y * 128 + x];
    }

    [Fact]
    public void SideScrollerGameUsesGhostDeathAndDrainsWorldToGreyscale()
    {
        var levelPath = SmokeLevel.Write(Path.Combine(_folder, "level"));
        using var game = new SideScrollerGame(new GameOptions
        {
            Level = levelPath,
            SaveStore = new(Path.Combine(_folder, "save.json")),
            Silent = true
        });
        var input = new InputState();
        game.Camera.SetViewport(1280, 720);
        game.Initialize();
        long tick = 0;

        void Step(int count)
        {
            for (var i = 0; i < count; i++)
            {
                tick++;
                var time = new FrameTime(World.TickSeconds, tick * (double)World.TickSeconds, tick);
                game.Update(time, input);
                input.EndFrame();
                game.AdvancePresentation(time);
            }
        }

        Step(2);
        input.SetKey(Keys.Enter, true);
        Step(1);
        input.SetKey(Keys.Enter, false);
        Step(5);

        Assert.True(game.Session.World.Setup.GhostDeath);
        Assert.True(game.Session.World.Player.TakeDamage(game.Session.World.Player.Health.Maximum, Vector2f.Zero));
        Step(40);

        Assert.True(game.Session.PlayerState.IsGhost);
        Assert.False(game.Session.PlayerState.IsAlive);

        // Render a frame while dead as a ghost (exercising GhostRig, greyscale world, shrine beacon, and HUD).
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(game.Camera, graphics.Device);
        renderer.BeginFrame(256, 144);
        game.RenderFrame(renderer, new FrameTime(World.TickSeconds, tick * (double)World.TickSeconds, tick));
        renderer.EndFrame();
        Assert.Equal(0f, renderer.Desaturation);
    }

    private static World CreateWorld(bool ghostDeath)
    {
        var traversal = LevelFiles.HeroTraversal();
        var map = new EditableTileMap2D(40, 12, traversal.TileSize, 16);
        for (var x = 0; x < 40; x++)
        {
            map.SetTile(x, 0, new(TileKind2D.Solid, 0));
            map.SetTile(x, 1, new(TileKind2D.Solid, 0));
        }

        var groundY = 2 * traversal.TileSize + traversal.PlayerColliderSize.Y / 2f + traversal.GroundProbeDistance;
        var things = new LevelThing[]
        {
            new(1, ThingKind.PlayerSpawn, "Start", true, new(160f, groundY)),
            new(2, ThingKind.SavePoint, "Shrine", true, new(520f, groundY)),
        };

        return new World(new WorldSetup(traversal, map, things)
        {
            PlayerMaximumHealth = 5,
            GhostDeath = ghostDeath
        });
    }

    public void Dispose() => SmokeLevel.Delete(_folder);

    private sealed class DesaturationTestGame : Game2D
    {
        private readonly Texture2D _texture;

        public DesaturationTestGame(string texturePath)
        {
            DrawFps = false;
            _texture = Texture2D.Load(texturePath);
            Scene.Add(new WorldObject2D(AxisAlignedRectangle2D.FromSize(32, 32), new SpriteShader2D(_texture))
            {
                Position = new(-32, 0)
            });
        }

        public bool Desaturate { get; set; }
        protected override Color4b BackgroundColor => new(80, 180, 240);
        protected override float WorldDesaturation => Desaturate ? 1f : 0f;
        public override void Update(FrameTime time, InputState input) { }

        protected override void RenderWorldOverlay(Renderer2D renderer)
        {
            renderer.DrawWorldDisk(new(32, 0), 16f, new Color4b(20, 210, 255, 255));
        }

        public override void RenderUI(Renderer2D renderer, FrameTime time)
        {
            renderer.DrawScreenRoundedRectangle(new(16, 4, 112, 20), 2f, new Color4b(240, 40, 40, 255));
            base.RenderUI(renderer, time);
        }

        public override void Dispose()
        {
            _texture.Dispose();
            base.Dispose();
        }
    }
}
