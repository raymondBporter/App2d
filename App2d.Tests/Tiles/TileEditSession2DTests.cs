using App2d.Core.Tiles;

namespace App2d.Tests.Tiles;

public sealed class TileEditSession2DTests
{
    private static EditableTileMap2D NewMap() => new(16, 16, 32f, 4);

    [Fact]
    public void PaintingInsideAStrokeChangesTheMap()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(2, 3, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        var chunks = session.EndStroke();

        Assert.Equal(TileKind2D.Solid, map.GetTileKind(2, 3));
        Assert.Equal(new TileChunk2D(0, 0), Assert.Single(chunks));
    }

    [Fact]
    public void EndStrokeReportsOnlyChunksWhoseDataChanged()
    {
        // Tile (3,3) is a chunk corner, so the map raises ChunkChanged for 4 chunks —
        // but only chunk (0,0) actually owns the changed tile. Persistence must write
        // one chunk, not four; the extra events exist for visual invalidation only.
        var map = NewMap();
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(3, 3, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        var chunks = session.EndStroke();

        Assert.Equal(new TileChunk2D(0, 0), Assert.Single(chunks));
    }

    [Fact]
    public void PaintingTheSameKindIsNotRecorded()
    {
        var map = NewMap();
        map.SetTileKind(1, 1, TileKind2D.Solid);
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(1, 1, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        var chunks = session.EndStroke();

        Assert.Empty(chunks);
        Assert.Equal(0, session.UndoCount);
    }

    [Fact]
    public void OutOfBoundsPaintingIsIgnored()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(-1, 0, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.Paint(0, 99, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        var chunks = session.EndStroke();

        Assert.Empty(chunks);
    }

    [Fact]
    public void UndoRestoresEveryTileTheStrokeChanged()
    {
        var map = NewMap();
        map.SetTileKind(5, 5, TileKind2D.OneWay);
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(5, 5, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.Paint(6, 5, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.EndStroke();

        session.Undo();

        Assert.Equal(TileKind2D.OneWay, map.GetTileKind(5, 5));
        Assert.Equal(TileKind2D.Empty, map.GetTileKind(6, 5));
        Assert.Equal(0, session.UndoCount);
    }

    [Fact]
    public void UndoReturnsTheSameChunksThePaintingDirtied()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(3, 3, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.Paint(4, 4, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        var painted = session.EndStroke();

        var undone = session.Undo();

        Assert.Equal(painted.OrderBy(c => c.X).ThenBy(c => c.Y), undone.OrderBy(c => c.X).ThenBy(c => c.Y));
    }

    [Fact]
    public void UndoWithNothingRecordedIsANoOp()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);

        Assert.Empty(session.Undo());
    }

    [Fact]
    public void UndoUnwindsStrokesInReverseOrder()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(1, 1, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.EndStroke();

        session.BeginStroke();
        session.Paint(1, 1, new TileCell2D(TileKind2D.Spikes, 0), TileBrush.Tile);
        session.EndStroke();

        session.Undo();
        Assert.Equal(TileKind2D.Solid, map.GetTileKind(1, 1));

        session.Undo();
        Assert.Equal(TileKind2D.Empty, map.GetTileKind(1, 1));
    }

    [Fact]
    public void PaintLineFillsEveryTileBetweenTheEndpoints()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.PaintLine(0, 0, 4, 0, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.EndStroke();

        for (var x = 0; x <= 4; x++)
        {
            Assert.Equal(TileKind2D.Solid, map.GetTileKind(x, 0));
        }
    }

    [Fact]
    public void PaintLineHandlesDiagonalsWithoutGaps()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.PaintLine(0, 0, 3, 3, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.EndStroke();

        Assert.Equal(TileKind2D.Solid, map.GetTileKind(0, 0));
        Assert.Equal(TileKind2D.Solid, map.GetTileKind(3, 3));
        // Every step is orthogonally or diagonally adjacent: no skipped tiles.
        Assert.Equal(TileKind2D.Solid, map.GetTileKind(1, 1));
        Assert.Equal(TileKind2D.Solid, map.GetTileKind(2, 2));
    }

    [Fact]
    public void PaintOutsideAStrokeThrows()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);

        Assert.Throws<ArgumentException>(() => session.Paint(0, 0, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile));
    }

    [Fact]
    public void UndoRestoresThePreStrokeValueWhenOneStrokePaintsATileTwice()
    {
        var map = NewMap();
        map.SetTileKind(2, 2, TileKind2D.OneWay);
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(2, 2, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.Paint(2, 2, new TileCell2D(TileKind2D.Empty, 0), TileBrush.Tile);
        session.EndStroke();

        session.Undo();

        // Not TileKind2D.Solid: reverse replay must reach the value from before the
        // stroke began, not the intermediate one.
        Assert.Equal(TileKind2D.OneWay, map.GetTileKind(2, 2));
    }

    [Fact]
    public void UndoDuringAStrokeThrows()
    {
        var map = NewMap();
        var session = new TileEditSession2D(map);
        session.BeginStroke();

        Assert.Throws<ArgumentException>(() => session.Undo());
    }

    [Fact]
    public void UndoRestoresBothTileTypeAndTileset()
    {
        var map = new EditableTileMap2D(8, 8, 32f, 4, tilesetIds: ["cave", "moss"]);
        map.SetTile(2, 2, new TileCell2D(TileKind2D.OneWay, 0));
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.Paint(2, 2, new TileCell2D(TileKind2D.Solid, 1), TileBrush.Tile);
        session.EndStroke();
        session.Undo();

        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 0), map.GetTile(2, 2));
    }

    [Fact]
    public void FloodFillUsesFourWayConnectivityAndStopsAtDifferentCells()
    {
        var map = new EditableTileMap2D(5, 5, 32f, 5, tilesetIds: ["cave", "moss"]);
        map.SetTile(1, 1, new TileCell2D(TileKind2D.Solid, 0));
        map.SetTile(2, 1, new TileCell2D(TileKind2D.Solid, 0));
        map.SetTile(1, 2, new TileCell2D(TileKind2D.Solid, 0));
        map.SetTile(3, 3, new TileCell2D(TileKind2D.Solid, 0));
        map.SetTile(2, 2, new TileCell2D(TileKind2D.Solid, 1));
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.FloodFill(1, 1, new TileCell2D(TileKind2D.OneWay, 1), TileBrush.Tile);
        session.EndStroke();

        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 1), map.GetTile(1, 1));
        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 1), map.GetTile(2, 1));
        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 1), map.GetTile(1, 2));
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 1), map.GetTile(2, 2));
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 0), map.GetTile(3, 3));
    }

    [Fact]
    public void APaintedLineKeepsEachTilesOwnBackWall()
    {
        var map = new EditableTileMap2D(3, 1, 32f, 3, tilesetIds: ["cave", "moss"]);
        map.SetTile(1, 0, new TileCell2D(TileKind2D.Empty, 1, 2));
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.PaintLine(0, 0, 2, 0, new TileCell2D(TileKind2D.OneWay, 0), TileBrush.Tile);
        session.EndStroke();

        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 0), map.GetTile(0, 0));
        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 0, 2), map.GetTile(1, 0));
        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 0), map.GetTile(2, 0));

        session.Undo();

        Assert.Equal(new TileCell2D(TileKind2D.Empty, 1, 2), map.GetTile(1, 0));
    }

    [Fact]
    public void PaintingATileKeepsItsBackWall()
    {
        var map = WithCell(new(TileKind2D.Empty, 0, 3));
        Paint(new TileEditSession2D(map), new(TileKind2D.Solid, 2), TileBrush.Tile);

        Assert.Equal(new TileCell2D(TileKind2D.Solid, 2, 3), map.GetTile(4, 4));
    }

    [Fact]
    public void PaintingABackWallKeepsItsTile()
    {
        var map = WithCell(new(TileKind2D.OneWay, 2));
        Paint(new TileEditSession2D(map), new(TileKind2D.Empty, 0, 3), TileBrush.BackWall);

        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 2, 3), map.GetTile(4, 4));
    }

    [Theory]
    [InlineData(TileBrush.Tile)]
    [InlineData(TileBrush.BackWall)]
    public void UndoBringsBackBothParts(TileBrush brush)
    {
        var before = new TileCell2D(TileKind2D.OneWay, 1, 2);
        var map = WithCell(before);
        var session = new TileEditSession2D(map);
        Paint(session, new(TileKind2D.Solid, 2, 3), brush);
        Assert.NotEqual(before, map.GetTile(4, 4));

        session.Undo();

        Assert.Equal(before, map.GetTile(4, 4));
    }

    /// <summary>The generator gives rock no wall, so a hole dug beside a cave or a room would show the sky.</summary>
    [Theory]
    [InlineData(TileKind2D.Empty, -1, 0)]
    [InlineData(TileKind2D.Empty, 1, 0)]
    [InlineData(TileKind2D.Empty, 0, -1)]
    [InlineData(TileKind2D.Empty, 0, 1)]
    [InlineData(TileKind2D.Ladder, 1, 0)]
    [InlineData(TileKind2D.OneWay, 0, 1)]
    public void RockReplacedBesideAnInsideTakesTheWallFromThere(TileKind2D kind, int insideX, int insideY)
    {
        var rock = new TileCell2D(TileKind2D.Solid, 1);
        var map = WithCell(rock);
        // Rock may have a wall too, but nobody sees that one.
        foreach (var (x, y) in new[] { (3, 4), (5, 4), (4, 3), (4, 5) })
        {
            map.SetTile(x, y, new(TileKind2D.Solid, 1, 1));
        }

        map.SetTile(4 + insideX, 4 + insideY, new(TileKind2D.Empty, 0, 3));
        var session = new TileEditSession2D(map);

        Paint(session, new(kind, 2), TileBrush.Tile);

        Assert.Equal(new TileCell2D(kind, 2, 3), map.GetTile(4, 4));
        session.Undo();
        Assert.Equal(rock, map.GetTile(4, 4));
    }

    [Fact]
    public void AStrokeDigsOnWithTheWallBehindIt()
    {
        var map = new EditableTileMap2D(6, 1, 32f, 3, tilesetIds: ["cave", "moss"]);
        map.SetTile(0, 0, new(TileKind2D.Empty, 0, 2));
        for (var x = 1; x < 6; x++)
        {
            map.SetTile(x, 0, new(TileKind2D.Solid, 1));
        }

        var session = new TileEditSession2D(map);
        session.BeginStroke();
        session.PaintLine(1, 0, 4, 0, default, TileBrush.Tile);
        session.EndStroke();

        Assert.All(Enumerable.Range(1, 4), x => Assert.Equal(new TileCell2D(TileKind2D.Empty, 0, 2), map.GetTile(x, 0)));
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 1), map.GetTile(5, 0));
        session.Undo();
        Assert.All(Enumerable.Range(1, 5), x => Assert.Equal(new TileCell2D(TileKind2D.Solid, 1), map.GetTile(x, 0)));
    }

    /// <summary>A slanted line steps from corner to corner, so a tile may touch the one dug before it only there.</summary>
    [Theory]
    [InlineData(5, 5)]
    [InlineData(-5, 5)]
    [InlineData(5, -5)]
    [InlineData(-5, -5)]
    [InlineData(5, 2)]
    [InlineData(-2, 5)]
    public void ASlantedStrokeDigsOnWithTheWallBehindIt(int slantX, int slantY)
    {
        var rock = new TileCell2D(TileKind2D.Solid, 1);
        var map = new EditableTileMap2D(13, 13, 32f, 4, tilesetIds: ["cave", "moss"]);
        for (var index = 0; index < 13 * 13; index++)
        {
            map.SetTile(index % 13, index / 13, rock);
        }

        map.SetTile(6, 6, new(TileKind2D.Empty, 0, 2));
        var session = new TileEditSession2D(map);
        session.BeginStroke();
        session.PaintLine(6, 6, 6 + slantX, 6 + slantY, default, TileBrush.Tile);
        session.EndStroke();

        var dug = Cells(map).Where(cell => cell != rock).ToArray();
        Assert.Equal(6, dug.Length);
        Assert.All(dug, static cell => Assert.Equal(new TileCell2D(TileKind2D.Empty, 0, 2), cell));
        session.Undo();
        Assert.Single(Cells(map), cell => cell != rock);
    }

    /// <summary>The corner of a tower touches the room inside only at its own corner, and the sky at its sides.</summary>
    [Fact]
    public void AnOutsideCornerTakenAwayShowsTheSky()
    {
        var map = WithCell(new(TileKind2D.Solid, 1));
        map.SetTile(5, 4, new(TileKind2D.Solid, 1));
        map.SetTile(4, 5, new(TileKind2D.Solid, 1));
        map.SetTile(5, 5, new(TileKind2D.Empty, 0, 3));

        Paint(new TileEditSession2D(map), default, TileBrush.Tile);

        Assert.Equal(default, map.GetTile(4, 4));
    }

    [Fact]
    public void RockTakenAwayUnderTheOpenSkyShowsTheSky()
    {
        var map = WithCell(new(TileKind2D.Solid, 1));
        map.SetTile(4, 3, new(TileKind2D.Solid, 1, 3));

        Paint(new TileEditSession2D(map), default, TileBrush.Tile);

        Assert.Equal(default, map.GetTile(4, 4));
    }

    /// <summary>Only rock hides what is behind it. A plank in the mouth of a cave stays in the open.</summary>
    [Fact]
    public void ATileThatWasSeenThroughTakesNoWallFromBesideIt()
    {
        var map = WithCell(default);
        map.SetTile(3, 4, new(TileKind2D.Empty, 0, 3));

        Paint(new TileEditSession2D(map), new(TileKind2D.OneWay, 1), TileBrush.Tile);

        Assert.Equal(new TileCell2D(TileKind2D.OneWay, 1), map.GetTile(4, 4));
    }

    [Fact]
    public void AWallThatWasTakenFromBesideCanBeTakenAwayAgain()
    {
        var map = WithCell(new(TileKind2D.Solid, 1));
        map.SetTile(3, 4, new(TileKind2D.Empty, 0, 3));
        var session = new TileEditSession2D(map);
        Paint(session, default, TileBrush.Tile);
        Assert.Equal(3, map.GetBackWall(4, 4));

        Paint(session, default, TileBrush.BackWall);

        Assert.Equal(default, map.GetTile(4, 4));
    }

    [Fact]
    public void FloodFillingABackWallKeepsEveryTile()
    {
        // Two empty tiles that only differ in the tileset they would not show.
        var map = new EditableTileMap2D(3, 1, 32f, 3, tilesetIds: ["cave", "moss"]);
        map.SetTile(1, 0, new TileCell2D(TileKind2D.Empty, 1));
        map.SetTile(2, 0, new TileCell2D(TileKind2D.Solid, 1));
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.FloodFill(0, 0, new TileCell2D(TileKind2D.Empty, 0, 2), TileBrush.BackWall);
        session.EndStroke();

        Assert.Equal(new TileCell2D(TileKind2D.Empty, 0, 2), map.GetTile(0, 0));
        Assert.Equal(new TileCell2D(TileKind2D.Empty, 1, 2), map.GetTile(1, 0));
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 1), map.GetTile(2, 0));
    }

    private static IEnumerable<TileCell2D> Cells(EditableTileMap2D map) =>
        Enumerable.Range(0, map.Width * map.Height).Select(index => map.GetTile(index % map.Width, index / map.Width));

    private static EditableTileMap2D WithCell(TileCell2D cell)
    {
        var map = new EditableTileMap2D(8, 8, 32f, 4, tilesetIds: ["cave", "moss", "rock"]);
        map.SetTile(4, 4, cell);
        return map;
    }

    private static void Paint(TileEditSession2D session, TileCell2D cell, TileBrush brush)
    {
        session.BeginStroke();
        session.Paint(4, 4, cell, brush);
        session.EndStroke();
    }

    [Fact]
    public void FloodFillStopsWhereTheBackWallChanges()
    {
        // The sky, then a cave whose last tile has another back wall.
        var map = new EditableTileMap2D(5, 1, 32f, 5, tilesetIds: ["cave", "moss"]);
        map.SetTile(1, 0, new TileCell2D(TileKind2D.Empty, 0, 1));
        map.SetTile(2, 0, new TileCell2D(TileKind2D.Empty, 1, 1));
        map.SetTile(3, 0, new TileCell2D(TileKind2D.Empty, 0, 2));
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.FloodFill(1, 0, new TileCell2D(TileKind2D.Solid, 1, 1), TileBrush.Tile);
        session.EndStroke();

        Assert.Equal(default, map.GetTile(0, 0));
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 1, 1), map.GetTile(1, 0));
        Assert.Equal(new TileCell2D(TileKind2D.Solid, 1, 1), map.GetTile(2, 0));
        Assert.Equal(new TileCell2D(TileKind2D.Empty, 0, 2), map.GetTile(3, 0));
        Assert.Equal(default, map.GetTile(4, 0));
    }

    [Fact]
    public void FloodFillTreatsAllEmptyTilesAsOneRegionRegardlessOfRetainedTileset()
    {
        var map = new EditableTileMap2D(3, 1, 32f, 3, tilesetIds: ["cave", "moss"]);
        map.SetTile(1, 0, new TileCell2D(TileKind2D.Empty, 1));
        var session = new TileEditSession2D(map);

        session.BeginStroke();
        session.FloodFill(0, 0, new TileCell2D(TileKind2D.Solid, 0), TileBrush.Tile);
        session.EndStroke();

        for (var x = 0; x < 3; x++)
        {
            Assert.Equal(TileKind2D.Solid, map.GetTileKind(x, 0));
        }
    }
}
