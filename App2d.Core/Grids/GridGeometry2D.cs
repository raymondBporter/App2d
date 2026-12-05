using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Validation;

namespace App2d.Core.Grids;

/// <summary>
/// Uniform axis-aligned grid geometry, independent of storage and dimensions. Origin is the lower-left
/// corner of cell (0,0); Y increases upward. Cells own their minimum edge and exclude their maximum edge.
/// Default is uninitialized: Try methods return false, other geometry operations reject it.
/// </summary>
public readonly record struct GridGeometry2D
{
    public GridGeometry2D(float cellSize, Vector2f origin = default) : this(new Size2D(cellSize, cellSize), origin) { }

    public GridGeometry2D(Vector2f cellSize, Vector2f origin = default) : this(Size2D.FromVector2(cellSize), origin) { }

    public GridGeometry2D(Size2D cellSize, Vector2f origin = default)
    {
        Ensure.ThrowIf(!cellSize.IsValid, "Cell size must have positive finite dimensions.", nameof(cellSize));
        Ensure.Finite(origin);
        CellSize = cellSize;
        Origin = origin;
    }

    public Size2D CellSize { get; }
    public Vector2f Origin { get; }
    public bool IsValid => CellSize.IsValid && NumericValidation.IsFinite(Origin);

    public Vector2i WorldToCell(Vector2f position)
    {
        Ensure.ThrowIf(!IsValid, "Grid geometry must be initialized with a positive finite cell size.");
        if (!TryWorldToCell(position, out var cell))
        {
            Ensure.ThrowOutOfRange(position, "Position must be finite and map to 32-bit cell coordinates.");
        }

        return cell;
    }

    public bool TryWorldToCell(Vector2f position, out Vector2i cell)
    {
        cell = default;
        if (!IsValid || !NumericValidation.IsFinite(position))
        {
            return false;
        }
        // Double intermediates avoid overflowing a float subtraction or wrapping a float-to-int conversion.
        var x = Math.Floor(((double)position.X - Origin.X) / CellSize.Width);
        var y = Math.Floor(((double)position.Y - Origin.Y) / CellSize.Height);
        if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue)
        {
            return false;
        }

        cell = new((int)x, (int)y);
        return true;
    }

    /// <summary>Clamps to a nonempty finite grid. Even distant finite world positions safely reach an edge cell.</summary>
    public Vector2i WorldToCellClamped(Vector2f position, GridSize2D size)
    {
        Ensure.ThrowIf(!IsValid, "Grid geometry must be initialized with a positive finite cell size.");
        Ensure.Finite(position);
        Ensure.ThrowIf(size.IsEmpty, "Cannot clamp to an empty grid.", nameof(size));
        return new(
            (int)Math.Clamp(Math.Floor(((double)position.X - Origin.X) / CellSize.Width), 0, size.Width - 1),
            (int)Math.Clamp(Math.Floor(((double)position.Y - Origin.Y) / CellSize.Height), 0, size.Height - 1));
    }

    public Rect2f GetCellBounds(Vector2i cell) => Rect2f.Builder.Create(
        Corner(cell.X, cell.Y), Corner((double)cell.X + 1, (double)cell.Y + 1));

    public Vector2f GetCellCenter(Vector2i cell) => Corner(cell.X + .5, cell.Y + .5);

    /// <summary>Snaps a finite world point to its nearest cell corner. Halfway ties round to an even grid index.</summary>
    public Vector2f SnapToNearestCorner(Vector2f position)
    {
        Ensure.ThrowIf(!IsValid, "Grid geometry must be initialized with a positive finite cell size.");
        Ensure.Finite(position);
        return Corner(
            Math.Round(((double)position.X - Origin.X) / CellSize.Width),
            Math.Round(((double)position.Y - Origin.Y) / CellSize.Height));
    }

    public Rect2f GetBounds(GridSize2D size) => Rect2f.Builder.Create(Corner(0, 0), Corner(size.Width, size.Height));

    public Rect2f GetBounds(GridCellRange2D cells)
    {
        Ensure.ThrowIf(cells.IsEmpty, "An empty cell range has no world bounds.", nameof(cells));
        return Rect2f.Builder.Create(Corner(cells.Minimum.X, cells.Minimum.Y),
            Corner((double)cells.Maximum.X + 1, (double)cells.Maximum.Y + 1));
    }

    /// <summary>
    /// Maps both corners with floor, including the cell owning the maximum endpoint. This conservative
    /// coverage preserves edge contacts in a broad phase. A zero-area rectangle maps to its point's cell.
    /// </summary>
    public GridCellRange2D GetCellRange<TRect>(TRect bounds) where TRect : IRect2f
    {
        // Value-type rectangles cannot be null; avoid boxing them in unoptimized builds.
        if (!typeof(TRect).IsValueType)
        {
            Ensure.ThrowIfNull(bounds);
        }

        Ensure.ThrowIf(!IsValid, "Grid geometry must be initialized with a positive finite cell size.");
        if (!TryGetCellRange(bounds, out var cells))
        {
            Ensure.ThrowOutOfRange(bounds, "Bounds must be finite, ordered, and fit the grid coordinate and cell-count limits.");
        }

        return cells;
    }

    /// <summary>False means a sparse spatial index must use its overflow/fallback path, not skip the object.</summary>
    public bool TryGetCellRange<TRect>(TRect bounds, out GridCellRange2D cells) where TRect : IRect2f
    {
        cells = default;
        if ((!typeof(TRect).IsValueType && bounds is null) ||
            !NumericValidation.IsLessThanOrEqual(bounds.Min, bounds.Max) ||
            !TryWorldToCell(bounds.Min, out var min) || !TryWorldToCell(bounds.Max, out var max))
        {
            return false;
        }

        var width = (long)max.X - min.X + 1;
        var height = (long)max.Y - min.Y + 1;
        if (width > long.MaxValue / height)
        {
            return false;
        }

        cells = new(min, max);
        return true;
    }

    /// <summary>Clips a finite ordered rectangle to a finite grid. Disjoint or empty grids return an empty range.</summary>
    public GridCellRange2D GetCellRange<TRect>(TRect bounds, GridSize2D size) where TRect : IRect2f
    {
        if (!typeof(TRect).IsValueType)
        {
            Ensure.ThrowIfNull(bounds);
        }

        Ensure.GreaterThanOrEqual(bounds.Max, bounds.Min, nameof(bounds), nameof(bounds));
        var world = GetBounds(size);
        if (size.IsEmpty || !world.TryIntersect(bounds, out var clipped))
        {
            return default;
        }

        return new(WorldToCellClamped(clipped.Min, size), WorldToCellClamped(clipped.Max, size));
    }

    private Vector2f Corner(double x, double y)
    {
        Ensure.ThrowIf(!IsValid, "Grid geometry must be initialized with a positive finite cell size.");
        var point = new Vector2f((float)(Origin.X + x * CellSize.Width), (float)(Origin.Y + y * CellSize.Height));
        if (!NumericValidation.IsFinite(point))
        {
            Ensure.ThrowOutOfRange(point, "Grid bounds must fit finite world coordinates.");
        }

        return point;
    }
}
