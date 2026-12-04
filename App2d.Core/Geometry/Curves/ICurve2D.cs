using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Curves;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Curves;

/// <summary>
/// A zero-thickness, one-dimensional path in 2D space, evaluated over normalized progress [0, 1].
/// Stroke width, caps, and joins belong to rendering; geometry queries describe the path itself.
/// </summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Serialization.GeometryJsonConverterFactory))]
public interface ICurve2D : IGeometryValue2D, IDifferentiableCurve<Vector2f, float>
{
    new ICurve2D Transform(Similarity2D pose);
    IGeometryValue2D ISimilarityTransformable2D<IGeometryValue2D>.Transform(Similarity2D pose) => Transform(pose);

    /// <summary>Returns the nonnegative distance from a point to the finite curve, including its endpoints.</summary>
    float Distance(Vector2f point);
}
