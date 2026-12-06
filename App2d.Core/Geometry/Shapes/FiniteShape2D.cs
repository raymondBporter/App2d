using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A bounded filled shape with finite area, bounds, diameter and mass properties.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Serialization.GeometryJsonConverterFactory))]
public closed record FiniteShape2D : Shape2D, ISimilarityTransformable2D<FiniteShape2D>
{
    public abstract override FiniteShape2D Transform(Similarity2D pose);
}
