using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Curves.Spans;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Mathematics.Curves;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Bounds;

/// <summary>
/// Exact analytical bounding rectangles and enclosing circles for parametric curves,
/// with sampled bounds for procedural offset curves.
/// </summary>
public static class CurveBounds2D
{
    public static Rect2f Calculate(ICurve2D curve)
    {
        Ensure.ThrowIfNull(curve);
        return curve.GetBoundingRect();
    }

    public static (Vector2f Center, float Radius) CalculateBoundingCircle(ICurve2D curve)
    {
        Ensure.ThrowIfNull(curve);
        return curve.GetBoundingCircle();
    }

    public static Rect2f QuadraticBezier(Vector2f start, Vector2f control, Vector2f end)
    {
        var p0 = start.ToVector2d();
        var p1 = control.ToVector2d();
        var p2 = end.ToVector2d();
        var (min, max) = QuadraticBounds(p0, p1, p2);
        return ShapeBounds2D.OutwardRoundedBox(min, max);
    }

    public static Rect2f CubicBezier(Vector2f start, Vector2f control1, Vector2f control2, Vector2f end)
    {
        var p0 = start.ToVector2d();
        var p1 = control1.ToVector2d();
        var p2 = control2.ToVector2d();
        var p3 = end.ToVector2d();
        var (min, max) = CubicBounds(p0, p1, p2, p3);
        return ShapeBounds2D.OutwardRoundedBox(min, max);
    }

    public static Rect2f Arc(Arc2D arc)
    {
        arc.Validate();
        var start = arc.Start.ToVector2d();
        var end = arc.End.ToVector2d();
        var min = Vector2d.Min(start, end);
        var max = Vector2d.Max(start, end);
        if (arc.Radius > 0f && arc.SweepAngleRadians != 0f)
        {
            var center = arc.Center.ToVector2d();
            var r = (double)arc.Radius;
            double s0 = arc.StartAngleRadians;
            double sweep = arc.SweepAngleRadians;
            if (SweepsThrough(s0, sweep, 0d)) Include(ref min, ref max, new(center.X + r, center.Y));
            if (SweepsThrough(s0, sweep, Math.PI * 0.5d)) Include(ref min, ref max, new(center.X, center.Y + r));
            if (SweepsThrough(s0, sweep, Math.PI)) Include(ref min, ref max, new(center.X - r, center.Y));
            if (SweepsThrough(s0, sweep, Math.PI * 1.5d)) Include(ref min, ref max, new(center.X, center.Y - r));
        }

        return ShapeBounds2D.OutwardRoundedBox(min, max);
    }

    public static (Vector2f Center, float Radius) ArcBoundingCircle(Arc2D arc)
    {
        var boxCircle = BoundingCircleFromBox(arc.GetBoundingRect());
        return arc.Radius <= boxCircle.Radius ? (arc.Center, arc.Radius) : boxCircle;
    }

    public static Rect2f PolynomialSpans(PolynomialSpans2D spans)
    {
        var controlCapacity = spans.MaximumDegree + 1;
        Span<Vector2d> controls = controlCapacity <= 16 ? stackalloc Vector2d[controlCapacity] : new Vector2d[controlCapacity];
        var min = new Vector2d(double.PositiveInfinity, double.PositiveInfinity);
        var max = new Vector2d(double.NegativeInfinity, double.NegativeInfinity);

        for (var i = 0; i < spans.Count; i++)
        {
            var range = spans.Get(i, controls);
            var count = range.ControlCount;
            (Vector2d spanMin, Vector2d spanMax) = count switch
            {
                2 => (Vector2d.Min(controls[0], controls[1]), Vector2d.Max(controls[0], controls[1])),
                3 => QuadraticBounds(controls[0], controls[1], controls[2]),
                4 => CubicBounds(controls[0], controls[1], controls[2], controls[3]),
                _ => ControlPolygonBounds(controls[..count])
            };
            min = Vector2d.Min(min, spanMin);
            max = Vector2d.Max(max, spanMax);
        }

        return ShapeBounds2D.OutwardRoundedBox(min, max);
    }

    public static Rect2f Sampled<TCurve>(TCurve curve, int samples = 128) where TCurve : ICurve2D
    {
        Ensure.Positive(samples);
        var first = curve.Evaluate(0f).ToVector2d();
        var min = first;
        var max = first;
        for (var i = 1; i <= samples; i++)
        {
            Include(ref min, ref max, curve.Evaluate(i / (float)samples).ToVector2d());
        }

        return ShapeBounds2D.OutwardRoundedBox(min, max);
    }

