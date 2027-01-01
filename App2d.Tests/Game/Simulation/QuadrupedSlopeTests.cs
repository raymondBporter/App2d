using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Enemies;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class QuadrupedSlopeTests
{
    private const int Start = 22, Rise = 4, Tile = 32;

    private const float Margin = 1.75f; // Beyond the half-width of even the widest body.

    private static EnemyType[] Animals =>
        [Roster.Bear, Roster.BlackBear, Roster.GrizzlyBear, Roster.PolarBear, Roster.Bull,
         Roster.Wolf, Roster.DireWolf, Roster.TimberWolf, Roster.WhiteWolf, Roster.GiantRat, Roster.Alligator];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void StandingOnARampPlantsAllFourFeetWithoutSliding(int width)
    {
        foreach (var type in Animals)
        {
            using var world = Course(type, width, 0);
            var actor = Assert.Single(world.Level.Enemies.All);
            var start = actor.Position;
            for (var i = 0; i < 90; i++) world.Step(default);
            Assert.True(actor.IsEnabled);
            Assert.InRange(MathF.Abs(actor.Position.X - start.X), 0f, 1.5f);
            CheckFeet(actor, width, 2.5f);
        }
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, -1)]
    [InlineData(2, 1)]
    [InlineData(2, -1)]
    public void WalksOntoFlatGroundFromTheRampAndFromTheOppositeFlat(int width, int direction)
    {
        var end = (direction > 0 ? Start + Rise * width + Margin : Start - Margin) * Tile;
        foreach (var type in Animals)
        {
            Walk(type, fromFlat: false);
            Walk(type, fromFlat: true);
        }

        void Walk(EnemyType type, bool fromFlat)
        {
            using var world = Course(type, width, direction, fromFlat);
            var actor = Assert.Single(world.Level.Enemies.All);
            for (var tick = 0; tick < 700 && direction * (end - actor.Position.X) > 0; tick++)
            {
                world.Step(default);
                if (tick < 10) continue;
                Assert.True(actor.ActionName == "walk", $"{type.Name} is {actor.ActionName} at {actor.Position} on the ramp.");
                CheckFeet(actor, width, 18f);
            }
            Assert.True(direction * (actor.Position.X - end) >= 0, $"{type.Name} stopped at {actor.Position} before {end}.");
        }
    }

    [Fact]
    public void TurningOnTheRampKeepsTheSameWorldIncline()
    {
        const int width = 2;
        using var world = Course(Roster.PolarBear, width, 1);
        var actor = Assert.Single(world.Level.Enemies.All);
        for (var i = 0; i < 25; i++) world.Step(default);
        Assert.False(actor.FacingLeft);
        world.Player.Reset(new((Start - 7) * Tile, 2 * Tile + 36));
        for (var i = 0; i < 40; i++)
        {
            world.Step(default);
            CheckFeet(actor, width, 18f);
        }
        Assert.True(actor.FacingLeft);
        Assert.True(actor.Body.LinearVelocity.X < 0f);
    }

    [Fact]
    public void PolarBearSwipeUsesTheFinalInclinedPose()
    {
        using var world = Course(Roster.PolarBear, 2, 1, close: true);
        var actor = Assert.Single(world.Level.Enemies.All);
        var claws = actor.Colliders.Find("near-front-paw", Layers.AttackRole)!;
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(default);
            if (!claws.Enabled) continue;
            Assert.InRange(actor.Pose.Transform.Rotation, .4f, .52f);
            Assert.Equal(claws.Definition.Place(actor.Pose, actor.Colliders.Scale), claws.Collider.Pose);
            return;
        }
        Assert.Fail("Expected a swipe on the ramp.");
    }

    private static void CheckFeet(Enemy actor, int width, float maxLift)
    {
        var nearest = float.PositiveInfinity;
        foreach (var limb in actor.Character.Skeleton.Limbs)
        {
            var foot = actor.Pose.World[(int)limb.End].Translation;
            var rest = actor.Character.Skeleton.RestWorld[(int)limb.End].Translation;
            var sole = WorldUnits.AuthoredToWorld(actor.Pose.Place(new Vector2f(foot.X, foot.Y - rest.Y)));
            var gap = sole.Y - Surface(sole.X, width);
            Assert.True(gap >= -2.5f && gap <= maxLift, $"{actor.Type.Name} foot {limb.End} clearance {gap:F2} at {sole}.");
            nearest = Math.Min(nearest, MathF.Abs(gap));
        }
        Assert.True(nearest <= 2.5f, $"{actor.Type.Name} has no planted foot at {actor.Position} (nearest {nearest:F2}).");
    }

    private static float Surface(float x, int width) => 2 * Tile + Math.Clamp((x - Start * Tile) / width, 0, Rise * Tile);

    private static World Course(EnemyType type, int width, int direction, bool fromFlat = false, bool close = false)
    {
        var map = new EditableTileMap2D(52, 16, Tile, 32);
        map.Fill((column, row) =>
        {
            if (column < Start) return row < 2 ? TileKind2D.Solid : TileKind2D.Empty;
            var step = Math.Min(Rise, (column - Start) / width);
            if (row < 2 + step) return TileKind2D.Solid;
            return step < Rise && row == 2 + step ? TileKind2D.SlopeUp : TileKind2D.Empty;
        });

        // Keep the target outside attack range until the entire body clears the ramp.
        var x = (Start + width * Rise / 2f) * Tile;
        if (fromFlat) x = (direction > 0 ? Start - Margin : Start + width * Rise + Margin) * Tile;
        var size = WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(type.Character.Movement).Size);
        var target = direction switch
        {
            0 => 2f, // outside pursuit range
            > 0 => Start + width * Rise + 7.6f,
            _ => Start - 7.6f,
        };
        var playerX = close ? x + 42 : target * Tile;
        return new World(new(LevelFiles.HeroTraversal(), map,
        [
            new(1, ThingKind.PlayerSpawn, "Hero", true, new(playerX, Surface(playerX, width) + 36)),
            new(2, ThingKind.Enemy, null, true, new(x, Surface(x + size.X / 2, width) + size.Y / 2)) { Enemy = type },
        ]));
    }
}
