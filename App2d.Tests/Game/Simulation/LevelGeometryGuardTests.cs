using App2d.Core.Tiles;

namespace App2d.Tests.Game;

public sealed class SideScrollerLevel2DGeometryGuardTests
{
    private static Traversal DefaultTraversal() =>
        (Traversal)Activator.CreateInstance(typeof(Traversal), nonPublic: true)!;

    private static EditableTileMap2D ValidMap() =>
        new(
            Level.WorldWidthTiles,
            Level.WorldHeightTiles,
            32f,
            Level.ChunkSizeTiles,
            Level.WorldOrigin);

    [Fact]
    public void MatchingGeometryConstructsSuccessfully()
    {
        var level = new Level(DefaultTraversal(), ValidMap());
        Assert.NotNull(level);
    }

    [Fact]
    public void MismatchedTileSizeThrows()
    {
        var map = new EditableTileMap2D(
            Level.WorldWidthTiles,
            Level.WorldHeightTiles,
            16f,
            Level.ChunkSizeTiles,
            Level.WorldOrigin);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Level(DefaultTraversal(), map));
    }

    [Fact]
    public void AuthoredWidthIsAccepted()
    {
        var map = new EditableTileMap2D(
            Level.WorldWidthTiles - 1,
            Level.WorldHeightTiles,
            32f,
            Level.ChunkSizeTiles,
            Level.WorldOrigin);

        using var level = new Level(DefaultTraversal(), map);
        Assert.Same(map, level.TileMap);
    }

    [Fact]
    public void AuthoredHeightIsAccepted()
    {
        var map = new EditableTileMap2D(
            Level.WorldWidthTiles,
            Level.WorldHeightTiles - 1,
            32f,
            Level.ChunkSizeTiles,
            Level.WorldOrigin);

        using var level = new Level(DefaultTraversal(), map);
        Assert.Same(map, level.TileMap);
    }

    [Fact]
    public void AuthoredOriginIsAccepted()
    {
        var map = new EditableTileMap2D(
            Level.WorldWidthTiles,
            Level.WorldHeightTiles,
            32f,
            Level.ChunkSizeTiles,
            Level.WorldOrigin + new Vector2f(1f, 0f));

        using var level = new Level(DefaultTraversal(), map);
        Assert.Same(map, level.TileMap);
    }
}
