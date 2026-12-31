using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class SlopeTerrainTests
{
    private const float Tile = 32f;
    private const int Start = 7;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void RunsBothWaysWithoutLeavingTheSurface(int width)
    {
        using var world = Course(width, 4f, 2f);
        var hero = world.Player;
        var end = Start + width * 2 + 2;
        foreach (var direction in new[] { 1, -1 })
        {
            var target = (direction > 0 ? end + 2 : 4) * Tile;
            for (var tick = 0; tick < 150 && (target - hero.Position.X) * direction > 0; tick++)
            {
                world.Step(new PlayerCommand { MoveX = direction });
                var feet = hero.Body.WorldBounds;
                var height = Math.Clamp(Math.Min(feet.Right - Start * Tile, end * Tile - feet.Left) / width, 0, Tile);
                Assert.True(hero.IsGrounded, $"Airborne at {feet.Center.X / Tile} heading {direction}");
                var error = feet.Bottom - (2 * Tile + height);
                // On flat ground the ordinary probe allows a small gap at chunk seams.
                Assert.InRange(error, -0.1f, height == 0f ? world.Setup.Traversal.GroundProbeDistance : 0.1f);
            }
            Assert.True((target - hero.Position.X) * direction <= 0);
        }
    }

    [Fact]
    public void DashFollowsTheRampAcrossAChunkBoundary()
    {
        using var world = Course(5, Start - 1f, 2f);
        for (var tick = 0; tick < 10; tick++)
        {
            world.Step(new PlayerCommand { MoveX = 1f, DashHeld = true });
            Assert.True(world.Player.IsGrounded);
        }
        Assert.True(world.Player.Position.X >= (Start + 5) * Tile);
        Assert.InRange(world.Player.Body.WorldBounds.Bottom, 95.9f, 96.1f);
    }

    [Fact]
    public void CanLandWaitAndJumpFromTheMiddleOfARamp()
    {
        using var world = Course(5, Start + 2.5f, 5f);
        var hero = world.Player;
        for (var tick = 0; tick < 90; tick++) world.Step(default);
        Assert.True(hero.IsGrounded);
        var feet = hero.Body.WorldBounds;
        Assert.InRange(feet.Center.X / Tile, Start + 2f, Start + 3f);
        Assert.InRange(feet.Bottom - (2 * Tile + (feet.Right - Start * Tile) / 5f), -0.1f, 0.1f);
        for (var tick = 0; tick < 90; tick++) world.Step(default);
        Assert.InRange(Vector2f.Distance(feet.Center, hero.Body.WorldBounds.Center), 0, 0.01f);

        world.Step(new PlayerCommand { JumpHeld = true });
        Assert.False(hero.IsGrounded);
        Assert.True(hero.Body.LinearVelocity.Y > 0f);
    }

    private static World Course(int width, float x, float floor)
    {
        var map = new EditableTileMap2D(32, 16, Tile, 8);
        map.Fill((column, row) => row < 2 ? TileKind2D.Solid :
            row != 2 || column < Start ? TileKind2D.Empty :
            column < Start + width ? TileKind2D.SlopeUp :
            column < Start + width + 2 ? TileKind2D.Solid :
            column < Start + 2 * width + 2 ? TileKind2D.SlopeDown : TileKind2D.Empty);
        var traversal = LevelFiles.HeroTraversal();
        var spawn = new Vector2f(x * Tile, floor * Tile + traversal.PlayerColliderSize.Y / 2);
        return new World(new WorldSetup(traversal, map, [new(1, ThingKind.PlayerSpawn, null, true, spawn)]));
    }
}
