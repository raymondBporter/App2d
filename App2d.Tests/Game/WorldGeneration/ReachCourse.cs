using App2d.Core.Tiles;
using App2d.WorldGeneration;

namespace App2d.Tests.Game.WorldGeneration;

/// <summary>
/// Small maps drawn as rows of text, the top row first and row 0 last: '#' is rock, '=' planks, 'H' a ladder, '^' spikes and a
/// space is open.
/// </summary>
internal static class ReachCourse
{
    /// <summary>Where the ladder of the long course stands, and the row above its highest rung.</summary>
    public const int LadderColumn = 177, LadderTop = 13;

    public static EditableTileMap2D Map(params string[] rows)
    {
        var map = new EditableTileMap2D(rows[0].Length, rows.Length, 32f, 32);
        map.Fill((x, y) => rows[^(y + 1)][x] switch
        {
            '#' => TileKind2D.Solid,
            '=' => TileKind2D.OneWay,
            'H' => TileKind2D.Ladder,
            '^' => TileKind2D.Spikes,
            ' ' => TileKind2D.Empty,
            var other => throw new ArgumentException($"'{other}' is not a kind of tile.", nameof(rows)),
        });
        return map;
    }

    public static ReachGrid Grid(params string[] rows) => ReachGrid.From(Map(rows), []);

    /// <summary>
    /// A course of 200 by 60 between two walls: steps of 1 to 4 up and down, gaps of 2 to 7, planks at 3 and 4, a low ceiling, a
    /// spike pit, and a shaft with a ladder of twelve from row 1 up to floors at row 13 on both sides.
    /// </summary>
    public static EditableTileMap2D Long()
    {
        // The first column of each stretch of ground, and the row of its floor.
        (int X, int Floor)[] ground =
        [
            (0, 60), (2, 10),
            (14, 11), (20, 13), (26, 16), (32, 20), (38, 16), (44, 13), (50, 11), (56, 10),
            (62, 2), (64, 10), (70, 2), (73, 10), (79, 2), (83, 10), (89, 2), (94, 10), (100, 2), (106, 10), (112, 2), (119, 10),
            (158, 7), (164, 10),
            (170, 13), (LadderColumn - 1, 1), (LadderColumn + 2, 13), (190, 10), (198, 60),
        ];
        var map = new EditableTileMap2D(200, 60, 32f, 32);
        map.Fill((x, y) => (x, y) switch
        {
            _ when y < ground.Last(stretch => stretch.X <= x).Floor => TileKind2D.Solid,
            ( >= 126 and <= 133, 12) or ( >= 136 and <= 143, 13 or 17) => TileKind2D.OneWay,
            ( >= 146 and <= 155, >= 13 and <= 15) => TileKind2D.Solid,
            ( >= 158 and <= 163, 7) => TileKind2D.Spikes,
            (LadderColumn, < LadderTop) => TileKind2D.Ladder,
            _ => TileKind2D.Empty,
        });
        return map;
    }
}
