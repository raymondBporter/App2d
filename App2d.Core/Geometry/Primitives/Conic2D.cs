using App2d.Core.Geometry.Transforms;
using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Primitives;

/// <summary>
/// A quadratic equation in coordinates relative to <see cref="Origin"/>.
/// Its curve consists of the points where the equation evaluates to zero.
/// </summary>
/// <remarks>The mixed term is <c>XY * x * y</c>.</remarks>
public readonly record struct Conic2D(
    Vector2f Origin, double XX, double XY, double YY, Vector2d Linear, double Constant) : ISimilarityTransformable2D<Conic2D>
{
    /// <summary>Changes coordinates so the equation has the same value at each transformed point.</summary>
    public Conic2D Transform(Similarity2D pose)
    {
        pose.Validate();
        var x = pose.XAxis.ToVector2d();
        var y = pose.YAxis.ToVector2d();
        var determinant = x.Cross(y);
        var u = new Vector2d(y.Y, -x.Y) / determinant;
        var v = new Vector2d(-y.X, x.X) / determinant;

        // Substitute the inverse map into the symmetric quadratic form and the linear term.
        var qu = new Vector2d(XX * u.X + XY * .5 * u.Y, XY * .5 * u.X + YY * u.Y);
        var qv = new Vector2d(XX * v.X + XY * .5 * v.Y, XY * .5 * v.X + YY * v.Y);
        return new(pose.TransformPoint(Origin), u.Dot(qu), 2 * u.Dot(qv), v.Dot(qv),
            new(Linear.Dot(u), Linear.Dot(v)), Constant);
    }

    /// <summary>
    /// The determinant of the quadratic part. Positive is elliptic, negative is hyperbolic,
    /// and zero is parabolic or degenerate. Degenerate curves can also have a nonzero determinant.
    /// </summary>
    public double QuadraticDeterminant => XX * YY - (XY / 2d) * (XY / 2d);

    /// <summary>Evaluates the equation in double precision at a point in the original coordinate space.</summary>
    public double Evaluate(Vector2f point)
    {
        var p = point.ToVector2d() - Origin.ToVector2d();
        return (XX * p.X + XY * p.Y + Linear.X) * p.X + (YY * p.Y + Linear.Y) * p.Y + Constant;
    }
}
