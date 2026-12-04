using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry.Primitives;

/// <summary>
/// An axis-aligned rectangle holding only Min and Max, independent of the shape hierarchy.
/// Zero-width/height rectangles (including default) are valid and edges are inclusive.
/// Infinite bounds are allowed (see <see cref="Unbounded"/>); centers and edge midpoints are then undefined.
/// Dimensions, anchors, containment, distance and transform queries use the shared rectangle extension members.
/// </summary>
public readonly partial record struct Rect2f : IRect2f, ISimilarityTransformable2D<Rect2f>
{
    /// <summary>The rectangle covering the whole plane, used for half-spaces and other unbounded geometry.</summary>
    public static Rect2f Unbounded { get; } = Builder.CreateUnbounded(new Vector2f(float.NegativeInfinity), new Vector2f(float.PositiveInfinity));

    /// <summary>Stores corners for deserialization. Use Builder.Create for validated finite bounds.</summary>
    [JsonConstructor]
    public Rect2f(Vector2f min, Vector2f max)
    {
        Min = min;
        Max = max;
    }

    /// <summary>The lower-left corner.</summary>
    public Vector2f Min { get; }

    /// <summary>The upper-right corner.</summary>
    public Vector2f Max { get; }

    /// <summary>The enclosing bounds after a similarity. Axis-preserving transforms retain the exact box.</summary>
    public Rect2f Transform(Similarity2D pose)
    {
        var bounds = Rect2<Vector2f, float>.From(this, allowUnbounded: true).Transform(pose);
        return new(bounds.Min, bounds.Max);
    }
}
