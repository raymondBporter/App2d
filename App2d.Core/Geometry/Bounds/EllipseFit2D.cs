using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Validation;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace App2d.Core.Geometry.Bounds;

/// <summary>
/// An enclosing ellipse in double precision. Axis points along the major radius (Radii.X).
/// A zero minor radius represents the limiting segment or point.
/// </summary>
public readonly partial record struct EllipseFit2D(Vector2d Center, Vector2d Radii, Vector2d Axis, double LowerAreaEstimate)
{
    private const double Tolerance = 2e-12;

    public double Area => Math.PI * Radii.X * Radii.Y;

    /// <summary>Estimated fractional area excess over the covariance lower bound, before float conversion.</summary>
    public double RelativeGap => Area <= LowerAreaEstimate ? 0 : Area / LowerAreaEstimate - 1;

    /// <summary>
    /// Fits a minimum-area ellipse to unordered finite points. Each update solves at most six
    /// points, retaining only the three to five contacts needed for the next scan.
    /// </summary>
    public static EllipseFit2D MinimumArea(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        var frame = Frame.Create(points);
        if (frame.Det == 0) return frame.Segment;

        Span<Vector2d> active = stackalloc Vector2d[6];
        active[0] = default;
        active[1] = Vector2d.UnitX;
        active[2] = Vector2d.UnitY;
        var count = 3;
        var fit = Covariance.Triangle(active[0], active[1], active[2]);
        for (var iteration = 0; iteration < 256; iteration++)
        {
            diagnostics?.Scan(points.Length);
            var limit = (2 + Tolerance) * fit.Det;
            var max = limit;
            foreach (var point in points)
            {
                var p = frame.Local(point);
                var distance = fit.Quadratic(p);
                if (distance <= max) continue;
                max = distance;
                active[count] = p;
            }

            if (max <= limit)
                return frame.Enclose(fit, points);

            if (diagnostics != null) diagnostics.Iterations++;
            fit = Update(active, ref count, diagnostics);
        }
        throw new ArithmeticException("The enclosing ellipse support did not converge.");
    }

    /// <summary>
    /// Scales the weighted covariance to enclose every point, including those with zero weight.
    /// Omit weights for uniform weighting. Weights must be finite, nonnegative and have positive sum.
    /// For full-dimensional data the positive weights must span the plane.
    /// </summary>
    public static EllipseFit2D FromCovariance(ReadOnlySpan<Vector2f> points, ReadOnlySpan<double> weights = default,
        EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        var scale = 1d;
        if (!weights.IsEmpty)
        {
            Ensure.SameCount(weights.Length, points.Length, paramName: nameof(weights));
            scale = 0;
            foreach (var weight in weights)
                scale = Math.Max(scale, Ensure.NonNegative(weight, nameof(weights)));
            Ensure.Positive(scale, nameof(weights));
        }
        // Select the coordinate frame from the weighted support. This also catches
        // rank-one data before rounding a covariance determinant can make it positive.
        var frame = Frame.Create(points, weights);
        if (frame.Det == 0)
        {
            if (!weights.IsEmpty) frame = Frame.Create(points);
            Ensure.ThrowIf(frame.Det != 0, "The positive weights must span the plane.", nameof(weights));
            return frame.Segment;
        }

        var fit = Moments(frame, points, weights, scale);
        diagnostics?.Scan(points.Length);
        diagnostics?.Scan(points.Length);
        Ensure.ThrowIf(!(fit.Det > 0), "The weighted covariance must be positive definite.", nameof(weights));
        return frame.Enclose(fit, points);
    }

    private static Covariance Moments(Frame frame, ReadOnlySpan<Vector2f> points, ReadOnlySpan<double> weights, double scale)
    {
        var sum = 0d;
        var center = Vector2d.Zero;
        for (var i = 0; i < points.Length; i++)
        {
            var w = weights.IsEmpty ? 1 : weights[i] / scale;
            if (w == 0) continue;
            sum += w;
            center += w * frame.Local(points[i]);
        }
        center /= sum;
        var xx = 0d;
        var xy = 0d;
        var yy = 0d;
        for (var i = 0; i < points.Length; i++)
        {
            var w = weights.IsEmpty ? 1 : weights[i] / scale;
            if (w == 0) continue;
            var d = frame.Local(points[i]) - center;
            xx += w * d.X * d.X;
            xy += w * d.X * d.Y;
            yy += w * d.Y * d.Y;
        }
        return new(center, xx / sum, xy / sum, yy / sum);
    }

    /// <summary>
    /// Converts to an Ellipse2D, checking the original points in the stored float frame.
    /// Supply a positive radius floor for a segment or point.
    /// </summary>
    public Ellipse2D ToEllipse(ReadOnlySpan<Vector2f> points, float minimumRadius = 0)
    {
        Ensure.ThrowIfTooShort(points, 1);
        Ensure.NonNegative(minimumRadius);
        var frame = new OrientedFrame2D(Center.ToVector2f(), Axis.ToVector2f().Normalized());
        var radii = Radii.ToVector2f().Max(new Vector2f(minimumRadius));
        Ensure.Positive(radii, nameof(minimumRadius));
        foreach (var point in points)
        {
            var local = frame.ToFrame(point);
            var squared = (local / radii).LengthSquared();
            if (squared <= 1) continue;
            var factor = (local.ToVector2d() / radii.ToVector2d()).Length();
            radii = (radii.ToVector2d() * Math.Max(1, factor)).ToVector2f();
            Ensure.Positive(radii, nameof(points));
            while ((local / radii).LengthSquared() > 1)
            {
                radii = new(MathF.BitIncrement(radii.X), MathF.BitIncrement(radii.Y));
                Ensure.Positive(radii, nameof(points));
            }
        }
        return new Ellipse2D(radii, frame.Center, frame.Axis).Validated();
    }

    // A new optimum must use the violator. Search the remaining (at most five) old
    // contacts for a basis whose weighted covariance both encloses and proves optimality.
    private static Covariance Update(Span<Vector2d> active, ref int count, EllipseFitDiagnostics2D? diagnostics)
    {
        Span<Vector2d> basis = stackalloc Vector2d[5];
        for (var size = 3; size <= Math.Min(5, count + 1); size++)
        {
            for (var mask = 3; mask < (1 << count); mask++)
            {
                if (BitOperations.PopCount((uint)mask) != size - 1) continue;
                var n = 0;
                for (var i = 0; i < count; i++)
                    if ((mask & (1 << i)) != 0) basis[n++] = active[i];
                basis[n] = active[count];

                var fit = Construct(basis[..size], diagnostics);
                if (!(fit.Det > 0)) continue;
                var iPoint = 0;
                while (iPoint <= count && fit.Quadratic(active[iPoint]) <= (2 + Tolerance) * fit.Det) iPoint++;
                if (diagnostics != null) diagnostics.PointEvaluations += Math.Min(count + 1, iPoint + 1);
                if (iPoint <= count) continue;
                basis[..size].CopyTo(active);
                count = size;
                return fit;
            }
        }
        throw new ArithmeticException("Could not resolve the enclosing ellipse contacts.");
    }

    private static Covariance Construct(ReadOnlySpan<Vector2d> p, EllipseFitDiagnostics2D? diagnostics)
    {
        if (diagnostics != null) diagnostics.Candidates++;
        if (p.Length == 3) return Covariance.Triangle(p[0], p[1], p[2]);
        // Find the crossing pair of diagonals without sorting the quadrilateral.
        for (var i = 1; i <= 3; i++)
        {
            var a = p[0];
            var b = p[i];
            var c = p[1 + i % 3];
            var d = p[1 + (i + 1) % 3];
            var u = a - b;
            var v = c - d;
            var det = u.Cross(v);
            if (det == 0) continue;
            var r = (d - b).Cross(v) / det;
            var s = (d - b).Cross(u) / det;
            if (!(r > 0 && r < 1 && s > 0 && s < 1)) continue;

            // Divide each diagonal by the geometric mean of its two half-lengths.
            // The conic is x² + 2txy + y² + 2lx x + 2ly y = 1.
            var hx = Math.Sqrt(r * (1 - r));
            var hy = Math.Sqrt(s * (1 - s));
            var lx = (r - 0.5) / hx;
            var ly = (s - 0.5) / hy;
            var x = 0d;
            var y = 0d;
            double t;
            if (p.Length == 4)
            {
                if (diagnostics != null) diagnostics.CubicSolves++;
                t = StationaryRoot(lx, ly);
            }
            else
            {
                var offset = p[4] - b - r * u;
                x = offset.Cross(v) / (det * hx);
                y = u.Cross(offset) / (det * hy);
                t = (1 - x * (x + 2 * lx) - y * (y + 2 * ly)) / (2 * x * y);
                if (!(Math.Abs(t) < 1)) return default;
            }

            // Center = -Q^-1 l. At optimality the covariance is half the shape
            // matrix. Recover the contact weights from its first and second moments.
            var inv = 1 / (1 - t * t);
            var cx = (t * ly - lx) * inv;
            var cy = (t * lx - ly) * inv;
            var variance = (1 - lx * cx - ly * cy) * inv / 2;
            // Only the fifth contact contributes to E[xy]. On the first four,
            // x² + 2lx x is the indicator for membership of the x diagonal.
            var we = p.Length == 5 ? (cx * cy - t * variance) / (x * y) : 0;
            var wx = variance + cx * (cx + 2 * lx) - we * x * (x + 2 * lx);
            var wy = 1 - we - wx;
            var wa = (cx - we * x) * hx + r * wx;
            var wc = (cy - we * y) * hy + s * wy;
            var wb = wx - wa;
            var wd = wy - wc;
            if (wa < -Tolerance || wb < -Tolerance || wc < -Tolerance || wd < -Tolerance || we < -Tolerance)
                return default;

            // Recompute in the common frame so the lower estimate depends only on
            // nonnegative weights, independently of the conic construction.
            ReadOnlySpan<Vector2d> contacts = [a, b, c, d, p.Length == 5 ? p[4] : default];
            ReadOnlySpan<double> weights = [wa, wb, wc, wd, we];
            return Covariance.Weighted(contacts, weights);
        }
        return default;
    }

    private static double StationaryRoot(double lx, double ly)
    {
        // f(t) = -t³ - 4pt² + (1 + 3s)t - 2p, p = lx ly, s = lx² + ly².
        // Since s >= 2|p|, the only interior root is between 0 and sign(p)/2.
        // On that interval Newton from zero converges monotonically.
        var p = lx * ly;
        var k = 1 + 3 * (lx * lx + ly * ly);
        var t = 0d;
        for (var i = 0; i < 12; i++)
        {
            var f = t * (k - t * (4 * p + t)) - 2 * p;
            var step = f / (k - t * (8 * p + 3 * t));
            t -= step;
            if (Math.Abs(step) <= 2e-16) break;
        }
        return t;
    }

    private readonly record struct Covariance(Vector2d Center, double XX, double XY, double YY)
    {
        public double Det { get; } = XX * YY - XY * XY;

        // Squared Mahalanobis distance times Det, saving a division per point.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Quadratic(Vector2d p)
        {
            var d = p - Center;
            return YY * d.X * d.X - 2 * XY * d.X * d.Y + XX * d.Y * d.Y;
        }

        // The Steiner circumellipse is twice the equal-weight population covariance.
        public static Covariance Triangle(Vector2d a, Vector2d b, Vector2d c)
        {
            var center = (a + b + c) / 3;
            a -= center;
            b -= center;
            c -= center;
            return new(center, (a.X * a.X + b.X * b.X + c.X * c.X) / 3,
                (a.X * a.Y + b.X * b.Y + c.X * c.Y) / 3, (a.Y * a.Y + b.Y * b.Y + c.Y * c.Y) / 3);
        }

        public static Covariance Weighted(ReadOnlySpan<Vector2d> points, ReadOnlySpan<double> weights)
        {
            var center = Vector2d.Zero;
            var sum = 0d;
            for (var i = 0; i < points.Length; i++)
            {
                var w = Math.Max(0, weights[i]);
                center += w * points[i];
                sum += w;
            }
            center /= sum;
            var xx = 0d;
            var xy = 0d;
            var yy = 0d;
            for (var i = 0; i < points.Length; i++)
            {
                var w = Math.Max(0, weights[i]);
                var d = points[i] - center;
                xx += w * d.X * d.X;
                xy += w * d.X * d.Y;
                yy += w * d.Y * d.Y;
            }
            return new(center, xx / sum, xy / sum, yy / sum);
        }
    }

    // Map a wide triangle to (0,0), (1,0), (0,1) before computing any moments.
    private readonly record struct Frame(Vector2d Origin, Vector2d U, Vector2d V)
    {
        public double Det { get; } = U.Cross(V);
        public double InverseDet { get; } = 1 / U.Cross(V);
        public EllipseFit2D Segment => new(Origin + U / 2, new(U.Length() / 2, 0),
            U == default ? Vector2d.UnitX : U.Normalized(), 0);

        public static Frame Create(ReadOnlySpan<Vector2f> points, ReadOnlySpan<double> weights = default) =>
            Create(points, out _, out _, out _, weights);

        public static Frame Create(ReadOnlySpan<Vector2f> points, out int a, out int b, out int c,
            ReadOnlySpan<double> weights = default)
        {
            Ensure.ThrowIfTooShort(points, 1);
            var first = 0;
            if (!weights.IsEmpty)
                while (weights[first] == 0) first++;
            var left = first;
            var right = left;
            var bottom = left;
            var top = left;
            for (var i = 0; i < points.Length; i++)
            {
                var point = points[i];
                Ensure.Finite(point, nameof(points));
                if (!weights.IsEmpty && weights[i] == 0) continue;
                if (point.X < points[left].X) left = i;
                if (point.X > points[right].X) right = i;
                if (point.Y < points[bottom].Y) bottom = i;
                if (point.Y > points[top].Y) top = i;
            }
            var horizontal = (double)points[right].X - points[left].X >= (double)points[top].Y - points[bottom].Y;
            a = horizontal ? left : bottom;
            b = horizontal ? right : top;
            c = a;
            var origin = points[a].ToVector2d();
            var u = points[b].ToVector2d() - origin;
            var v = Vector2d.Zero;
            var largest = 0d;
            for (var i = 0; i < points.Length; i++)
            {
                if (!weights.IsEmpty && weights[i] == 0) continue;
                var offset = points[i].ToVector2d() - origin;
                var area = Math.Abs(u.Cross(offset));
                if (area <= largest) continue;
                c = i;
                v = offset;
                largest = area;
            }
            return new(origin, u, v);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2d Local(Vector2f point)
        {
            var d = point.ToVector2d() - Origin;
            return new(d.Cross(V) * InverseDet, U.Cross(d) * InverseDet);
        }

        public EllipseFit2D Enclose(Covariance fit, ReadOnlySpan<Vector2f> points, bool isDual = true)
        {
            var center = Origin + U * fit.Center.X + V * fit.Center.Y;
            // Transform C back as [U V] C [U V]^T. Get the small eigenvalue
            // from the determinant to avoid subtracting nearly equal numbers.
            var a = U * fit.XX + V * fit.XY;
            var b = U * fit.XY + V * fit.YY;
            var xx = a.X * U.X + b.X * V.X;
            var xy = a.X * U.Y + b.X * V.Y;
            var yy = a.Y * U.Y + b.Y * V.Y;
            var diff = xx - yy;
            var delta = Math.Sqrt(diff * diff + 4 * xy * xy);
            var axis = xy == 0 ? (xx >= yy ? Vector2d.UnitX : Vector2d.UnitY)
                : (diff >= 0 ? new Vector2d(delta + diff, 2 * xy) : new Vector2d(2 * xy, delta - diff)).Normalized();
            var major = Math.Sqrt((xx + yy + delta) / 2);
            var rootDet = Math.Abs(Det) * Math.Sqrt(fit.Det);
            var minor = rootDet / major;
            var inverseMajor = 1 / major;
            var inverseMinor = 1 / minor;
            var m = isDual ? 2d : 0d;
            foreach (var point in points)
            {
                var d = point.ToVector2d() - center;
                var x = d.Dot(axis) * inverseMajor;
                var y = axis.Cross(d) * inverseMinor;
                m = Math.Max(m, x * x + y * y);
            }
            // Round the common scale outward to allow for the final products.
            var radii = Math.BitIncrement(Math.Sqrt(m)) * new Vector2d(major, minor);
            if (!radii.IsFinite()) throw new ArithmeticException("The ellipse radii are not representable.");
            // A primal trial matrix carries no dual weights. Use the seed triangle
            // for its lower estimate until the caller requests an independent certificate.
            var lower = isDual ? rootDet : Math.Abs(Det) / Math.Sqrt(27);
            return new(center, radii, axis, 2 * Math.PI * lower);
        }
    }
}
