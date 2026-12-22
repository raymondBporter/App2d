using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.WorldGeneration;
using System.Collections.Immutable;

namespace App2d.Tests.Game.WorldGeneration;

public sealed class StandingPlaceTests(GeneratedZones zones) : IClassFixture<GeneratedZones>
{
    private const float Tile = WorldPlan.TileSize;

    private static readonly Traversal Hero = LevelFiles.HeroTraversal();

    [Fact]
    public void ThePlayerNeverEndsUpInsideATile()
    {
        var made = zones.Whole[0];
        ImmutableArray<GiantTree> trees = [.. made.Zones.SelectMany(zone => zone.Trees).Select(ZoneBuilder.TreeAt)];
        var tiles = from x in Enumerable.Range(0, made.Map.Width) from y in Enumerable.Range(0, made.Map.Height) select new Vector2i(x, y);
        // Spots all over the world, in rock and in the air, every fifth of the spikes, and spots on every side of the world.
        Vector2f[] wanted =
        [
            .. from x in Enumerable.Range(0, 30) from y in Enumerable.Range(0, 10) select new Vector2f((x * 160f) + 7.3f, (y * 30f) + 11.6f) * Tile,
            .. tiles.Where(tile => made.Map.GetTileKind(tile.X, tile.Y).IsSpikes()).Where((_, index) => index % 5 == 0).Select(tile => new Vector2f(tile.X + 0.5f, tile.Y + 0.5f) * Tile),
            new(-5_000f, 4_000f), new(1e9f, 4_000f), new(20_000f, -5_000f), new(20_000f, 1e6f), new(-1f, -1f),
        ];
        Assert.Contains(wanted, spot => made.Map.IsSolid((int)(spot.X / Tile), (int)(spot.Y / Tile)));
        var places = wanted.Select(spot => StandingPlace.Nearest(made.Map, trees, Hero, spot)).ToArray();
        var half = Hero.PlayerColliderSize / 2f;
        Assert.All(places, place =>
        {
            var (min, max) = (place - half, place + half);
            for (var x = (int)MathF.Floor(min.X / Tile); x <= (int)MathF.Floor(max.X / Tile); x++)
            {
                for (var y = (int)MathF.Floor(min.Y / Tile); y <= (int)MathF.Floor(max.Y / Tile); y++)
                {
                    Assert.True(made.Map.GridSize.Contains(x, y) && made.Map.GetTileKind(x, y) is TileKind2D.Empty or TileKind2D.Ladder, $"The player at {place} is in the tile {x}, {y}.");
                }
            }
        });

        // The real player stands there.
        using var game = new World(new WorldSetup(Hero, made.Map, []) { GiantTrees = trees });
        Assert.All(places.Index().Where(place => place.Index % 9 == 0 || place.Index >= places.Length - 5), place =>
        {
            game.Travel(place.Item);
            for (var tick = 0; tick < 20; tick++)
            {
                game.Step(default);
            }

            Assert.True(game.Player.IsGrounded, $"The player at {place.Item} does not stand.");
            Assert.InRange((game.Player.Position - place.Item).Length(), 0f, Hero.GroundProbeDistance + 0.5f);
        });
    }

    private static int RowOf(Vector2f place) => (int)MathF.Floor((place.Y - (Hero.PlayerColliderSize.Y / 2f)) / Tile);

    [Fact]
    public void ItIsTheNearestPlace()
    {
        // Steps down to the right, spikes along one of them, and a room of two rows in the rock, which is too low.
        const int Width = 400;
        static int StepAt(int x) => 50 - (x / 10);
        static bool HasSpikes(int x) => x is >= 100 and < 110;
        var map = new EditableTileMap2D(Width, 60, Tile, WorldPlan.ChunkSize, new(-320f, 64f));
        map.Fill((x, y) => y < StepAt(x) && !(x is >= 20 and < 30 && y is 30 or 31) ? TileKind2D.Solid : HasSpikes(x) && y == StepAt(x) ? TileKind2D.Spikes : TileKind2D.Empty);
        var steps = Enumerable.Range(0, Width).Where(x => !HasSpikes(x)).Select(x => map.Origin + new Vector2f((x + 0.5f) * Tile, (StepAt(x) * Tile) + (Hero.PlayerColliderSize.Y / 2f) + Hero.GroundProbeDistance)).ToArray();
        Assert.Equal(steps[203 - 10], StandingPlace.Nearest(map, [], Hero, steps[203 - 10]));
        var random = new Random(1);
        for (var i = 0; i < 300; i++)
        {
            var wanted = map.Origin + new Vector2f(random.Next(-3_000, 16_000), random.Next(-3_000, 5_000));
            Assert.Equal(steps.Min(step => (step - wanted).Length()), (StandingPlace.Nearest(map, [], Hero, wanted) - wanted).Length(), 0.01f);
        }
    }

    [Fact]
    public void AFloorComesBeforeABranch()
    {
        var map = new EditableTileMap2D(100, 90, Tile, WorldPlan.ChunkSize);
        map.Fill((_, y) => y < 10 ? TileKind2D.Solid : TileKind2D.Empty);
        var tree = GiantTree.At(new(50.5f * Tile, 10 * Tile));
        var branches = tree.Branches.OrderBy(branch => branch.Bounds.Top).ToArray();

        // Among the lowest branches the ground is farther away, but not much.
        Assert.Equal(10, RowOf(StandingPlace.Nearest(map, [tree], Hero, branches[1].Bounds.Center)));
        // In the crown the branches are all there is.
        var top = branches[^1].Bounds;
        Assert.InRange(RowOf(StandingPlace.Nearest(map, [tree], Hero, new(top.Center.X, top.Top))), 40, 90);
    }

    [Fact]
    public void ThePlayersHeadStaysInsideTheMap()
    {
        const int Height = 40;
        Assert.Equal(3, Hero.StandingPassageTiles);
        // The body needs three rows, and there are only two above the first of these floors.
        Assert.Equal(10, RowAbove(Height - 3));
        Assert.Equal(Height - 3, RowAbove(Height - 4));

        // The row in which the player stands who wants to be on a floor in the sky, high above the ground.
        static int RowAbove(int floor)
        {
            var map = new EditableTileMap2D(64, Height, Tile, WorldPlan.ChunkSize);
            map.Fill((_, y) => y < 10 || y == floor ? TileKind2D.Solid : TileKind2D.Empty);
            return RowOf(StandingPlace.Nearest(map, [], Hero, new Vector2f(32f, floor + 1) * Tile));
        }
    }

    [Fact]
    public void AMapWithoutAFloorHasNoPlace() =>
        Assert.Throws<InvalidOperationException>(() => StandingPlace.Nearest(new EditableTileMap2D(200, 40, Tile, WorldPlan.ChunkSize), [], Hero, Vector2f.Zero));
}
