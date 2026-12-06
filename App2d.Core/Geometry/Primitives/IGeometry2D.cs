using App2d.Core.Geometry.Transforms;

namespace App2d.Core.Geometry.Primitives;

/// <summary>
/// Geometry in its own coordinate space, including unbounded lines and rays.
/// </summary>
public interface IGeometry2D : ITransformable2D<IGeometry2D>
{
    /// <summary>Tests whether a point lies in or on this geometry.</summary>
    /// <param name="point">A point in the geometry's own coordinate space.</param>
    /// <returns>True when the point is inside or on the boundary.</returns>
    bool ContainsPoint(Vector2f point);

    /// <summary>The axis-aligned bounding rectangle in local space; unbounded sides use ±infinity.</summary>
    Rect2f GetBoundingRect();

    /// <summary>An enclosing circle in local space; unbounded geometry reports an infinite radius.</summary>
    (Vector2f Center, float Radius) GetBoundingCircle();

    /// <summary>Unsigned Euclidean distance from a local-space point to this geometry; zero when inside or on the boundary.</summary>
    float Distance(Vector2f point);
}
