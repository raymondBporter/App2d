using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Level;
using App2d.Views.Hero;
using App2d.Views.Level;
using App2d.WorldGeneration;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class AreaArtRenderingTests
{
    private static string WorldPath => Path.Combine(LevelFiles.Root, "world-1", "world.json");

    [Fact]
    public void OutlineStyleRendersCastlesStiltsHutsAndSmoothZoneTransitions()
    {
        var output = Environment.GetEnvironmentVariable("APP2D_OUTLINE_DIR");
        using var graphics = new GraphicsTestContext();
        using var data = WorldFile.Load(WorldPath);
        var plan = data.Plan!;
        using var textures = new TextureCache2D(TestAssetPath.Root);
        using var terrain = new TerrainSource(data.TileMap);
        using var world = new World(LevelFiles.CreateSetup(data, null));
        for (var i = 0; i < 6; i++) world.Step(default);

        var scene = new Scene2D();
        var backdrop = new ParallaxBackground2D();
        AreaBackdrop.AddTo(backdrop, plan);
        using var view = new LevelView(scene, textures, terrain, world.Level, plan: plan);
        using var heroView = new HeroView(scene, world.Arsenal.Director);
        heroView.ApplyState(world.Player.CaptureState());

        const int width = 1024, height = 576;
        var camera = new Camera2D();
        camera.SetViewport(width, height);
        using var renderer = new Renderer2D(camera, graphics.Device);
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);

        // 1. Big City with Castle Citadel (Kingsbridge)
        var city = plan.Zones.First(z => z.Name == "Kingsbridge");
        Capture("01-big-city-castle", city.Left + city.Width * 0.5f, city.Plateau!.Value + 6.5f, zoom: 0.62f);

        // 2. Starting Town with Mud Hut, Keep, and Stilt Building (Hearthwick, with Hero for scale)
        var startTown = plan.Zones.First(z => z.Name == "Hearthwick");
        Capture("02-starting-town", startTown.Left + startTown.Width * 0.5f, startTown.Plateau!.Value + 4f, zoom: 0.72f);

        // 3. Stilt Village in the Swamp (Reedhaven)
        var stiltTown = plan.Zones.First(z => z.Name == "Reedhaven");
        Capture("03-stilt-village", stiltTown.Left + stiltTown.Width * 0.5f, stiltTown.Plateau!.Value + 4f, zoom: 0.72f);

        // 4. Seamless Zone Border Transition: Desert -> Mountain (Glass Canyon -> Splitrock Pass)
        var mountain = plan.Zones.First(z => z.Name == "Splitrock Pass");
        var borderPixels = Capture("04-zone-transition-desert-mountain", mountain.Left, plan.Gates[mountain.Index].Ground + 1.5f, zoom: 0.9f);

        // Verify the ground right across the zone seam blends smoothly instead of jumping abruptly.
        var sampleY = 470;
        var leftSample = borderPixels[sampleY * width + (width / 2 - 8)];
        var rightSample = borderPixels[sampleY * width + (width / 2 + 8)];
        var diff = Math.Abs(leftSample.R - rightSample.R) + Math.Abs(leftSample.G - rightSample.G) + Math.Abs(leftSample.B - rightSample.B);
        Assert.True(diff < 95, $"Expected smooth ground transition across zone border, got {leftSample} vs {rightSample} (diff {diff}).");

        // 5. Forest slopes, platforms, ladders, and recessed back-wall tunnel (Thornroot)
        var forest = plan.Zones.First(z => z.Name == "Thornroot");
        Capture("05-forest-slopes-tunnel", forest.Left + forest.Width * 0.5f - 18f, forest.Plateau!.Value - 2f, zoom: 0.65f);

        // 6. Desert Adobe Town (Sundial)
        var desertTown = plan.Zones.First(z => z.Name == "Sundial");
        Capture("06-desert-town", desertTown.Left + desertTown.Width * 0.5f, desertTown.Plateau!.Value + 4f, zoom: 0.74f);

        Color4b[] Capture(string name, float tileX, float tileY, float zoom)
        {
            camera.Zoom = zoom;
            camera.Position = new(tileX * WorldPlan.TileSize, tileY * WorldPlan.TileSize);
            using (graphics.Device.UseRenderTarget(target, new Color4b(140, 195, 230)))
            {
                renderer.BeginFrame(width, height);
                renderer.Draw(backdrop);
                renderer.Draw(scene);
                renderer.EndFrame();
            }

            if (output is { Length: > 0 })
            {
                Directory.CreateDirectory(output);
                target.SavePng(Path.Combine(output, name + ".png"));
            }

            var pixels = new Color4b[width * height];
            target.GetData(pixels);
            return pixels;
        }
    }
}
