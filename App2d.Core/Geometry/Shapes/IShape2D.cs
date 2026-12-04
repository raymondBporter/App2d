using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Distance;
using App2d.Core.Geometry.Intersection.Raycast;
using App2d.Core.Geometry.Measurements;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Spatial;

namespace App2d.Core.Geometry.Shapes;

/// <summary>
/// A filled shape in its own coordinate space. Shapes must remain immutable while attached to a <see cref="SpatialObject2D"/>.
/// Use <see cref="ShapeBounds2D"/> for bounds, <see cref="ShapeDistance2D"/> for distances and <see cref="GeometryRaycast2D"/> for ray hits.
/// </summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Serialization.GeometryJsonConverterFactory))]
public interface IShape2D : IGeometry2D, IGeometryValue2D
{
    new IShape2D Transform(Similarity2D pose);
    IGeometryValue2D ISimilarityTransformable2D<IGeometryValue2D>.Transform(Similarity2D pose) => Transform(pose);
    IGeometry2D ISimilarityTransformable2D<IGeometry2D>.Transform(Similarity2D pose) => Transform(pose);

    /// <summary>The local-space area; infinite shapes report positive infinity.</summary>
    float Area { get; }

    /// <summary>The local-space supremum of |a - b| for points in this shape. Unbounded shapes report positive infinity.</summary>
    float Diameter => ShapeDiameter2D.Calculate(this);
}
