using App2d.Core.Tiles;
using App2d.Views.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class WorldTileMapTests
{
    [Fact]
    public void EditingOneEndChangesThePitchInEveryChunkOfTheRamp()
    {
        var map = new EditableTileMap2D(16, 4, 32, 4, new(-64, 0));
        map.Fill((x, y) => y == 1 && x < 12 ? TileKind2D.SlopeUp : TileKind2D.Empty);
        using var world = new WorldTileMap2D([map]);
        using var terrain = new TerrainSource(world);
        var far = new TileChunk2D(2, 0);
        var before = terrain.GetChunk(far);
        Assert.Equal(new TileSlope2D(32f * 8 / 12, 32f), Assert.Single(before.Collisions).Slope);

        map.SetTileKind(1, 1, TileKind2D.Empty);
        var after = terrain.GetChunk(far);
        Assert.NotSame(before, after);
        Assert.Equal(new TileSlope2D(32f * 6 / 10, 32f), Assert.Single(after.Collisions).Slope);
    }

    [Fact]
    public void AdjacentMapsShareTerrainHalosCollisionAndCatalogs()
    {
        var left = new EditableTileMap2D(3, 4, 32, 2, new(-96, 0), ["grass"]);
        var right = new EditableTileMap2D(3, 4, 32, 2, Vector2f.Zero, ["stone"]);
        left.SetTileKind(2, 0, TileKind2D.Solid);
        right.SetTileKind(0, 0, TileKind2D.Solid);
        using var world = new WorldTileMap2D([left, right]);
        Assert.Equal(6, world.Width);
        Assert.Equal(new Vector2f(-96, 0), world.Origin);
        Assert.Equal((byte)0, world.GetTilesetIndex(2, 0));
        Assert.Equal((byte)1, world.GetTilesetIndex(3, 0));
        var snapshot = TerrainChunk.Capture(world, new(1, 0), 1);
        Assert.True(snapshot.IsSolid(2, 0));
        Assert.True(snapshot.IsSolid(3, 0));
        var collision = Assert.Single(snapshot.Collisions);
        Assert.Equal(new Vector2f(-32, 0), collision.Bounds.Min);
        Assert.Equal(new Vector2f(32, 32), collision.Bounds.Max);
        var dirty = new HashSet<TileChunk2D>();
        world.ChunkChanged += c => dirty.Add(c);
        right.SetTileKind(0, 0, TileKind2D.Empty);
        Assert.Contains(new TileChunk2D(1, 0), dirty);
        Assert.Contains(new TileChunk2D(2, 0), dirty);
        Assert.False(world.IsSolid(3, 0));
        Assert.True(world.IsSolid(2, 0));
    }

    [Fact]
    public void ACombinedMapFindsEachMapsOwnBackWallTileset()
    {
        var left = new EditableTileMap2D(3, 4, 32, 2, new(-96, 0), ["grass", "stone"]);
        var right = new EditableTileMap2D(3, 4, 32, 2, Vector2f.Zero, ["moss", "grass"]);
        left.SetTile(2, 0, new(TileKind2D.Empty, 0, 2));
        right.SetTile(0, 0, new(TileKind2D.Solid, 1, 1));
        right.SetTile(1, 0, new(TileKind2D.Empty, 0, 2));
        using var world = new WorldTileMap2D([left, right]);
        Assert.Equal(["grass", "stone", "moss"], world.TilesetIds);

        // The picture of a chunk takes its neighbour's cells whole as well.
        foreach (var map in new IChunkedTileMap2D[] { world, TerrainChunk.Capture(world, new(1, 0), 1) })
        {
            Assert.Equal("stone", BackWallOf(map, 2));
            Assert.Equal("moss", BackWallOf(map, 3));
            Assert.Equal("grass", map.TilesetIds[map.GetTilesetIndex(3, 0)]);
            Assert.Equal("grass", BackWallOf(map, 4));
            Assert.Equal(0, map.GetBackWall(2, 1));
        }

        Assert.Equal(0, world.GetBackWall(6, 0));

        static string BackWallOf(IChunkedTileMap2D map, int x) => map.TilesetIds[map.GetBackWall(x, 0) - 1];
    }

    [Fact]
    public void SparseGapsAreEmptyAndDisposalUnsubscribes()
    {
        var left = new EditableTileMap2D(2, 2, 32, 2);
        var right = new EditableTileMap2D(2, 2, 32, 2, new(3200, 0));
        var world = new WorldTileMap2D([left, right]);
        Assert.Equal(102, world.Width);
        Assert.False(world.IsSolid(50, 0));
        Assert.Empty(world.BuildCollisionRectangles(new(25, 0)));
        var changes = 0;
        world.ChunkChanged += _ => changes++;
        world.Dispose();
        left.SetTileKind(1, 0, TileKind2D.Solid);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void OverlapAndMisalignedMapsAreRejected()
    {
        var first = new EditableTileMap2D(4, 4, 32, 2);
        Assert.ThrowsAny<ArgumentException>(() => new WorldTileMap2D([first, new(4, 4, 32, 2, new(64, 0))]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorldTileMap2D([first, new(4, 4, 32, 2, new(129, 0))]));
        Assert.ThrowsAny<ArgumentException>(() => new WorldTileMap2D([first, new(4, 4, 16, 2, new(128, 0))]));
    }
}
