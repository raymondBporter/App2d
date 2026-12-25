using App2d.Core.Validation;
using System.Numerics;

namespace App2d.Core.Geometry.Bounds;

/// <summary>
/// Independent bounds on the optimal area. RadiusScale is an outward multiplier
/// for both fitted radii, interpreting Axis as a direction of unit length.
/// </summary>
public sealed class EllipseFitCertificate2D
{
    public double LowerArea { get; }
    public double UpperArea { get; }
    public double RadiusScale { get; }
    public double RelativeGap => UpperArea == 0 ? 0 : Up(Up(UpperArea / LowerArea) - 1);
    /// <summary>Nonnegative witness weights in input order. Normalize by their sum.</summary>
    public ReadOnlyMemory<double> Weights { get; }

    private EllipseFitCertificate2D(double lower, double upper, double scale, double[] weights)
    {
        LowerArea = lower;
        UpperArea = upper;
        RadiusScale = scale;
        Weights = weights;
    }

    /// <summary>
    /// Checks an ellipse without changing it or calling an ellipse solver. Optional
    /// weights select a lower-bound witness. Otherwise infer one from the fitted moments.
    /// </summary>
    public static EllipseFitCertificate2D Verify(ReadOnlySpan<Vector2f> points, EllipseFit2D fit,
        ReadOnlySpan<double> weights = default)
    {
        Ensure.ThrowIfTooShort(points, 1);
        foreach (var p in points) Ensure.Finite(p, nameof(points));
        Ensure.Finite(fit.Center);
        Ensure.Finite(fit.Axis);
        Ensure.Finite(fit.Radii);
        var witness = new double[points.Length];
        if (!weights.IsEmpty)
        {
            Ensure.SameCount(weights.Length, points.Length, paramName: nameof(weights));
            var max = 0d;
            foreach (var w in weights) max = Math.Max(max, Ensure.NonNegative(w, nameof(weights)));
            Ensure.Positive(max, nameof(weights));
            for (var i = 0; i < weights.Length; i++) witness[i] = weights[i] / max;
        }

        if (fit.Radii.Y == 0)
        {
            // Uniform weights give zero determinant iff all input points are collinear.
            Array.Fill(witness, 1);
            Ensure.ThrowIf(!Determinant(points, witness, out _).IsZero, "Points span the plane.", nameof(fit));
            return new(0, 0, 1, witness);
        }
        Ensure.Positive(fit.Radii.X);
        Ensure.Positive(fit.Radii.Y);
        if (weights.IsEmpty) InferWitness(points, fit, witness);
        var lower = Lower(points, witness);
        if (lower == 0 && weights.IsEmpty)
        {
            Array.Fill(witness, 1);
            lower = Lower(points, witness);
        }

        // Bound every operation outward, including subtraction of the stored center
        // and normalization of the stored axis. This check is outside solver timings.
        var axis = fit.Axis;
        var norm = Down(Down(axis.X * axis.X) + Down(axis.Y * axis.Y));
        Ensure.Positive(norm, nameof(fit));
        var scaleSquared = 1d;
        foreach (var p in points)
        {
            var d = p.ToVector2d() - fit.Center;
            var x = Up(AbsDotUpper(d, axis) / fit.Radii.X);
            var y = Up(AbsDotUpper(d, axis.PerpCcw) / fit.Radii.Y);
            var q = Up(Up(Up(x * x) + Up(y * y)) / norm);
            scaleSquared = Math.Max(scaleSquared, q);
        }
        var scale = scaleSquared == 1 ? 1 : Up(Math.Sqrt(scaleSquared));
        var upper = Up(Up(Up(Math.PI) * fit.Radii.X) * fit.Radii.Y);
        upper = Up(Up(upper * scale) * scale);
        if (!double.IsFinite(upper) || lower > upper)
            throw new ArithmeticException("The ellipse bounds could not be represented.");
        return new(lower, upper, scale, witness);
    }

    private static double Up(double value) => Math.BitIncrement(value);
    private static double Down(double value) => Math.BitDecrement(value);

    private static double AbsDotUpper(Vector2d d, Vector2d axis)
    {
        var high = Up(Up((axis.X >= 0 ? Up(d.X) : Down(d.X)) * axis.X)
            + Up((axis.Y >= 0 ? Up(d.Y) : Down(d.Y)) * axis.Y));
        var low = Down(Down((axis.X >= 0 ? Down(d.X) : Up(d.X)) * axis.X)
            + Down((axis.Y >= 0 ? Down(d.Y) : Up(d.Y)) * axis.Y));
        return Math.Max(high, -low);
    }

    // Each float is an integer times 2^-149. Evaluate the centered moment
    // determinant exactly before taking an outward-rounded square root.
    private static BigInteger Units(float value)
    {
        var bits = BitConverter.SingleToInt32Bits(value);
        var exponent = (bits >> 23) & 255;
        var mantissa = (bits & 0x7fffff) | (exponent == 0 ? 0 : 0x800000);
        return new BigInteger(bits < 0 ? -mantissa : mantissa) << Math.Max(0, exponent - 1);
    }

