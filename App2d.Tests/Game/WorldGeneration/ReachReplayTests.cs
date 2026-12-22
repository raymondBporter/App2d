using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.WorldGeneration;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>Plays the moves of a reach check with the real player in a real world. Where the two differ, the check is wrong.</summary>
public sealed class ReachReplayTests(GeneratedZones zones) : IClassFixture<GeneratedZones>
{
    private const float Tile = 32f;
    private const int LongestFlight = 600;

    private static readonly Traversal Hero = LevelFiles.HeroTraversal();

    [Fact]
    public void TwoHundredJumpsLandWhereTheCheckSaid()
    {
        using var world = CreateWorld();
        var check = new ReachCheck(Hero, ReachGrid.From(world.Setup.TileMap, []));

        var jumps = EvenlyChosen([.. check.Moves.Where(move => move.Kind == ReachMoveKind.Jump)], 200);

        Assert.Equal(200, jumps.Length);
        var wrong = jumps.Where(jump => !LandsOn(world, check, jump)).ToArray();
        Assert.True(wrong.Length == 0, string.Join('\n', wrong));
    }

    /// <summary>The check feels as far around the player as the game does, also after somebody has tuned that.</summary>
    [Theory]
    [InlineData(12f, 4f)]
    [InlineData(2.5f, 12f)]
    public void JumpsLandWhereTheCheckSaidWithAnotherTuning(float landingSnap, float wallProbe)
    {
        var tuned = Hero with { LandingSnapDistance = landingSnap, WallGripProbeDistance = wallProbe };
        using var world = CreateWorld(tuned);
        var check = new ReachCheck(tuned, ReachGrid.From(world.Setup.TileMap, []));

        var wrong = EvenlyChosen([.. check.Moves.Where(move => move.Kind == ReachMoveKind.Jump)], 400).Where(jump => !LandsOn(world, check, jump)).ToArray();

        Assert.True(wrong.Length == 0, string.Join('\n', wrong));
    }

    [Fact]
    public void TwoHundredJumpsInAGeneratedZoneLandWhereTheCheckSaid()
    {
        var withTrees = zones.Worlds[0].Where(zone => zone.Trees.Length >= 3).ToArray();
        Assert.NotEmpty(withTrees);
        AssertJumpsLand(zones.Worlds[0][1], 200);
        AssertJumpsLand(withTrees[0], 100);
    }

    private static void AssertJumpsLand(BuiltZone zone, int count)
    {
        var map = new EditableTileMap2D(zone.Plan.Left + zone.Plan.Width, WorldPlan.Height, Tile, WorldPlan.ChunkSize);
        map.Fill((x, y) => x < zone.Plan.Left ? TileKind2D.Solid : zone.Canvas.Kind(x, y));
        var start = new Vector2f((zone.Plan.Left + 2.5f) * Tile, (zone.Ground[2] + 2f) * Tile);
        using var world = new World(new WorldSetup(Hero, map, [new(1, ThingKind.PlayerSpawn, null, true, start)]) { GiantTrees = [.. zone.Trees.Select(ZoneBuilder.TreeAt)] });

        var jumps = EvenlyChosen([.. zone.Check.Moves.Where(move => move.Kind == ReachMoveKind.Jump && zone.Reach.IsReached(move.From.X, move.From.Y))], count);

        var wrong = jumps.Where(jump => !LandsOn(world, zone.Check, jump)).ToArray();
        Assert.True(wrong.Length == 0, string.Join('\n', wrong));
    }