    public static (Vector2f Center, float Radius) BoundingCircleFromBox(Rect2f bounds)
    {
        if (!bounds.IsFinite)
        {
            return (Vector2f.Zero, float.PositiveInfinity);
        }

        var center = bounds.Center;
        var c = center.ToVector2d();
        var r2 = Math.Max(Vector2d.DistanceSquared(c, bounds.Min.ToVector2d()), Vector2d.DistanceSquared(c, bounds.Max.ToVector2d()));
        var radius = (float)Math.Sqrt(r2);
        if ((double)radius * radius < r2)
        {
            radius = MathF.BitIncrement(radius);
        }

        return (center, radius);
    }

    internal static (Vector2d Min, Vector2d Max) QuadraticBounds(Vector2d p0, Vector2d p1, Vector2d p2)
    {
        var (minX, maxX) = QuadraticAxis(p0.X, p1.X, p2.X);
        var (minY, maxY) = QuadraticAxis(p0.Y, p1.Y, p2.Y);
        return (new(minX, minY), new(maxX, maxY));
    }

    private static (double Min, double Max) QuadraticAxis(double p0, double p1, double p2)
    {
        var min = Math.Min(p0, p2);
        var max = Math.Max(p0, p2);
        var denom = p0 - 2d * p1 + p2;
        if (denom != 0d)
        {
            var t = (p0 - p1) / denom;
            if (t is > 0d and < 1d)
            {
                var value = BezierMath.Quadratic(p0, p1, p2, t);
                min = Math.Min(min, value);
                max = Math.Max(max, value);
            }
        }

        return (min, max);
    }

    private static (Vector2d Min, Vector2d Max) CubicBounds(Vector2d p0, Vector2d p1, Vector2d p2, Vector2d p3)
    {
        var (minX, maxX) = CubicAxis(p0.X, p1.X, p2.X, p3.X);
        var (minY, maxY) = CubicAxis(p0.Y, p1.Y, p2.Y, p3.Y);
        return (new(minX, minY), new(maxX, maxY));
    }

    private static (double Min, double Max) CubicAxis(double p0, double p1, double p2, double p3)
    {
        var min = Math.Min(p0, p3);
        var max = Math.Max(p0, p3);

        // B'(t) / 3 = a t^2 + 2 b t + c = 0
        var c = p1 - p0;
        var b = p2 - 2d * p1 + p0;
        var a = p3 - 3d * p2 + 3d * p1 - p0;

        if (Math.Abs(a) <= 1e-12 * Math.Max(Math.Abs(b), Math.Abs(c)))
        {
            if (b != 0d)
            {
                IncludeCubicAt(p0, p1, p2, p3, -c / (2d * b), ref min, ref max);
            }
            return (min, max);
        }

        var discriminant = b * b - a * c;
        if (discriminant >= 0d)
        {
            var root = Math.Sqrt(discriminant);
            IncludeCubicAt(p0, p1, p2, p3, (-b - root) / a, ref min, ref max);
            IncludeCubicAt(p0, p1, p2, p3, (-b + root) / a, ref min, ref max);
        }

        return (min, max);
    }

    private static void IncludeCubicAt(double p0, double p1, double p2, double p3, double t, ref double min, ref double max)
    {
        if (t is > 0d and < 1d)
        {
            var value = BezierMath.Cubic(p0, p1, p2, p3, t);
            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }
    }

    private static (Vector2d Min, Vector2d Max) ControlPolygonBounds(ReadOnlySpan<Vector2d> controls)
    {
        var min = controls[0];
        var max = controls[0];
        foreach (var point in controls[1..])
        {
            Include(ref min, ref max, point);
        }
        return (min, max);
    }

    private static bool SweepsThrough(double start, double sweep, double angle)
    {
        if (Math.Abs(sweep) >= Math.Tau) return true;
        var progress = sweep > 0d ? Angles.WrapPositive(angle - start) : Angles.WrapPositive(start - angle);
        return progress <= Math.Abs(sweep);
    }

    internal static void Include(ref Vector2d min, ref Vector2d max, Vector2d point)
    {
        min = Vector2d.Min(min, point);
        max = Vector2d.Max(max, point);
    }
}
