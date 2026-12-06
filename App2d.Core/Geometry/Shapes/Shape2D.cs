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
/// A closed hierarchy of filled 2D shapes in their own coordinate space. Shapes remain immutable while attached to a <see cref="SpatialObject2D"/>.
/// Use <see cref="ShapeBounds2D"/> for bounds, <see cref="ShapeDistance2D"/> for distances and <see cref="GeometryRaycast2D"/> for ray hits.
/// </summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Serialization.GeometryJsonConverterFactory))]
public closed record Shape2D : IGeometry2D, IGeometryValue2D, ITransformable2D<Shape2D>
{
    public abstract GeometryKind Kind { get; }

    public virtual void Validate() { }

    public Rect2f GetBoundingRect() => ShapeBounds2D.Calculate(this);

    public (Vector2f Center, float Radius) GetBoundingCircle() => ShapeBounds2D.CalculateBoundingCircle(this);

    public abstract Shape2D Transform(Similarity2D pose);
    IGeometryValue2D ITransformable2D<IGeometryValue2D>.Transform(Similarity2D pose) => Transform(pose);
    IGeometry2D ITransformable2D<IGeometry2D>.Transform(Similarity2D pose) => Transform(pose);

    /// <summary>The local-space area; infinite shapes report positive infinity.</summary>
    public abstract float Area { get; }

    /// <summary>The local-space supremum of |a - b| for points in this shape. Unbounded shapes report positive infinity.</summary>
    public virtual float Diameter => ShapeDiameter2D.Calculate(this);

    /// <inheritdoc/>
    public abstract bool ContainsPoint(Vector2f localPoint);

    public float Distance(Vector2f localPoint) => ShapeDistance2D.Distance(localPoint, this);

    public float SignedDistance(Vector2f localPoint) => ShapeDistance2D.SignedDistance(localPoint, this);

    public float Distance(Shape2D other) => ShapeDistance2D.Distance(this, other);

    public float SignedDistance(Shape2D other) => ShapeDistance2D.SignedDistance(this, other);
}
