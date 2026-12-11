using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Distance;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Geometry.Primitives.Operations;

/// <summary>Operations shared by triangle values and validated triangle shapes, without boxing.</summary>
public static class TriangleMath2D
{
    extension(Triangle<Vector2f> triangle)
    {
        public Triangle<Vector2f> Transform(Similarity2D pose)
        {
            pose.Validate();
            return triangle.TransformedBy(pose.ToMatrix());
        }

        public Triangle<Vector2f> Scale(float amount, Vector2f centerOfScaling = default) =>
            triangle.Transform(Similarity2D.FromScale(amount, centerOfScaling));

        public Triangle<Vector2f> Rotate(float angleRadians, Vector2f centerOfRotation = default) =>
            triangle.Transform(Similarity2D.FromRotation(angleRadians, centerOfRotation));

        public Triangle<Vector2f> Translate(Vector2f offset) => triangle.Transform(Similarity2D.FromTranslation(offset));

        public Rect2f GetBoundingRect() => Rect2f.FromPoints(triangle.A, triangle.B, triangle.C);

        public (Vector2f Center, float Radius) GetBoundingCircle() =>
            ShapeBounds2D.BoundingCircleFromPoints([triangle.A, triangle.B, triangle.C]);

        public float SignedDistance(Vector2f point) =>
            Distance2D.SignedDistanceToConvexPolygon(point, [triangle.A, triangle.B, triangle.C]);

        public float Distance(Vector2f point) => Math.Max(0f, triangle.SignedDistance(point));
    }

    public static double SignedAreaTwice<TTriangle>(this TTriangle triangle)
        where TTriangle : ITriangle<TTriangle, Vector2f> =>
        new Vector2d(triangle.A).Orientation(new(triangle.B), new(triangle.C));

    public static double GetArea<TTriangle>(this TTriangle triangle)
        where TTriangle : ITriangle<TTriangle, Vector2f> => Math.Abs(triangle.SignedAreaTwice()) * .5d;

    public static bool Contains<TTriangle>(this TTriangle triangle, Vector2f point, double edgeTolerance = 0)
        where TTriangle : ITriangle<TTriangle, Vector2f>
        => Contains(triangle, point, edgeTolerance, Math.Sign(triangle.SignedAreaTwice()));

    // Callers with a known winding can reuse the same edge tests.
    internal static bool Contains<TTriangle>(TTriangle triangle, Vector2f point, double edgeTolerance, int winding)
        where TTriangle : ITriangle<TTriangle, Vector2f>
    {
        Ensure.Finite(point);
        Ensure.NonNegative(edgeTolerance);
        var a = new Vector2d(triangle.A);
        var b = new Vector2d(triangle.B);
        var c = new Vector2d(triangle.C);
        var p = new Vector2d(point);
        return winding != 0 && winding * a.Orientation(b, p) >= -edgeTolerance &&
            winding * b.Orientation(c, p) >= -edgeTolerance && winding * c.Orientation(a, p) >= -edgeTolerance;
    }

    /// <summary>
    /// Weights of <paramref name="a"/>, <paramref name="b"/> and <paramref name="c"/> that rebuild <paramref name="point"/>; they sum to 1 and
    /// interpolate any per-corner value. Points outside the triangle get a negative weight. A degenerate triangle gives non-finite weights.
    /// </summary>
    public static Vector3f Barycentric(Vector2f a, Vector2f b, Vector2f c, Vector2f point)
    {
        var origin = a.ToVector2d();
        var ab = b.ToVector2d() - origin;
        var ac = c.ToVector2d() - origin;
        var determinant = ab.Cross(ac);
        var d = point.ToVector2d() - origin;
        var u = d.Cross(ac) / determinant;
        var v = ab.Cross(d) / determinant;
        return new((float)(1 - u - v), (float)u, (float)v);
    }

    public static TTriangle Reversed<TTriangle>(this TTriangle triangle)
        where TTriangle : ITriangle<TTriangle, Vector2f> => TTriangle.Create(triangle.A, triangle.C, triangle.B);

    public static TTriangle TransformedBy<TTriangle>(this TTriangle triangle, Matrix3x2 transform)
        where TTriangle : ITriangle<TTriangle, Vector2f> => TTriangle.Create(
        Vector2f.Transform(triangle.A, transform), Vector2f.Transform(triangle.B, transform), Vector2f.Transform(triangle.C, transform));

    public static void WriteVertices<TTriangle>(this TTriangle triangle, Span<Vector2f> vertices)
        where TTriangle : ITriangle<TTriangle, Vector2f>
    {
        Ensure.ThrowIfTooShort(vertices, 3);
        vertices[0] = triangle.A;
        vertices[1] = triangle.B;
        vertices[2] = triangle.C;
    }
}
