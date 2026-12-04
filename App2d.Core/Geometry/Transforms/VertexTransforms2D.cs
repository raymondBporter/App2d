using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Geometry.Transforms;

/// <summary>Transforms borrowed vertex buffers, including in-place and overlapping slices.</summary>
public static class VertexTransforms2D
{
    internal static Vector2f[] Transform(ReadOnlySpan<Vector2f> source, Similarity2D pose)
    {
        var result = new Vector2f[source.Length];
        for (var i = 0; i < source.Length; i++)
            result[i] = pose.TransformPoint(source[i]);
        return result;
    }

    public static void Transform(ReadOnlySpan<Vector2f> source, Span<Vector2f> destination, Matrix3x2 transform)
    {
        Ensure.ThrowIfTooShort(destination, source.Length);
        Ensure.Finite(transform);
        if (source.Overlaps(destination, out var offset) && offset > 0)
        {
            for (var i = source.Length - 1; i >= 0; i--) destination[i] = Vector2f.Transform(source[i], transform);
        }
        else
        {
            for (var i = 0; i < source.Length; i++) destination[i] = Vector2f.Transform(source[i], transform);
        }
    }
}
