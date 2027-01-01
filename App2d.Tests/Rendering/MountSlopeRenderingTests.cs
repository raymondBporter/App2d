using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Rendering;
using App2d.Core.Tiles;
using App2d.Rendering;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Views.Combat;
using App2d.Views.Hero;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class MountSlopeRenderingTests
{
    private const float Tile = 32f;
    private const int RampStart = 6;

    [Fact]
    public void HorseAndRiderRenderCleanlyAcrossSlopes()
    {
        var output = Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR");
        using var graphics = new GraphicsTestContext();
        const int width = 640, height = 360;

        CaptureCase(graphics, output, "slope-uphill-1in2", width, height, slopeWidth: 2, steps: 4,
            drive: (world, horse) =>
            {
                var target = (RampStart + 4f) * Tile;
                for (var t = 0; t < 240 && world.Player.Position.X < target; t++)
                    world.Step(new PlayerCommand { MoveX = 0.45f });
            });

        CaptureCase(graphics, output, "slope-downhill-1in2", width, height, slopeWidth: 2, steps: 4,
            drive: (world, horse) =>
            {
                var top = (RampStart + 6.5f) * Tile;
                for (var t = 0; t < 260 && world.Player.Position.X < top; t++)
                    world.Step(new PlayerCommand { MoveX = 0.6f });
                for (var t = 0; t < 25; t++)
                    world.Step(new PlayerCommand { MoveX = -0.45f });
            });

        CaptureCase(graphics, output, "slope-dismounted-1in2", width, height, slopeWidth: 2, steps: 4,
            drive: (world, horse) =>
            {
                var mid = (RampStart + 3.5f) * Tile;
                for (var t = 0; t < 240 && world.Player.Position.X < mid; t++)
                    world.Step(new PlayerCommand { MoveX = 0.5f });
                for (var t = 0; t < 20; t++) world.Step(default);
                world.Step(new PlayerCommand { MountHeld = true });
                for (var t = 0; t < 45; t++) world.Step(default);
            });

        CaptureCase(graphics, output, "slope-uphill-1in1", width, height, slopeWidth: 1, steps: 4,
            drive: (world, horse) =>
            {
                var target = (RampStart + 2.2f) * Tile;
                for (var t = 0; t < 240 && world.Player.Position.X < target; t++)
                    world.Step(new PlayerCommand { MoveX = 0.45f });
            });
    }

    [Fact]
    public void GiantSnakeRendersDrapedCleanlyAcrossSlopesAndCrests()
    {
        var output = Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR");
        using var graphics = new GraphicsTestContext();
        const int width = 640, height = 360;

        CaptureEnemy(graphics, Roster.GiantSnake, output, "snake-uphill-1in2", width, height, slopeWidth: 2, steps: 4, crest: false,
            enemyColumn: RampStart + 2.5f, playerColumn: RampStart + 9f, ticks: 70);

        CaptureEnemy(graphics, Roster.GiantSnake, output, "snake-downhill-1in2", width, height, slopeWidth: 2, steps: 4, crest: false,
            enemyColumn: RampStart + 5.5f, playerColumn: RampStart - 2f, ticks: 60);

        CaptureEnemy(graphics, Roster.GiantSnake, output, "snake-hill-crest", width, height, slopeWidth: 2, steps: 3, crest: true,
            enemyColumn: RampStart + 6.5f, playerColumn: RampStart + 14f, ticks: 45);

        CaptureEnemy(graphics, Roster.GiantSnake, output, "snake-uphill-1in1", width, height, slopeWidth: 1, steps: 4, crest: false,
            enemyColumn: RampStart + 2.0f, playerColumn: RampStart + 6f, ticks: 35);
    }

    [Fact]
    public void QuadrupedsFollowTheRampInBothDirections()
    {
        var output = Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR");
        using var graphics = new GraphicsTestContext();
        foreach (var type in new[] { Roster.PolarBear, Roster.DireWolf, Roster.Bull, Roster.Alligator, Roster.GiantRat })
        {
            foreach (var width in new[] { 1, 2 })
            {
                var middle = RampStart + 3f * width;
                CaptureEnemy(graphics, type, output, $"{type.Key}-uphill-1in{width}", 540, 340, width, 6, false,
                    middle, middle + 7, 30);
                CaptureEnemy(graphics, type, output, $"{type.Key}-downhill-1in{width}", 540, 340, width, 6, false,
                    middle, middle - 7, 30);
            }
        }
    }

    private static void CaptureEnemy(
        GraphicsTestContext graphics,
        EnemyType type,
        string? output,
        string name,
        int width,
        int height,
        int slopeWidth,
        int steps,
        bool crest,
        float enemyColumn,
        float playerColumn,
        int ticks)
    {
        var mapWidth = RampStart + slopeWidth * steps * 2 + 14;
        var map = new EditableTileMap2D(mapWidth, 20, Tile, 8);
        var flatTop = crest ? 1 : 10;
        var downStart = RampStart + slopeWidth * steps + flatTop;
        map.Fill((column, row) =>
        {
            if (row < 2) return TileKind2D.Solid;
            if (column < RampStart) return TileKind2D.Empty;
            if (column < RampStart + slopeWidth * steps)
            {
                var step = (column - RampStart) / slopeWidth;
                var slopeRow = 2 + step;
                return row < slopeRow ? TileKind2D.Solid : row == slopeRow ? TileKind2D.SlopeUp : TileKind2D.Empty;
            }
            if (column < downStart)
            {
                return row < 2 + steps ? TileKind2D.Solid : TileKind2D.Empty;
            }
            if (crest && column < downStart + slopeWidth * steps)
            {
                var step = (column - downStart) / slopeWidth;
                var slopeRow = 2 + steps - 1 - step;
                return row < slopeRow ? TileKind2D.Solid : row == slopeRow ? TileKind2D.SlopeDown : TileKind2D.Empty;
            }
            return TileKind2D.Empty;
        });

        float FloorAt(float col)
        {
            if (col <= RampStart) return 2 * Tile;
            if (col < RampStart + slopeWidth * steps) return 2 * Tile + (col - RampStart) / slopeWidth * Tile;
            if (col <= downStart) return (2 + steps) * Tile;
            if (crest && col < downStart + slopeWidth * steps) return (2 + steps) * Tile - (col - downStart) / slopeWidth * Tile;
            return 2 * Tile;
        }

        var traversal = LevelFiles.HeroTraversal();
        var half = WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(type.Character.Movement).Size) / 2;
        var enemyStart = new Vector2f(enemyColumn * Tile, FloorAt(enemyColumn + half.X / Tile) + half.Y);
        var playerStart = new Vector2f(playerColumn * Tile, FloorAt(playerColumn) + traversal.PlayerColliderSize.Y / 2f);
        using var world = new World(new(traversal, map,
        [
            new(1, ThingKind.PlayerSpawn, "Hero", true, playerStart),
            new(2, ThingKind.Enemy, type.Name, true, enemyStart) { Enemy = type },
        ]));

        for (var i = 0; i < ticks; i++) world.Step(default);
        var enemy = Assert.Single(world.Level.Enemies.All);

        var scene = new Scene2D();
        var visual = new App2d.Core.Rendering.Characters.CharacterVisual2D { Scale = WorldUnits.WorldUnitsPerAuthoredUnit, Pose = enemy.Pose };
        enemy.Character.AppendDrawn(visual.Drawn, enemy.Pose);
        scene.Add(visual, DrawLayers.Enemies);

        var feet = WorldUnits.AuthoredToWorld(enemy.Pose.Place(Vector2f.Zero));
        var camera = new Camera2D { Position = feet + new Vector2f(0, half.Y + 4f), Zoom = 2.0f };
        camera.SetViewport(width, height);
        using var renderer = new Renderer2D(camera, graphics.Device);
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using (graphics.Device.UseRenderTarget(target, new Color4b(38, 48, 66)))
        {
            renderer.BeginFrame(width, height);
            var terrainMaterial = RenderMaterial2D.FromColors(
                new Color4b(78, 108, 72),
                new Color4b(145, 195, 125),
                1.5f);
            foreach (var body in world.Physics.Bodies)
            {
                if (body.CollisionLayer != Layers.World) continue;
                renderer.Draw(body.Collider, terrainMaterial);
            }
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
        Assert.True(pixels.Distinct().Count() > 12);
    }

    private static void CaptureCase(
        GraphicsTestContext graphics,
        string? output,
        string name,
        int width,
        int height,
        int slopeWidth,
        int steps,
        Action<World, App2d.Simulation.Mounts.Mount> drive)
    {
        var mapWidth = RampStart + slopeWidth * steps + 12;
        var map = new EditableTileMap2D(mapWidth, 20, Tile, 8);
        map.Fill((column, row) =>
        {
            if (row < 2) return TileKind2D.Solid;
            if (column < RampStart) return TileKind2D.Empty;
            var slopeColumn = column - RampStart;
            var step = slopeColumn / slopeWidth;
            if (step < steps)
            {
                var slopeRow = 2 + step;
                if (row < slopeRow) return TileKind2D.Solid;
                if (row == slopeRow) return TileKind2D.SlopeUp;
                return TileKind2D.Empty;
            }
            return row < 2 + steps ? TileKind2D.Solid : TileKind2D.Empty;
        });

        var traversal = LevelFiles.HeroTraversal();
        var startX = 3f * Tile;
        var floorY = 2f * Tile;
        using var world = new World(new(traversal, map,
        [
            new(1, ThingKind.PlayerSpawn, "Rider", true, new(startX, floorY + traversal.PlayerColliderSize.Y / 2f)),
            new(2, ThingKind.Mount, "Horse", true, new(startX, floorY + 26f)) { Mount = Roster.Horse },
        ]));

        for (var i = 0; i < 10; i++) world.Step(default);
        world.Step(new PlayerCommand { MountHeld = true });
        var horse = Assert.Single(world.Level.Mounts);
        drive(world, horse);

        var scene = new Scene2D();
        using var mountsView = new MountsView(scene, world.Level.Mounts);
        using var heroView = new HeroView(scene, world.Arsenal.Director);
        mountsView.Sync();
        heroView.ApplyState(world.Player.CaptureState());

        var camera = new Camera2D { Position = horse.Body.Position + new Vector2f(0, 18f), Zoom = 2.2f };
        camera.SetViewport(width, height);
        using var renderer = new Renderer2D(camera, graphics.Device);
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using (graphics.Device.UseRenderTarget(target, new Color4b(38, 48, 66)))
        {
            renderer.BeginFrame(width, height);
            // Draw the terrain physics bodies so the exact slope surface is visible under the hooves.
            var terrainMaterial = RenderMaterial2D.FromColors(
                new Color4b(78, 108, 72),
                new Color4b(145, 195, 125),
                1.5f);
            foreach (var body in world.Physics.Bodies)
            {
                if (body.CollisionLayer != Layers.World) continue;
                renderer.Draw(body.Collider, terrainMaterial);
            }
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
        Assert.True(pixels.Distinct().Count() > 12);
    }
}
