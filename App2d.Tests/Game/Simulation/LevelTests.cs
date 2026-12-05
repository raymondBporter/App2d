using App2d.Core;
using App2d.Core.Collision;
using App2d.Core.Physics;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

/// <summary>Builds levels for tests: a map, a physics world of its own and a player-sized body to measure against.</summary>
internal static class TestLevels
{
    public static Traversal Body() => Traversal.ForBody(new(22, 56));

    public static EditableTileMap2D Map() => new(640, 96, 32, 32, new(-512f, -640f));

    public static Level Create(IChunkedTileMap2D map, IReadOnlyList<LevelThing>? things = null, IEnumerable<GiantTree>? giantTrees = null) => Create(map, out _, things, giantTrees);

    public static Level Create(IChunkedTileMap2D map, out PhysicsWorld2D physics, IReadOnlyList<LevelThing>? things = null, IEnumerable<GiantTree>? giantTrees = null)
    {
        physics = new PhysicsWorld2D(new CollisionSystem2D());
        return new Level(Body(), map, physics, new EntityIdAllocator2D(), things, giantTrees: giantTrees);
    }
}

public sealed class LevelTests
{
    [Fact]
    public void SpawnSavePointAndGoalAreWhereTheyWerePlaced()
    {
        var spawn = new Vector2f(123f, -45f);
        var savePoint = new Vector2f(456f, 15f);
        var goal = new Vector2f(987f, 65f);
        using var level = TestLevels.Create(TestLevels.Map(),
        [
            new(1, ThingKind.PlayerSpawn, "Start", true, spawn),
            new(2, ThingKind.SavePoint, "Midway", true, savePoint),
            new(3, ThingKind.Goal, "Exit", true, goal)
        ]);

        Assert.Equal(spawn, level.SpawnPoint);
        Assert.Equal(goal.X, level.GoalX);
        Assert.Equal(3, level.GoalThing?.ThingId);
        Assert.Equal(savePoint, Assert.Single(level.SavePoints).Spec.Position);
        Assert.Equal(2, level.FindSavePoint(2)?.ThingId);
        Assert.Null(level.FindSavePoint(999));
    }

    [Fact]
    public void ALevelWithNothingPlacedStillStartsAndHasNoGoal()
    {
        using var level = TestLevels.Create(TestLevels.Map());

        Assert.True(float.IsFinite(level.SpawnPoint.X));
        Assert.True(float.IsFinite(level.SpawnPoint.Y));
        Assert.True(float.IsPositiveInfinity(level.GoalX));
        Assert.Null(level.GoalThing);
        Assert.Empty(level.SavePoints);
    }

    [Fact]
    public void AMapWithAnotherTileSizeIsRefused()
    {
        var map = new EditableTileMap2D(64, 32, 16f, 32);
        Assert.ThrowsAny<ArgumentException>(() => TestLevels.Create(map));
    }
}