    private static BigInteger Determinant(ReadOnlySpan<Vector2f> points, Span<double> weights, out BigInteger sum)
    {
        BigInteger x = 0, y = 0, xx = 0, xy = 0, yy = 0;
        sum = 0;
        var max = 0d;
        foreach (var weight in weights) max = Math.Max(max, weight);
        if (!(max > 0)) return 0;
        for (var i = 0; i < points.Length; i++)
        {
            // Quantization selects a nearby rational witness. Its exact weights
            // are returned to the caller so the certificate can be replayed.
            var w = (long)Math.Round(weights[i] / max * (1L << 52));
            weights[i] = w;
            if (w == 0) continue;
            var px = Units(points[i].X);
            var py = Units(points[i].Y);
            sum += w;
            x += w * px;
            y += w * py;
            xx += w * px * px;
            xy += w * px * py;
            yy += w * py * py;
        }
        var cross = sum * xy - x * y;
        return (sum * xx - x * x) * (sum * yy - y * y) - cross * cross;
    }

    private static double Lower(ReadOnlySpan<Vector2f> points, Span<double> weights)
    {
        var det = Determinant(points, weights, out var sum);
        if (det.IsZero) return 0;
        var shift = Math.Max(0, ((int)det.GetBitLength() - 52) & ~1);
        var root = Down(Math.Sqrt((double)(det >> shift)));
        var denominator = Up((double)(sum * sum));
        var area = Down(Down(2 * Down(Math.PI) * root) / denominator);
        return Math.ScaleB(area, shift / 2 - 298);
    }

    // Nonnegative least squares for [1,x,y,x²,y²,xy] in the fitted unit disk.
    // The shifted target adds a linear penalty on interior mass. Recovery accuracy
    // affects only tightness. Any nonnegative witness proves a lower bound.
    private static void InferWitness(ReadOnlySpan<Vector2f> points, EllipseFit2D fit, Span<double> weights)
    {
        ReadOnlySpan<double> target = [0.9, 0, 0, 0.6, 0.6, 0];
        Span<double> residual = stackalloc double[6];
        Span<double> columns = stackalloc double[36];
        Span<double> gram = stackalloc double[36];
        Span<double> rhs = stackalloc double[6];
        Span<int> active = stackalloc int[6];
        var n = 0;
        for (var pass = 0; pass < 48 && n < 6; pass++)
        {
            target.CopyTo(residual);
            for (var i = 0; i < n; i++)
                for (var j = 0; j < 6; j++)
                    residual[j] -= weights[active[i]] * columns[i * 6 + j];
            var best = 2e-14;
            var index = -1;
            for (var i = 0; i < points.Length; i++)
            {
                if (weights[i] > 0) continue;
                var d = points[i].ToVector2d() - fit.Center;
                var x = d.Dot(fit.Axis) / fit.Radii.X;
                var y = fit.Axis.Cross(d) / fit.Radii.Y;
                var score = residual[0] + x * (residual[1] + x * residual[3] + y * residual[5])
                    + y * (residual[2] + y * residual[4]);
                if (score <= best) continue;
                best = score;
                index = i;
                var col = columns.Slice(n * 6, 6);
                col[0] = 1;
                col[1] = x;
                col[2] = y;
                col[3] = x * x;
                col[4] = y * y;
                col[5] = x * y;
            }
            if (index < 0) break;
            active[n++] = index;
            while (n > 0)
            {
                for (var i = 0; i < n; i++)
                {
                    var column = columns.Slice(6 * i, 6);
                    rhs[i] = Dot(column, target);
                    for (var j = 0; j <= i; j++)
                        gram[i * n + j] = Dot(column, columns.Slice(6 * j, 6)) + (i == j ? 1e-14 : 0);
                }
                if (!EllipseFit2D.SolvePositiveDefinite(gram, rhs[..n])) return;
                var fraction = 1d;
                var remove = -1;
                for (var i = 0; i < n; i++)
                {
                    var w = weights[active[i]];
                    if (rhs[i] >= 0) continue;
                    var f = w / (w - rhs[i]);
                    if (f <= fraction) { fraction = f; remove = i; }
                }
                for (var i = 0; i < n; i++)
                {
                    ref var w = ref weights[active[i]];
                    w = Math.Max(0, w + fraction * (rhs[i] - w));
                }
                if (remove < 0) break;
                weights[active[remove]] = 0;
                active[remove] = active[--n];
                columns.Slice(6 * n, 6).CopyTo(columns.Slice(6 * remove, 6));
            }
        }
    }

    private static double Dot(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        var value = 0d;
        for (var i = 0; i < a.Length; i++) value += a[i] * b[i];
        return value;
    }
}
