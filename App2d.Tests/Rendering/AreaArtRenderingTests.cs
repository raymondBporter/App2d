using App2d.Core.Audio;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Level;
using App2d.Views.Audio;
using App2d.Views.Combat;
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
        using var sounds = new SoundEffectBank2D<SoundEffect>(Path.Combine(TestAssetPath.Root, "audio", "sfx"), SoundEffectCues.Cues);
        var spatial = new SpatialSoundEffectSink2D<SoundEffect>(sounds, () => world.Player.Position, SoundEffectCues.Falloff);
        using var enemiesView = new EnemiesView(scene, spatial, world.Level.Enemies);
        enemiesView.Sync();
        heroView.ApplyState(world.Player.CaptureState());

        const int width = 1024, height = 576;
        var camera = new Camera2D();
        camera.SetViewport(width, height);
        using var renderer = new Renderer2D(camera, graphics.Device);
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);

        // 1. Big Capital City: Castle Core -> Medium Townhouse Ring -> Rural Suburbs (Kingsbridge)
        var city = plan.Zones.First(z => z.Name == "Kingsbridge");
        Capture("01-big-city-core-to-suburbs", city.Left + city.Width * 0.5f - 36f, city.Plateau!.Value + 10f, zoom: 0.42f);

        // 2. Small Rural Village: Mud Huts + Walkable Timber Stilt Loft (Hearthwick, NO big castle!)
        var rural = plan.Zones.First(z => z.Name == "Hearthwick");
        Capture("02-rural-village", rural.Left + rural.Width * 0.5f, rural.Plateau!.Value + 5f, zoom: 0.58f);

        // 3. Plains: Rolling Background Grassy Hills holding up Foreground Elevated Trails (Redgrass Downs)
        var plains = plan.Zones.First(z => z.Name == "Redgrass Downs");
        Capture("03-plains-background-hills", plains.Left + plains.Width * 0.5f, plains.Plateau!.Value + 5f, zoom: 0.54f);

        // 4. Area of Interest: Brute Camp (~1 screen) with 3-Level Wooden Watchtower (Cutpurse Camp)
        var camp = plan.Zones.First(z => z.Name == "Cutpurse Camp");
        Capture("04-brute-camp-wooden-tower", camp.Left + camp.Width * 0.5f, camp.Plateau!.Value + 7f, zoom: 0.58f);

        // 5. Area of Interest: Graveyard (~1.5 screens) with Walkable Stone Crypts & Mausoleum (The Quiet Acre)
        var grave = plan.Zones.First(z => z.Name == "The Quiet Acre");
        Capture("05-graveyard-stone-crypts", grave.Left + grave.Width * 0.5f, grave.Plateau!.Value + 5f, zoom: 0.55f);

        // 6. Medium Fortified Town: Medium Core -> Rural Suburbs (Greenhollow)
        var mediumTown = plan.Zones.First(z => z.Name == "Greenhollow");
        Capture("06-medium-town", mediumTown.Left + mediumTown.Width * 0.5f, mediumTown.Plateau!.Value + 6f, zoom: 0.46f);

        // 7. New Tropical Jungle Biome (Emerald Canopy)
        var jungle = plan.Zones.First(z => z.Name == "Emerald Canopy");
        Capture("07-tropical-jungle", jungle.Left + jungle.Width * 0.5f, jungle.Plateau!.Value + 3.5f, zoom: 0.72f);

        // 8. Seamless Zone Border Transition: Mountain -> Plains (Splitrock Pass -> Amber Fields)
        var amber = plan.Zones.First(z => z.Name == "Amber Fields");
        var borderPixels = Capture("08-zone-transition-mountain-plains", amber.Left, plan.Gates[amber.Index].Ground + 1.5f, zoom: 0.9f);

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
