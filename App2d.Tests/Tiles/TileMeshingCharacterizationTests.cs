using App2d.Core.Tiles;

namespace App2d.Tests.Tiles;

public sealed class TileMeshingCharacterizationTests
{
    [Fact]
    public void EditableMapMergesSolidBlocksGreedily()
    {
        var map = new EditableTileMap2D(4, 3, 2f, chunkSize: 4);
        map.Fill((x, y) => y < 2 || x == 0 ? TileKind2D.Solid : TileKind2D.Empty);

        var rectangles = map.BuildCollisionRectangles(new TileChunk2D(0, 0));

        Assert.Equal(2, rectangles.Count);
        Assert.All(rectangles, r => Assert.Equal(TileKind2D.Solid, r.Kind));
        Assert.Contains(rectangles, r => r.Bounds.Min == Vector2f.Zero && r.Bounds.Max == new Vector2f(8f, 4f));
        Assert.Contains(rectangles, r => r.Bounds.Min == new Vector2f(0f, 4f) && r.Bounds.Max == new Vector2f(2f, 6f));
    }

    [Fact]
    public void EditableMapKeepsOneWayRowsOneTileTall()
    {
        // 3x3 chunk: bottom row solid, middle row one-way, top empty.
        var map = new EditableTileMap2D(3, 3, 1f, 3);
        map.Fill((_, y) => y switch
        {
            0 => TileKind2D.Solid,
            1 => TileKind2D.OneWay,
            _ => TileKind2D.Empty
        });

        var rectangles = map.BuildCollisionRectangles(new TileChunk2D(0, 0));

        Assert.Equal(2, rectangles.Count);
        Assert.Contains(rectangles, r => r.Kind == TileKind2D.Solid && r.Bounds.Max.Y == 1f);
        Assert.Contains(rectangles, r => r.Kind == TileKind2D.OneWay && r.Bounds.Min.Y == 1f && r.Bounds.Max.Y == 2f);
    }
}
