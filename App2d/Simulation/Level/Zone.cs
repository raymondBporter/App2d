using App2d.Core.Geometry.Primitives;
using App2d.Core.Validation;
using App2d.Core.Geometry.Primitives.Operations;

namespace App2d.Simulation.Level;

/// <summary>A named rectangular region in world units, independent of any zone consumer.</summary>
public sealed record Zone
{
    public Zone(string id, string name, Rect2f bounds, int priority = 0)
    {
        Ensure.ThrowIfNullOrWhiteSpace(id);
        Ensure.ThrowIfNullOrWhiteSpace(name);
        Ensure.Finite(bounds.Min, nameof(bounds));
        Ensure.Positive(bounds.Size, nameof(bounds));

        Id = id;
        Name = name;
        Bounds = bounds;
        Priority = priority;
    }

    public string Id { get; }
    public string Name { get; }
    public Rect2f Bounds { get; }
    public int Priority { get; }
    /// <summary>What the player is told to do here.</summary>
    public string Objective { get; init; } = "";
    /// <summary>A tip shown under the objective, for keyboard and for gamepad.</summary>
    public string Hint { get; init; } = "";
    public string GamepadHint { get; init; } = "";

    // Half-open bounds assign a shared edge to exactly one adjacent rectangle.
    public bool Contains(Vector2f point) => point.X >= Bounds.Min.X && point.X < Bounds.Max.X &&
        point.Y >= Bounds.Min.Y && point.Y < Bounds.Max.Y;

    /// <summary>Highest priority wins; equal priorities use ordinal ID, independent of file order.</summary>
    public static Zone? FindAt(ReadOnlySpan<Zone> zones, Vector2f point)
    {
        Ensure.Finite(point);
        Zone? result = null;
        foreach (var zone in zones)
        {
            if (zone.Contains(point) && (result is null || zone.Priority > result.Priority || (zone.Priority == result.Priority && string.CompareOrdinal(zone.Id, result.Id) < 0)))
            {
                result = zone;
            }
        }

        return result;
    }
}
