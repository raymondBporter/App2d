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

        // 1. Mega Castle City panoramic view (Kingsbridge: 3-4 jagged walkable castle levels + top of sewers)
        var city = plan.Zones.First(z => z.Name == "Kingsbridge");
        Capture("01-mega-castle-city-panorama", city.Left + city.Width * 0.5f, city.Plateau!.Value + 12f, zoom: 0.34f);

        // 2. Mega Castle City close-up: walkable castle streets, shops, bridges, battlements
        Capture("02-mega-castle-city-closeup", city.Left + city.Width * 0.5f + 6f, city.Plateau!.Value + 10f, zoom: 0.68f);

        // 3. 5-Level Winding Jagged Sewers beneath Kingsbridge!
        Capture("03-kingsbridge-5level-sewers", city.Left + city.Width * 0.5f, city.Plateau!.Value - 33f, zoom: 0.34f);

        // 4. Sewer close-up (torches, grates, sloped drains, ladders, catwalks)
        Capture("04-sewer-closeup", city.Left + city.Width * 0.5f - 8f, city.Plateau!.Value - 20f, zoom: 0.72f);

        // 5. Starting Castle Town (Hearthwick: walkable 3-level castle + 4-level sewer below)
        var startTown = plan.Zones.First(z => z.Name == "Hearthwick");
        Capture("05-starting-castle-town", startTown.Left + startTown.Width * 0.5f, startTown.Plateau!.Value + 4f, zoom: 0.45f);

        // 6. Walkable Multi-Level Stilt Village (Reedhaven)
        var stiltTown = plan.Zones.First(z => z.Name == "Reedhaven");
        Capture("06-stilt-village", stiltTown.Left + stiltTown.Width * 0.5f, stiltTown.Plateau!.Value + 8f, zoom: 0.52f);

        // 7. Seamless Zone Border Transition: Desert -> Mountain (Glass Canyon -> Splitrock Pass)
        var mountain = plan.Zones.First(z => z.Name == "Splitrock Pass");
        var borderPixels = Capture("07-zone-transition-desert-mountain", mountain.Left, plan.Gates[mountain.Index].Ground + 1.5f, zoom: 0.9f);

        var sampleY = 470;
        var leftSample = borderPixels[sampleY * width + (width / 2 - 8)];
        var rightSample = borderPixels[sampleY * width + (width / 2 + 8)];
        var diff = Math.Abs(leftSample.R - rightSample.R) + Math.Abs(leftSample.G - rightSample.G) + Math.Abs(leftSample.B - rightSample.B);
        Assert.True(diff < 95, $"Expected smooth ground transition across zone border, got {leftSample} vs {rightSample} (diff {diff}).");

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
