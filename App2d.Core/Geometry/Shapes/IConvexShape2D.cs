using App2d.Core.Geometry.Convex;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Shapes;

/// <summary>A finite convex shape. Its support mapping powers bounds, distances and contacts without sampling curves.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(Serialization.GeometryJsonConverterFactory))]
public interface IConvexShape2D : IShape2D, IConvexSupport2D
{
    new IConvexShape2D Transform(Similarity2D pose);
    IShape2D IShape2D.Transform(Similarity2D pose) => Transform(pose);
}
