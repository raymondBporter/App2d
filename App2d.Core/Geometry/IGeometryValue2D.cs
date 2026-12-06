using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Serialization;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Validation;
using System.Text.Json.Serialization;

namespace App2d.Core.Geometry;

/// <summary>A shape or curve value stored directly in an authored geometry field.</summary>
[JsonConverter(typeof(GeometryJsonConverterFactory))]
public interface IGeometryValue2D : IValidatable, ITransformable2D<IGeometryValue2D>
{
    /// <summary>The stable kind ID used by editors and polymorphic JSON.</summary>
    GeometryKind Kind { get; }

    /// <summary>Checks this value. Implementations supply their own invariant rules.</summary>
    void IValidatable.Validate() => Validate();

    new void Validate() { }

    /// <summary>The axis-aligned bounding rectangle in local space; unbounded sides use ±infinity.</summary>
    Rect2f GetBoundingRect();

    /// <summary>An enclosing circle in local space; unbounded geometry reports an infinite radius.</summary>
    (Vector2f Center, float Radius) GetBoundingCircle();

    /// <summary>Unsigned Euclidean distance from a local-space point to this geometry; zero when inside or on the boundary.</summary>
    float Distance(Vector2f point);
}
