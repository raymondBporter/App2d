using App2d.Core.Geometry.Curves;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Transforms;

/// <summary>Uniform scaling, counter-clockwise rotation, and translation for concrete and polymorphic 2D geometry.</summary>
public static class GeometryTransforms2D
{
    public static T Scale<T>(this T geometry, float amount, Vector2f centerOfScaling = default)
        where T : ITransformable2D<T> => geometry.Transform(Similarity2D.FromScale(amount, centerOfScaling));

    public static T Rotate<T>(this T geometry, float angleRadians, Vector2f centerOfRotation = default)
        where T : ITransformable2D<T> => geometry.Transform(Similarity2D.FromRotation(angleRadians, centerOfRotation));

    public static T Translate<T>(this T geometry, Vector2f offset)
        where T : ITransformable2D<T> => geometry.Transform(Similarity2D.FromTranslation(offset));

    public static ICurve2D Scale(this ICurve2D geometry, float amount, Vector2f centerOfScaling = default) =>
        geometry.Transform(Similarity2D.FromScale(amount, centerOfScaling));

    public static ICurve2D Rotate(this ICurve2D geometry, float angleRadians, Vector2f centerOfRotation = default) =>
        geometry.Transform(Similarity2D.FromRotation(angleRadians, centerOfRotation));

    public static ICurve2D Translate(this ICurve2D geometry, Vector2f offset) =>
        geometry.Transform(Similarity2D.FromTranslation(offset));
}