    [Fact]
    public void TheRealPlayerClimbsATwelveTileLadderAndStepsOffOnEitherSide()
    {
        Assert.Equal((13, true), ClimbAndStepOff(direction: 1));
        Assert.Equal((13, true), ClimbAndStepOff(direction: -1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void TheGapBetweenTwoBranchesIsNotWalkedOver(int direction)
    {
        // A trunk of 5 on a tile line leaves one and a half tiles between its branches, and yet both cells there are places to stand.
        // The next branches are too high for a jump, so the only ways on are over the gap or down through it.
        var map = ReachCourse.Map([.. Enumerable.Repeat(new string(' ', 60), 70), new string('#', 60)]);
        var tree = new GiantTree(new(30f * Tile, Tile), new() { TrunkWidth = 5f * Tile, BranchGap = Interval<float>.Create(5f * Tile, 5f * Tile) }, 3107);
        var row = (int)(tree.Branches.GroupBy(branch => branch.Bounds.Top).First(level => level.Count() == 2).Key / Tile);
        var (from, to) = direction > 0 ? (new Vector2i(29, row), new Vector2i(30, row)) : (new Vector2i(30, row), new Vector2i(29, row));
        using var world = new World(new WorldSetup(Hero, map, [new(1, ThingKind.PlayerSpawn, null, true, new(5f * Tile, 3f * Tile))]) { GiantTrees = [tree] });
        var check = new ReachCheck(Hero, ReachGrid.From(map, [tree]));
        Assert.True(check.CanStand(from.X, from.Y));
        Assert.True(check.CanStand(to.X, to.Y));

        var end = Walk(world, from, direction);

        Assert.True(end.Y < row, $"The real player walked over the gap to {end}.");
        var moves = check.Moves.Where(move => move.From == from).ToArray();
        Assert.DoesNotContain(moves, move => move.Kind == ReachMoveKind.Walk && move.To == to);
        Assert.Contains(moves, move => move.To == end);
        var across = moves.Where(move => move.Kind == ReachMoveKind.Jump && move.To.Y == row && (move.To.X - from.X) * direction > 0).ToArray();
        Assert.NotEmpty(across);
        Assert.All(across, jump => Assert.True(LandsOn(world, check, jump), jump.ToString()));
        Assert.True(check.From(from).IsReached(to.X, to.Y));
    }

    private static World CreateWorld(Traversal? tuned = null) => new(new WorldSetup(tuned ?? Hero, ReachCourse.Long(), [new(1, ThingKind.PlayerSpawn, null, true, new(5f * Tile, 12f * Tile))]));

    private static ReachMove[] EvenlyChosen(ReachMove[] moves, int count)
    {
        Assert.True(moves.Length >= count, $"The course has only {moves.Length} moves to choose from.");
        return [.. Enumerable.Range(0, count).Select(index => moves[index * moves.Length / count])];
    }

    /// <summary>Whether a jump first touches the ground in the row it should, at most one column off, without being hurt.</summary>
    private static bool LandsOn(World world, ReachCheck check, ReachMove jump)
    {
        var (player, script) = (world.Player, jump.Script);
        PlaceAt(world, script.RunUp ? jump.From.X - jump.Direction : jump.From.X, jump.From.Y, hangs: !check.CanStand(jump.From.X, jump.From.Y));
        for (var tick = 0; script.RunUp && (MiddleOf(player) - ((jump.From.X + 0.5f) * Tile)) * jump.Direction <= 0f && tick < LongestFlight; tick++)
        {
            world.Step(default(PlayerCommand) with { MoveX = jump.Direction });
        }

        var health = player.Health.Current;
        for (var tick = 0; tick < LongestFlight; tick++)
        {
            world.Step(default(PlayerCommand) with { MoveX = script.Steers(tick * World.TickSeconds) ? jump.Direction : 0f, JumpHeld = true });
            if (player.IsGrounded)
            {
                return RowOf(player) == jump.To.Y && Math.Abs(ColumnOf(player) - jump.To.X) <= 1 && player.Health.Current == health;
            }
        }

        return false;
    }

    /// <summary>Holds a direction from the middle of a cell until the player stands in the middle of the next one, or on another floor.</summary>
    private static Vector2i Walk(World world, Vector2i from, int direction)
    {
        var player = world.Player;
        PlaceAt(world, from.X, from.Y, hangs: false);
        var goal = (from.X + direction + 0.5f) * Tile;
        bool HasArrived() => player.IsGrounded && (RowOf(player) != from.Y || (MiddleOf(player) - goal) * direction >= 0f);
        for (var tick = 0; tick < LongestFlight && !HasArrived(); tick++)
        {
            world.Step(default(PlayerCommand) with { MoveX = direction });
        }

        return new(ColumnOf(player), RowOf(player));
    }

    /// <summary>
    /// Climbs the ladder of the course from its foot for as long as it goes up, then jumps off to a side and steers until it is
    /// over the floor there. Gives the row where the player ends, and whether it stands there on that side.
    /// </summary>
    private static (int Row, bool Stands) ClimbAndStepOff(int direction)
    {
        using var world = CreateWorld();
        var player = world.Player;
        PlaceAt(world, ReachCourse.LadderColumn, 1, hangs: false);
        float height;
        do
        {
            height = player.Feet.Y;
            world.Step(default(PlayerCommand) with { ClimbY = 1f });
        }
        while (player.Feet.Y > height);

        Assert.True(player.IsClimbingLadder);
        var floor = (ReachCourse.LadderColumn + 0.5f + (1.5f * direction)) * Tile;
        bool IsOverFloor() => (MiddleOf(player) - floor) * direction > 0f;
        for (var tick = 0; tick < LongestFlight && !player.IsGrounded; tick++)
        {
            world.Step(default(PlayerCommand) with { MoveX = IsOverFloor() ? 0f : direction, JumpHeld = true });
        }

        return (RowOf(player), player.IsGrounded && IsOverFloor());
    }

    /// <summary>Sets the player down in the middle of a cell, or has it hold the ladder there, and waits until it is still.</summary>
    private static void PlaceAt(World world, int column, int row, bool hangs)
    {
        var halfHeight = Hero.PlayerColliderSize.Y / 2f;
        var feet = row * Tile;
        if (hangs)
        {
            // On a ladder the player climbs no higher than with its middle at the top.
            var top = row;
            while (world.Setup.TileMap.GetTileKind(column, top).IsLadder())
            {
                top++;
            }

            feet = MathF.Min(feet, (top * Tile) - halfHeight);
        }

        world.Player.Reset(new((column + 0.5f) * Tile, feet + halfHeight));
        for (var tick = 0; tick < 10; tick++)
        {
            world.Step(default(PlayerCommand) with { ClimbY = hangs && tick == 0 ? 0.01f : 0f });
        }

        Assert.Equal(hangs, world.Player.IsClimbingLadder);
    }

    private static float MiddleOf(Player player) => (player.Body.WorldBounds.Left + player.Body.WorldBounds.Right) / 2f;

    private static int ColumnOf(Player player) => (int)MathF.Floor(MiddleOf(player) / Tile);

    private static int RowOf(Player player) => (int)MathF.Round(player.Feet.Y / Tile);
}
