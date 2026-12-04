using App2d.Core.Geometry.Transforms;

namespace App2d.Core.Geometry.Primitives;

/// <summary>
/// Geometry in its own coordinate space, including unbounded lines and rays.
/// </summary>
public interface IGeometry2D : ISimilarityTransformable2D<IGeometry2D>
{
    /// <summary>Tests whether a point lies in or on this geometry.</summary>
    /// <param name="point">A point in the geometry's own coordinate space.</param>
    /// <returns>True when the point is inside or on the boundary.</returns>
    bool ContainsPoint(Vector2f point);
}
