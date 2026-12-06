using App2d.Core.Geometry.Convex;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A finite convex shape. Its support mapping powers bounds, distances and contacts without sampling curves.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Serialization.GeometryJsonConverterFactory))]
public closed record ConvexShape2D : FiniteShape2D, IConvexSupport2D, ISimilarityTransformable2D<ConvexShape2D>
{
    public abstract override ConvexShape2D Transform(Similarity2D pose);

    /// <inheritdoc/>
    public abstract Vector2f GetSupportPoint(Vector2f localDirection);
}
