using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Transforms;

/// <summary>Uniform scaling about a fixed point and translation, for concrete and polymorphic geometry.</summary>
public static class GeometryTransforms2D
{
    public static T Scale<T>(this T geometry, float amount, Vector2f centerOfScaling = default)
        where T : ISimilarityTransformable2D<T> => geometry.Transform(Similarity2D.FromScale(amount, centerOfScaling));

    public static T Translate<T>(this T geometry, Vector2f offset)
        where T : ISimilarityTransformable2D<T> => geometry.Transform(Similarity2D.FromTranslation(offset));

    public static IShape2D Scale(this IShape2D geometry, float amount, Vector2f centerOfScaling = default) =>
        geometry.Transform(Similarity2D.FromScale(amount, centerOfScaling));

    public static IShape2D Translate(this IShape2D geometry, Vector2f offset) =>
        geometry.Transform(Similarity2D.FromTranslation(offset));

    public static IConvexShape2D Scale(this IConvexShape2D geometry, float amount, Vector2f centerOfScaling = default) =>
        geometry.Transform(Similarity2D.FromScale(amount, centerOfScaling));

    public static IConvexShape2D Translate(this IConvexShape2D geometry, Vector2f offset) =>
        geometry.Transform(Similarity2D.FromTranslation(offset));

    public static ICurve2D Scale(this ICurve2D geometry, float amount, Vector2f centerOfScaling = default) =>
        geometry.Transform(Similarity2D.FromScale(amount, centerOfScaling));

    public static ICurve2D Translate(this ICurve2D geometry, Vector2f offset) =>
        geometry.Transform(Similarity2D.FromTranslation(offset));
}
