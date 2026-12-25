using App2d.Core.Validation;
using System.Buffers;
using System.Numerics;

namespace App2d.Core.Geometry.Bounds;

public readonly partial record struct EllipseFit2D
{
    /// <summary>
    /// Reference search over every triple, quadruple and quintuple. Intended for small inputs.
    /// Candidates with negative contact weights cannot define the optimum.
    /// </summary>
    public static EllipseFit2D MinimumAreaExhaustive(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        var frame = Frame.Create(points);
        if (frame.Det == 0) return frame.Segment;
        var best = default(Covariance);
        Span<int> indices = stackalloc int[5];
        Span<Vector2d> basis = stackalloc Vector2d[5];
        for (var size = 3; size <= Math.Min(5, points.Length); size++)
        {
            for (var i = 0; i < size; i++) indices[i] = i;
            while (true)
            {
                for (var i = 0; i < size; i++) basis[i] = frame.Local(points[indices[i]]);
                var fit = Construct(basis[..size], diagnostics);
                if (fit.Det > 0 && (best.Det == 0 || fit.Det < best.Det))
                {
                    var seen = 0;
                    while (seen < points.Length && fit.Quadratic(frame.Local(points[seen])) <= (2 + Tolerance) * fit.Det)
                        seen++;
                    if (diagnostics != null) diagnostics.Scan(Math.Min(points.Length, seen + 1));
                    if (seen == points.Length) best = fit;
                }

                var j = size - 1;
                while (j >= 0 && indices[j] == points.Length - size + j) j--;
                if (j < 0) break;
                indices[j]++;
                for (j++; j < size; j++) indices[j] = indices[j - 1] + 1;
            }
        }
        if (!(best.Det > 0)) throw new ArithmeticException("No enclosing support was found.");
        return frame.Enclose(best, points);
    }

    /// <summary>
    /// Support exchange using barycentric and cubic-sign predicates. A four-contact
    /// ellipse needs a cubic solve only when it is the final answer.
    /// </summary>
    public static EllipseFit2D MinimumAreaImplicit(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        var frame = Frame.Create(points);
        if (frame.Det == 0) return frame.Segment;

        Span<Vector2d> active = stackalloc Vector2d[6];
        active[0] = default;
        active[1] = Vector2d.UnitX;
        active[2] = Vector2d.UnitY;
        var count = 3;
        var predicate = Predicate.Triangle(active[0], active[1], active[2]);
        Span<Vector2d> basis = stackalloc Vector2d[5];
        for (var iteration = 0; iteration < 256; iteration++)
        {
            // Only the sign is available, so take the first violation.
            var seen = 0;
            for (; seen < points.Length; seen++)
            {
                var p = frame.Local(points[seen]);
                if (predicate.Contains(p)) continue;
                active[count] = p;
                break;
            }
            diagnostics?.Scan(Math.Min(seen + 1, points.Length));
            if (seen == points.Length)
            {
                var fit = count == 5 ? predicate.Fit : Construct(active[..count], diagnostics);
                if (!(fit.Det > 0)) throw new ArithmeticException("Invalid final support.");
                return frame.Enclose(fit, points);
            }

            if (diagnostics != null) diagnostics.Iterations++;
            var found = false;
            for (var size = 3; !found && size <= Math.Min(5, count + 1); size++)
            {
                for (var mask = 3; mask < 1 << count; mask++)
                {
                    if (BitOperations.PopCount((uint)mask) != size - 1) continue;
                    var n = 0;
                    for (var i = 0; i < count; i++)
                        if ((mask & (1 << i)) != 0) basis[n++] = active[i];
                    basis[n] = active[count];
                    var trial = Predicate.Create(basis[..size], diagnostics);
                    if (trial.Size == 0) continue;
                    var inside = true;
                    for (var i = 0; i <= count; i++)
                    {
                        if (diagnostics != null) diagnostics.PointEvaluations++;
                        if (trial.Contains(active[i])) continue;
                        inside = false;
                        break;
                    }
                    if (!inside) continue;
                    predicate = trial;
                    basis[..size].CopyTo(active);
                    count = size;
                    found = true;
                    break;
                }
            }
            if (!found) throw new ArithmeticException("No implicit support accepted the active points.");
        }
        throw new ArithmeticException("Implicit support exchange did not converge.");
    }

    private readonly record struct Predicate(int Size, Vector2d Origin, Vector2d U, Vector2d V,
        double Det, double R, double S, Covariance Fit)
    {
        public static Predicate Triangle(Vector2d a, Vector2d b, Vector2d c)
        {
            var u = b - a;
            var v = c - a;
            var det = u.Cross(v);
            return det == 0 ? default : new(3, a, u, v, det, 0, 0, default);
        }

        public static Predicate Create(ReadOnlySpan<Vector2d> p, EllipseFitDiagnostics2D? diagnostics)
        {
            if (p.Length == 5)
            {
                var fit = Construct(p, diagnostics);
                return fit.Det > 0 ? new(5, default, default, default, 0, 0, 0, fit) : default;
            }
            if (diagnostics != null) diagnostics.Candidates++;
            if (p.Length == 3) return Triangle(p[0], p[1], p[2]);

            // A four-point circumellipse is optimal for its own contacts only
            // when no three-point optimum already covers the fourth vertex.
            for (var j = 0; j < 4; j++)
            {
                var tri = Triangle(p[(j + 1) % 4], p[(j + 2) % 4], p[(j + 3) % 4]);
                if (diagnostics != null) diagnostics.PointEvaluations++;
                if (tri.Size == 0 || tri.Contains(p[j])) return default;
            }
            for (var i = 1; i <= 3; i++)
            {
                var b = p[i];
                var d = p[1 + (i + 1) % 3];
                var u = p[0] - b;
                var v = p[1 + i % 3] - d;
                var det = u.Cross(v);
                if (det == 0) continue;
                var r = (d - b).Cross(v) / det;
                var s = (d - b).Cross(u) / det;
                if (r > 0 && r < 1 && s > 0 && s < 1)
                    return new(4, b + r * u, u, v, det, r, s, default);
            }
            return default;
        }

        public bool Contains(Vector2d point)
        {
            if (Size == 5) return Fit.Quadratic(point) <= (2 + Tolerance) * Fit.Det;
            var offset = point - Origin;
            var x = offset.Cross(V);
            var y = U.Cross(offset);
            if (Size == 3)
            {
                var z = Det - x - y;
                return x * x + y * y + z * z <= (1 + Tolerance) * Det * Det;
            }

            // Unscaled diagonal coordinates. With A = hx², B = hy² and
            // k = t / sqrt(AB), containment is constant + slope * k <= 0.
            x /= Det;
            y /= Det;
            var a = R * (1 - R);
            var b = S * (1 - S);
            var l = R - 0.5;
            var m = S - 0.5;
            var constant = x * (x + 2 * l) / a + y * (y + 2 * m) / b - 1 - Tolerance;
            var slope = 2 * x * y;
            if (slope == 0) return constant <= 0;
            var threshold = -constant / slope;
            var ab = a * b;
            // The stationary t is in [-1/2,1/2]. Outside that bracket we already
            // know the sign. Inside it, evaluate the increasing scaled cubic.
            if (threshold * threshold * ab >= 0.25) return constant <= 0;
            var f = threshold * (ab + 3 * (l * l * b + m * m * a)
                - ab * threshold * (4 * l * m + ab * threshold)) - 2 * l * m;
            return slope * f >= 0;
        }
    }

    /// <summary>
    /// Farthest-violator active-set search using representation-switching algebraic predicates
    /// inside the 6-point update: diagonal classification, conic-pencil intervals for 4-point
    /// candidates, and sqrt-free rational formulas for 5-point candidates.
    /// </summary>
    public static EllipseFit2D MinimumAreaAlgebraic(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null)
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
            fit = UpdateAlgebraic(active, ref count, fit.Det, diagnostics);
        }
        throw new ArithmeticException("The algebraic enclosing ellipse support did not converge.");
    }

    /// <summary>
    /// Single-pass 8-directional extreme seed + 8-octant multi-violator batching,
    /// using the representation-switching algebraic support update.
    /// </summary>
    public static EllipseFit2D MinimumAreaSector(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        Span<int> seedIndices = stackalloc int[10];
        var frame = CreateEightExtremeFrame(points, seedIndices, out var seedCount);
        if (frame.Det == 0) return frame.Segment;

        Span<Vector2d> active = stackalloc Vector2d[6];
        active[0] = default;
        active[1] = Vector2d.UnitX;
        active[2] = Vector2d.UnitY;
        var count = 3;
        var fit = Covariance.Triangle(active[0], active[1], active[2]);

        // Solve on the up-to-8 directional extremes before the first full cloud scan.
        Span<Vector2d> batch = stackalloc Vector2d[14];
        for (var i = 0; i < seedCount; i++) batch[i] = frame.Local(points[seedIndices[i]]);
        fit = SolveLocalBatch(batch[..seedCount], active, ref count, fit, diagnostics);

        var u = frame.U;
        var v = frame.V;
        var invFrameDet = frame.InverseDet;
        var origin = frame.Origin;
        Span<double> sectorMax = stackalloc double[8];
        Span<Vector2f> sectorPoint = stackalloc Vector2f[8];

        for (var iteration = 0; iteration < 256; iteration++)
        {
            diagnostics?.Scan(points.Length);
            var limit = (2 + Tolerance) * fit.Det;
            sectorMax.Fill(limit);
            var any = false;
            var cx = fit.Center.X;
            var cy = fit.Center.Y;
            var xx = fit.XX;
            var twoXy = 2 * fit.XY;
            var yy = fit.YY;

            foreach (var point in points)
            {
                var d = point.ToVector2d() - origin;
                var x = (d.X * v.Y - d.Y * v.X) * invFrameDet - cx;
                var y = (u.X * d.Y - u.Y * d.X) * invFrameDet - cy;
                var distance = x * (yy * x - twoXy * y) + xx * y * y;
                if (distance <= limit) continue;
                var octant = (x < 0 ? 1 : 0) | (y < 0 ? 2 : 0) | (Math.Abs(y) > Math.Abs(x) ? 4 : 0);
                if (distance <= sectorMax[octant]) continue;
                sectorMax[octant] = distance;
                sectorPoint[octant] = point;
                any = true;
            }

            if (!any)
                return frame.Enclose(fit, points);

            var batchCount = 0;
            for (var s = 0; s < 8; s++)
            {
                if (sectorMax[s] > limit)
                    batch[batchCount++] = frame.Local(sectorPoint[s]);
            }
            fit = SolveLocalBatch(batch[..batchCount], active, ref count, fit, diagnostics);
        }
        throw new ArithmeticException("The sector enclosing ellipse support did not converge.");
    }

    /// <summary>
    /// 8-extreme seed + whitened-circle 8-octant multi-violator batching (transforms only violators).
    /// </summary>
    public static EllipseFit2D MinimumAreaSectorWhitened(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null) =>
        SolveSectorWhitened(points, sixteenDirections: false, diagnostics);

    /// <summary>
    /// 16-direction single-pass extreme seed + whitened-circle 8-octant multi-violator batching.
    /// </summary>
    public static EllipseFit2D MinimumAreaSector16(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null) =>
        SolveSectorWhitened(points, sixteenDirections: true, diagnostics);

    private static EllipseFit2D SolveSectorWhitened(ReadOnlySpan<Vector2f> points, bool sixteenDirections,
        EllipseFitDiagnostics2D? diagnostics)
    {
        diagnostics?.Reset();
        Span<int> seedIndices = stackalloc int[18];
        var frame = sixteenDirections
            ? CreateSixteenExtremeFrame(points, seedIndices, out var seedCount)
            : CreateEightExtremeFrame(points, seedIndices, out seedCount);
        if (frame.Det == 0) return frame.Segment;

        Span<Vector2d> active = stackalloc Vector2d[6];
        active[0] = default;
        active[1] = Vector2d.UnitX;
        active[2] = Vector2d.UnitY;
        var count = 3;
        var fit = Covariance.Triangle(active[0], active[1], active[2]);

        Span<Vector2d> batch = stackalloc Vector2d[18];
        for (var i = 0; i < seedCount; i++) batch[i] = frame.Local(points[seedIndices[i]]);
        fit = SolveLocalBatch(batch[..seedCount], active, ref count, fit, diagnostics);

        var u = frame.U;
        var v = frame.V;
        var invFrameDet = frame.InverseDet;
        var origin = frame.Origin;
        Span<double> sectorMax = stackalloc double[8];
        Span<Vector2f> sectorPoint = stackalloc Vector2f[8];

        for (var iteration = 0; iteration < 256; iteration++)
        {
            diagnostics?.Scan(points.Length);
            var limit = (2 + Tolerance) * fit.Det;
            sectorMax.Fill(limit);
            var any = false;
            var cx = fit.Center.X;
            var cy = fit.Center.Y;
            var xx = fit.XX;
            var xy = fit.XY;
            var twoXy = 2 * xy;
            var yy = fit.YY;
            var rootDet = Math.Sqrt(fit.Det);

            foreach (var point in points)
            {
                var d = point.ToVector2d() - origin;
                var x = (d.X * v.Y - d.Y * v.X) * invFrameDet - cx;
                var y = (u.X * d.Y - u.Y * d.X) * invFrameDet - cy;
                var distance = x * (yy * x - twoXy * y) + xx * y * y;
                if (distance <= limit) continue;
                // Whitened isotropic coordinates where the current ellipse is a circle:
                // wx^2 + wy^2 = yy * distance, computed only on violators.
                var wx = yy * x - xy * y;
                var wy = rootDet * y;
                var octant = (wx < 0 ? 1 : 0) | (wy < 0 ? 2 : 0) | (Math.Abs(wy) > Math.Abs(wx) ? 4 : 0);
                if (distance <= sectorMax[octant]) continue;
                sectorMax[octant] = distance;
                sectorPoint[octant] = point;
                any = true;
            }

            if (!any)
                return frame.Enclose(fit, points);

            var batchCount = 0;
            for (var s = 0; s < 8; s++)
            {
                if (sectorMax[s] > limit)
                    batch[batchCount++] = frame.Local(sectorPoint[s]);
            }
            fit = SolveLocalBatch(batch[..batchCount], active, ref count, fit, diagnostics);
        }
        throw new ArithmeticException("The whitened sector enclosing ellipse support did not converge.");
    }

    /// <summary>
    /// Whitened-octant active-set search with sample-gated John-weights interior rejection
    /// and survivor compaction. Uses ArrayPool only when compaction actually triggers.
    /// </summary>
    public static EllipseFit2D MinimumAreaPruned(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        Span<int> seedIndices = stackalloc int[10];
        var frame = CreateEightExtremeFrame(points, seedIndices, out var seedCount);
        if (frame.Det == 0) return frame.Segment;

        Span<Vector2d> active = stackalloc Vector2d[6];
        active[0] = default;
        active[1] = Vector2d.UnitX;
        active[2] = Vector2d.UnitY;
        var count = 3;
        var fit = Covariance.Triangle(active[0], active[1], active[2]);

        Span<Vector2d> batch = stackalloc Vector2d[12];
        for (var i = 0; i < seedCount; i++) batch[i] = frame.Local(points[seedIndices[i]]);
        fit = SolveLocalBatch(batch[..seedCount], active, ref count, fit, diagnostics);

        var u = frame.U;
        var v = frame.V;
        var invFrameDet = frame.InverseDet;
        var origin = frame.Origin;
        Span<double> sectorMax = stackalloc double[8];
        Span<Vector2f> sectorPoint = stackalloc Vector2f[8];

        Vector2f[]? rented = null;
        var working = points;
        var workingCount = points.Length;
        try
        {
            for (var iteration = 0; iteration < 256; iteration++)
            {
                diagnostics?.Scan(workingCount);
                var limit = (2 + Tolerance) * fit.Det;
                sectorMax.Fill(limit);
                var maxDist = limit;
                var any = false;
                var cx = fit.Center.X;
                var cy = fit.Center.Y;
                var xx = fit.XX;
                var xy = fit.XY;
                var twoXy = 2 * xy;
                var yy = fit.YY;
                var rootDet = Math.Sqrt(fit.Det);

                foreach (var point in working)
                {
                    var d = point.ToVector2d() - origin;
                    var x = (d.X * v.Y - d.Y * v.X) * invFrameDet - cx;
                    var y = (u.X * d.Y - u.Y * d.X) * invFrameDet - cy;
                    var distance = x * (yy * x - twoXy * y) + xx * y * y;
                    if (distance <= limit) continue;
                    if (distance > maxDist) maxDist = distance;
                    var wx = yy * x - xy * y;
                    var wy = rootDet * y;
                    var octant = (wx < 0 ? 1 : 0) | (wy < 0 ? 2 : 0) | (Math.Abs(wy) > Math.Abs(wx) ? 4 : 0);
                    if (distance <= sectorMax[octant]) continue;
                    sectorMax[octant] = distance;
                    sectorPoint[octant] = point;
                    any = true;
                }

                if (!any)
                    return frame.Enclose(fit, working);

                var prevFit = fit;
                var batchCount = 0;
                for (var s = 0; s < 8; s++)
                {
                    if (sectorMax[s] > limit)
                        batch[batchCount++] = frame.Local(sectorPoint[s]);
                }
                fit = SolveLocalBatch(batch[..batchCount], active, ref count, fit, diagnostics);

                // Sample-gated John-weights interior rejection:
                // Every point with q(p) < qKill(rho) under prevFit is provably strictly inside E*.
                if (workingCount > 256)
                {
                    var rho = maxDist / (2 * prevFit.Det);
                    if (rho > 1)
                    {
                        var denom = Math.Sqrt(rho * (rho + 1)) + Math.Sqrt((rho - 1) * (rho + 2));
                        // 0.99 safety margin absorbs floating-point rounding in both search and Enclose.
                        var killThreshold = (0.99 * 4.0 / (denom * denom)) * prevFit.Det;
                        if (killThreshold > 0 && ShouldCompact(working, origin, u, v, invFrameDet, prevFit, killThreshold, iteration == 0))
                        {
                            Span<Vector2f> dest = rented != null
                                ? rented.AsSpan(0, workingCount)
                                : (rented = ArrayPool<Vector2f>.Shared.Rent(workingCount)).AsSpan(0, workingCount);
                            workingCount = CompactSurvivors(working, dest, origin, u, v, invFrameDet, prevFit, killThreshold);
                            working = dest[..workingCount];
                            diagnostics?.Scan(workingCount);
                        }
                    }
                }
            }
            throw new ArithmeticException("The pruned sector enclosing ellipse support did not converge.");
        }
        finally
        {
            if (rented != null) ArrayPool<Vector2f>.Shared.Return(rented);
        }
    }

    private static bool ShouldCompact(ReadOnlySpan<Vector2f> points, Vector2d origin, Vector2d u, Vector2d v,
        double invFrameDet, Covariance fit, double killThreshold, bool firstPass)
    {
        const int SampleSize = 256;
        var cx = fit.Center.X;
        var cy = fit.Center.Y;
        var xx = fit.XX;
        var twoXy = 2 * fit.XY;
        var yy = fit.YY;
        var survivors = 0;
        var n = points.Length;
        for (var i = 0; i < SampleSize; i++)
        {
            var idx = (int)((2L * i + 1) * n / (2 * SampleSize));
            var d = points[idx].ToVector2d() - origin;
            var x = (d.X * v.Y - d.Y * v.X) * invFrameDet - cx;
            var y = (u.X * d.Y - u.Y * d.X) * invFrameDet - cy;
            if (x * (yy * x - twoXy * y) + xx * y * y >= killThreshold)
                survivors++;
        }
        // Require a stronger kill rate (>60%) on scan 1 since many clouds already finish on scan 2.
        return firstPass ? survivors * 5 < SampleSize * 2 : survivors * 2 < SampleSize;
    }

    private static int CompactSurvivors(ReadOnlySpan<Vector2f> source, Span<Vector2f> dest, Vector2d origin,
        Vector2d u, Vector2d v, double invFrameDet, Covariance fit, double killThreshold)
    {
        var cx = fit.Center.X;
        var cy = fit.Center.Y;
        var xx = fit.XX;
        var twoXy = 2 * fit.XY;
        var yy = fit.YY;
        var written = 0;
        foreach (var point in source)
        {
            var d = point.ToVector2d() - origin;
            var x = (d.X * v.Y - d.Y * v.X) * invFrameDet - cx;
            var y = (u.X * d.Y - u.Y * d.X) * invFrameDet - cy;
            if (x * (yy * x - twoXy * y) + xx * y * y >= killThreshold)
                dest[written++] = point;
        }
        return written;
    }

    private static Frame CreateSixteenExtremeFrame(ReadOnlySpan<Vector2f> points, Span<int> extremes, out int count)
    {
        Ensure.ThrowIfTooShort(points, 1);
        Ensure.Finite(points[0], nameof(points));
        const double Tan225 = 0.41421356237309505;
        double p0x = points[0].X, p0y = points[0].Y;
        double t0x = Tan225 * p0x, t0y = Tan225 * p0y;

        double minX = p0x, maxX = p0x, minY = p0y, maxY = p0y;
        double minD1 = p0x + p0y, maxD1 = minD1, minD2 = p0x - p0y, maxD2 = minD2;
        double minA1 = p0x + t0y, maxA1 = minA1, minA2 = p0x - t0y, maxA2 = minA2;
        double minB1 = p0y + t0x, maxB1 = minB1, minB2 = p0y - t0x, maxB2 = minB2;
        int iMinX = 0, iMaxX = 0, iMinY = 0, iMaxY = 0;
        int iMinD1 = 0, iMaxD1 = 0, iMinD2 = 0, iMaxD2 = 0;
        int iMinA1 = 0, iMaxA1 = 0, iMinA2 = 0, iMaxA2 = 0;
        int iMinB1 = 0, iMaxB1 = 0, iMinB2 = 0, iMaxB2 = 0;

        for (var i = 1; i < points.Length; i++)
        {
            var point = points[i];
            Ensure.Finite(point, nameof(points));
            double px = point.X;
            double py = point.Y;
            if (px < minX) { minX = px; iMinX = i; }
            if (px > maxX) { maxX = px; iMaxX = i; }
            if (py < minY) { minY = py; iMinY = i; }
            if (py > maxY) { maxY = py; iMaxY = i; }
            var d1 = px + py;
            if (d1 < minD1) { minD1 = d1; iMinD1 = i; }
            if (d1 > maxD1) { maxD1 = d1; iMaxD1 = i; }
            var d2 = px - py;
            if (d2 < minD2) { minD2 = d2; iMinD2 = i; }
            if (d2 > maxD2) { maxD2 = d2; iMaxD2 = i; }
            var tx = Tan225 * px;
            var ty = Tan225 * py;
            var a1 = px + ty;
            if (a1 < minA1) { minA1 = a1; iMinA1 = i; }
            if (a1 > maxA1) { maxA1 = a1; iMaxA1 = i; }
            var a2 = px - ty;
            if (a2 < minA2) { minA2 = a2; iMinA2 = i; }
            if (a2 > maxA2) { maxA2 = a2; iMaxA2 = i; }
            var b1 = py + tx;
            if (b1 < minB1) { minB1 = b1; iMinB1 = i; }
            if (b1 > maxB1) { maxB1 = b1; iMaxB1 = i; }
            var b2 = py - tx;
            if (b2 < minB2) { minB2 = b2; iMinB2 = i; }
            if (b2 > maxB2) { maxB2 = b2; iMaxB2 = i; }
        }

        ReadOnlySpan<int> raw =
        [
            iMinX, iMaxX, iMinY, iMaxY, iMinD1, iMaxD1, iMinD2, iMaxD2,
            iMinA1, iMaxA1, iMinA2, iMaxA2, iMinB1, iMaxB1, iMinB2, iMaxB2
        ];
        count = 0;
        for (var i = 0; i < 16; i++)
        {
            var idx = raw[i];
            if (!extremes[..count].Contains(idx)) extremes[count++] = idx;
        }

        var horizontal = maxX - minX >= maxY - minY;
        var a = horizontal ? iMinX : iMinY;
        var b = horizontal ? iMaxX : iMaxY;
        var origin = points[a].ToVector2d();
        var u = points[b].ToVector2d() - origin;
        var v = Vector2d.Zero;
        var largest = 0d;

        for (var i = 0; i < count; i++)
        {
            var offset = points[extremes[i]].ToVector2d() - origin;
            var area = Math.Abs(u.Cross(offset));
            if (area <= largest) continue;
            v = offset;
            largest = area;
        }

        if (largest == 0 || largest < 0.05 * u.LengthSquared())
        {
            var maxCross = double.NegativeInfinity;
            var minCross = double.PositiveInfinity;
            var iMaxCross = -1;
            var iMinCross = -1;
            for (var i = 0; i < points.Length; i++)
            {
                var offset = points[i].ToVector2d() - origin;
                var cross = u.Cross(offset);
                if (cross > maxCross) { maxCross = cross; iMaxCross = i; }
                if (cross < minCross) { minCross = cross; iMinCross = i; }
            }
            var bestIdx = Math.Abs(maxCross) >= Math.Abs(minCross) ? iMaxCross : iMinCross;
            if (bestIdx >= 0)
            {
                var bestArea = Math.Max(Math.Abs(maxCross), Math.Abs(minCross));
                if (bestArea > largest)
                {
                    v = points[bestIdx].ToVector2d() - origin;
                    largest = bestArea;
                }
            }
            if (iMaxCross >= 0 && !extremes[..count].Contains(iMaxCross)) extremes[count++] = iMaxCross;
            if (iMinCross >= 0 && !extremes[..count].Contains(iMinCross)) extremes[count++] = iMinCross;
        }
        return new(origin, u, v);
    }

    private static Frame CreateEightExtremeFrame(ReadOnlySpan<Vector2f> points, Span<int> extremes, out int count)
    {
        Ensure.ThrowIfTooShort(points, 1);
        Ensure.Finite(points[0], nameof(points));
        double minX = points[0].X, maxX = minX;
        double minY = points[0].Y, maxY = minY;
        double minSum = minX + minY, maxSum = minSum;
        double minDiff = minX - minY, maxDiff = minDiff;
        int iMinX = 0, iMaxX = 0, iMinY = 0, iMaxY = 0, iMinSum = 0, iMaxSum = 0, iMinDiff = 0, iMaxDiff = 0;

        for (var i = 1; i < points.Length; i++)
        {
            var point = points[i];
            Ensure.Finite(point, nameof(points));
            double px = point.X;
            double py = point.Y;
            if (px < minX) { minX = px; iMinX = i; }
            if (px > maxX) { maxX = px; iMaxX = i; }
            if (py < minY) { minY = py; iMinY = i; }
            if (py > maxY) { maxY = py; iMaxY = i; }
            var sum = px + py;
            if (sum < minSum) { minSum = sum; iMinSum = i; }
            if (sum > maxSum) { maxSum = sum; iMaxSum = i; }
            var diff = px - py;
            if (diff < minDiff) { minDiff = diff; iMinDiff = i; }
            if (diff > maxDiff) { maxDiff = diff; iMaxDiff = i; }
        }

        ReadOnlySpan<int> raw = [iMinX, iMaxX, iMinY, iMaxY, iMinSum, iMaxSum, iMinDiff, iMaxDiff];
        count = 0;
        for (var i = 0; i < 8; i++)
        {
            var idx = raw[i];
            var dup = false;
            for (var j = 0; j < count; j++)
            {
                if (extremes[j] != idx) continue;
                dup = true;
                break;
            }
            if (!dup) extremes[count++] = idx;
        }

        var horizontal = maxX - minX >= maxY - minY;
        var a = horizontal ? iMinX : iMinY;
        var b = horizontal ? iMaxX : iMaxY;
        var origin = points[a].ToVector2d();
        var u = points[b].ToVector2d() - origin;
        var v = Vector2d.Zero;
        var largest = 0d;

        for (var i = 0; i < count; i++)
        {
            var offset = points[extremes[i]].ToVector2d() - origin;
            var area = Math.Abs(u.Cross(offset));
            if (area <= largest) continue;
            v = offset;
            largest = area;
        }

        if (largest == 0 || largest < 0.05 * u.LengthSquared())
        {
            var maxCross = double.NegativeInfinity;
            var minCross = double.PositiveInfinity;
            var iMaxCross = -1;
            var iMinCross = -1;
            for (var i = 0; i < points.Length; i++)
            {
                var offset = points[i].ToVector2d() - origin;
                var cross = u.Cross(offset);
                if (cross > maxCross) { maxCross = cross; iMaxCross = i; }
                if (cross < minCross) { minCross = cross; iMinCross = i; }
            }
            var bestIdx = Math.Abs(maxCross) >= Math.Abs(minCross) ? iMaxCross : iMinCross;
            if (bestIdx >= 0)
            {
                var bestArea = Math.Max(Math.Abs(maxCross), Math.Abs(minCross));
                if (bestArea > largest)
                {
                    v = points[bestIdx].ToVector2d() - origin;
                    largest = bestArea;
                }
            }
            if (iMaxCross >= 0 && !extremes[..count].Contains(iMaxCross)) extremes[count++] = iMaxCross;
            if (iMinCross >= 0 && !extremes[..count].Contains(iMinCross)) extremes[count++] = iMinCross;
        }
        return new(origin, u, v);
    }

    /// <summary>
    /// Randomized Move-To-Front (MTF) basis-exchange solver (Gartner / CGAL MTF paradigm
    /// paired with our algebraic 3/4/5-point support update). Expected O(n) evaluations
    /// with O(1) linked-list move-to-front.
    /// </summary>
    public static EllipseFit2D MinimumAreaMtf(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        var frame = Frame.Create(points);
        if (frame.Det == 0) return frame.Segment;

        var n = points.Length;
        Vector2d[]? rentedLocal = null;
        int[]? rentedNext = null;
        Span<Vector2d> local = n <= 256
            ? stackalloc Vector2d[n]
            : (rentedLocal = ArrayPool<Vector2d>.Shared.Rent(n)).AsSpan(0, n);
        Span<int> next = n <= 256
            ? stackalloc int[n]
            : (rentedNext = ArrayPool<int>.Shared.Rent(n)).AsSpan(0, n);
        try
        {
            for (var i = 0; i < n; i++) local[i] = frame.Local(points[i]);

            // Deterministic SplitMix64 Fisher-Yates shuffle so MTF is order-independent.
            ulong state = 0x9E3779B97F4A7C15UL;
            for (var i = n - 1; i > 0; i--)
            {
                var z = unchecked(state += 0x9E3779B97F4A7C15UL);
                z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
                z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
                var j = (int)(((z ^ (z >> 31)) >> 32) % (uint)(i + 1));
                (local[i], local[j]) = (local[j], local[i]);
            }

            for (var i = 0; i < n - 1; i++) next[i] = i + 1;
            next[n - 1] = -1;
            var head = 0;

            Span<Vector2d> active = stackalloc Vector2d[6];
            active[0] = default;
            active[1] = Vector2d.UnitX;
            active[2] = Vector2d.UnitY;
            var count = 3;
            var fit = Covariance.Triangle(active[0], active[1], active[2]);
            var limit = (2 + Tolerance) * fit.Det;

            var prev = -1;
            var cur = head;
            var seenInPass = 0;
            var updates = 0;
            while (cur >= 0)
            {
                seenInPass++;
                var p = local[cur];
                if (fit.Quadratic(p) <= limit)
                {
                    prev = cur;
                    cur = next[cur];
                    continue;
                }

                diagnostics?.Scan(seenInPass);
                seenInPass = 0;
                if (++updates > 512)
                    throw new ArithmeticException("The MTF enclosing ellipse support did not converge.");
                active[count] = p;
                if (diagnostics != null) diagnostics.Iterations++;
                fit = UpdateAlgebraic(active, ref count, fit.Det, diagnostics);
                limit = (2 + Tolerance) * fit.Det;

                if (prev >= 0)
                {
                    next[prev] = next[cur];
                    next[cur] = head;
                    head = cur;
                }
                prev = -1;
                cur = head;
            }
            diagnostics?.Scan(seenInPass);
            return frame.Enclose(fit, points);
        }
        finally
        {
            if (rentedLocal != null) ArrayPool<Vector2d>.Shared.Return(rentedLocal);
            if (rentedNext != null) ArrayPool<int>.Shared.Return(rentedNext);
        }
    }

    /// <summary>
    /// Order-independent strided-sample seed (up to 64 evenly spaced points, Clarkson LP-type
    /// sampling style) + 8-octant multi-violator verification, validating finiteness on scan 1.
    /// Zero heap allocations.
    /// </summary>
    public static EllipseFit2D MinimumAreaSampled(ReadOnlySpan<Vector2f> points, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        Ensure.ThrowIfTooShort(points, 1);

        var n = points.Length;
        if (n <= 64)
            return MinimumAreaSector(points, diagnostics);

        const int SampleSize = 64;
        Span<Vector2f> sample = stackalloc Vector2f[SampleSize];
        for (var i = 0; i < SampleSize; i++)
        {
            var idx = (int)((2L * i + 1) * n / (2 * SampleSize));
            sample[i] = points[idx];
        }

        Span<int> seedIndices = stackalloc int[10];
        var frame = CreateEightExtremeFrame(sample, seedIndices, out var seedCount);
        var validatedAll = false;
        if (frame.Det == 0)
        {
            // Sample happened to be collinear; fall back to full 8-extreme frame (which validates all points).
            frame = CreateEightExtremeFrame(points, seedIndices, out seedCount);
            if (frame.Det == 0) return frame.Segment;
            validatedAll = true;
        }

        Span<Vector2d> active = stackalloc Vector2d[6];
        active[0] = default;
        active[1] = Vector2d.UnitX;
        active[2] = Vector2d.UnitY;
        var count = 3;
        var fit = Covariance.Triangle(active[0], active[1], active[2]);

        Span<Vector2d> batch = stackalloc Vector2d[SampleSize];
        if (!validatedAll)
        {
            for (var i = 0; i < SampleSize; i++) batch[i] = frame.Local(sample[i]);
            fit = SolveLocalBatch(batch[..SampleSize], active, ref count, fit, diagnostics);
        }
        else
        {
            for (var i = 0; i < seedCount; i++) batch[i] = frame.Local(points[seedIndices[i]]);
            fit = SolveLocalBatch(batch[..seedCount], active, ref count, fit, diagnostics);
        }

        var u = frame.U;
        var v = frame.V;
        var invFrameDet = frame.InverseDet;
        var origin = frame.Origin;
        Span<double> sectorMax = stackalloc double[8];
        Span<Vector2f> sectorPoint = stackalloc Vector2f[8];

        for (var iteration = 0; iteration < 256; iteration++)
        {
            diagnostics?.Scan(n);
            var limit = (2 + Tolerance) * fit.Det;
            sectorMax.Fill(limit);
            var any = false;
            var cx = fit.Center.X;
            var cy = fit.Center.Y;
            var xx = fit.XX;
            var twoXy = 2 * fit.XY;
            var yy = fit.YY;
            var validate = !validatedAll && iteration == 0;

            foreach (var point in points)
            {
                if (validate) Ensure.Finite(point, nameof(points));
                var d = point.ToVector2d() - origin;
                var x = (d.X * v.Y - d.Y * v.X) * invFrameDet - cx;
                var y = (u.X * d.Y - u.Y * d.X) * invFrameDet - cy;
                if (validate && (Math.Abs(x) > 8 || Math.Abs(y) > 8))
                    return MinimumAreaSector(points, diagnostics);
                var distance = x * (yy * x - twoXy * y) + xx * y * y;
                if (distance <= limit) continue;
                var octant = (x < 0 ? 1 : 0) | (y < 0 ? 2 : 0) | (Math.Abs(y) > Math.Abs(x) ? 4 : 0);
                if (distance <= sectorMax[octant]) continue;
                sectorMax[octant] = distance;
                sectorPoint[octant] = point;
                any = true;
            }

            if (!any)
                return frame.Enclose(fit, points);

            var batchCount = 0;
            for (var s = 0; s < 8; s++)
            {
                if (sectorMax[s] > limit)
                    batch[batchCount++] = frame.Local(sectorPoint[s]);
            }
            fit = SolveLocalBatch(batch[..batchCount], active, ref count, fit, diagnostics);
        }
        throw new ArithmeticException("The sampled enclosing ellipse support did not converge.");
    }

    private static Covariance SolveLocalBatch(ReadOnlySpan<Vector2d> candidates, Span<Vector2d> active,
        ref int count, Covariance fit, EllipseFitDiagnostics2D? diagnostics)
    {
        for (var step = 0; step < 64; step++)
        {
            var limit = (2 + Tolerance) * fit.Det;
            var max = limit;
            var best = -1;
            for (var i = 0; i < candidates.Length; i++)
            {
                var d = fit.Quadratic(candidates[i]);
                if (d <= max) continue;
                max = d;
                best = i;
            }
            if (diagnostics != null) diagnostics.PointEvaluations += candidates.Length;
            if (best < 0) return fit;
            active[count] = candidates[best];
            if (diagnostics != null) diagnostics.Iterations++;
            fit = UpdateAlgebraic(active, ref count, fit.Det, diagnostics);
        }
        throw new ArithmeticException("Local batch ellipse support did not converge.");
    }

    private static Covariance UpdateAlgebraic(Span<Vector2d> active, ref int count, double prevDet,
        EllipseFitDiagnostics2D? diagnostics)
    {
        const double UnitTolerance = 0.5 * Tolerance;
        Span<Vector2d> basis = stackalloc Vector2d[5];
        var minTriDetSquared = 27 * prevDet * (1 - 1e-7);

        // 1. Three-point bases: monotone-area filter + division-free barycentric containment.
        for (var mask = 3; mask < (1 << count); mask++)
        {
            if (BitOperations.PopCount((uint)mask) != 2) continue;
            if (diagnostics != null) diagnostics.Candidates++;
            var n = 0;
            for (var i = 0; i < count; i++)
                if ((mask & (1 << i)) != 0) basis[n++] = active[i];
            var p0 = basis[0];
            var p1 = basis[1];
            var p2 = active[count];
            var u = p1 - p0;
            var v = p2 - p0;
            var det = u.Cross(v);
            var detSq = det * det;
            if (!(detSq >= minTriDetSquared) || det == 0) continue;

            var limit3 = (1 + UnitTolerance) * detSq;
            var inside = true;
            for (var i = 0; i < count; i++)
            {
                if ((mask & (1 << i)) != 0) continue;
                if (diagnostics != null) diagnostics.PointEvaluations++;
                var off = active[i] - p0;
                var bx = off.Cross(v);
                var by = u.Cross(off);
                var bz = det - bx - by;
                if (bx * bx + by * by + bz * bz <= limit3) continue;
                inside = false;
                break;
            }
            if (!inside) continue;

            var fit = Covariance.Triangle(p0, p1, p2);
            if (!EnclosesActive(fit, active, count)) continue;
            active[0] = p0;
            active[1] = p1;
            active[2] = p2;
            count = 3;
            return fit;
        }

        // 2. Four-point bases: diagonal-ratio classification + conic-pencil interval (<= 2 cubic sign evals, 0 solves on rejects).
        if (count >= 3)
        {
            for (var mask = 7; mask < (1 << count); mask++)
            {
                if (BitOperations.PopCount((uint)mask) != 3) continue;
                if (diagnostics != null) diagnostics.Candidates++;
                var n = 0;
                for (var i = 0; i < count; i++)
                    if ((mask & (1 << i)) != 0) basis[n++] = active[i];
                basis[3] = active[count];

                if (!TryDiagonalFrame(basis[..4], out var a, out var b, out var c, out var d,
                        out var u, out var v, out var invDet, out var r, out var s))
                    continue;

                var aa = r * (1 - r);
                var bb = s * (1 - s);
                // Positive weights iff no sub-triangle Steiner circumellipse covers the 4th vertex.
                if (s < aa - Tolerance || 1 - s < aa - Tolerance || r < bb - Tolerance || 1 - r < bb - Tolerance)
                    continue;

                var origin = b + r * u;
                var l = r - 0.5;
                var m = s - 0.5;
                var invA = 1 / aa;
                var invB = 1 / bb;
                var kMin = double.NegativeInfinity;
                var kMax = double.PositiveInfinity;
                var feasible = true;

                for (var i = 0; i < count; i++)
                {
                    if ((mask & (1 << i)) != 0) continue;
                    if (diagnostics != null) diagnostics.PointEvaluations++;
                    var off = active[i] - origin;
                    var qx = off.Cross(v) * invDet;
                    var qy = u.Cross(off) * invDet;
                    var f0 = qx * (qx + 2 * l) * invA + qy * (qy + 2 * m) * invB - 1 - UnitTolerance;
                    var f1 = 2 * qx * qy;
                    if (f1 > 0)
                    {
                        var bound = -f0 / f1;
                        if (bound < kMax) kMax = bound;
                    }
                    else if (f1 < 0)
                    {
                        var bound = -f0 / f1;
                        if (bound > kMin) kMin = bound;
                    }
                    else if (f0 > 0)
                    {
                        feasible = false;
                        break;
                    }
                }
                if (!feasible || kMin > kMax) continue;

                var ab = aa * bb;
                var linear = ab + 3 * (l * l * bb + m * m * aa);
                var lm = l * m;
                if (kMin > double.NegativeInfinity)
                {
                    if (kMin * kMin * ab >= 0.25)
                    {
                        if (kMin > 0) continue;
                    }
                    else
                    {
                        var gMin = kMin * (linear - ab * kMin * (4 * lm + ab * kMin)) - 2 * lm;
                        if (gMin > 0) continue;
                    }
                }
                if (kMax < double.PositiveInfinity)
                {
                    if (kMax * kMax * ab >= 0.25)
                    {
                        if (kMax < 0) continue;
                    }
                    else
                    {
                        var gMax = kMax * (linear - ab * kMax * (4 * lm + ab * kMax)) - 2 * lm;
                        if (gMax < 0) continue;
                    }
                }

                // Only solve the cubic once a 4-point basis passes every algebraic test.
                var hx = Math.Sqrt(aa);
                var hy = Math.Sqrt(bb);
                var lx = l / hx;
                var ly = m / hy;
                if (diagnostics != null) diagnostics.CubicSolves++;
                var t = StationaryRoot(lx, ly);
                var inv = 1 / (1 - t * t);
                var cx = (t * ly - lx) * inv;
                var cy = (t * lx - ly) * inv;
                var variance = (1 - lx * cx - ly * cy) * inv * 0.5;
                var wx = variance + cx * (cx + 2 * lx);
                var wy = 1 - wx;
                var wa = cx * hx + r * wx;
                var wc = cy * hy + s * wy;
                var wb = wx - wa;
                var wd = wy - wc;
                if (wa < -Tolerance || wb < -Tolerance || wc < -Tolerance || wd < -Tolerance)
                    continue;

                ReadOnlySpan<Vector2d> contacts = [a, b, c, d];
                ReadOnlySpan<double> weights = [wa, wb, wc, wd];
                var fit = Covariance.Weighted(contacts, weights);
                if (!(fit.Det > 0) || !EnclosesActive(fit, active, count)) continue;
                active[0] = a;
                active[1] = b;
                active[2] = c;
                active[3] = d;
                count = 4;
                return fit;
            }
        }

        // 3. Five-point bases: sqrt-free rational ellipticity, 6th-point conic check, and rational weights.
        if (count >= 4)
        {
            for (var mask = 15; mask < (1 << count); mask++)
            {
                if (BitOperations.PopCount((uint)mask) != 4) continue;
                if (diagnostics != null) diagnostics.Candidates++;
                var n = 0;
                for (var i = 0; i < count; i++)
                    if ((mask & (1 << i)) != 0) basis[n++] = active[i];
                var e = active[count];
                basis[4] = e;

                if (!TryDiagonalFrame(basis[..4], out var a, out var b, out var c, out var d,
                        out var u, out var v, out var invDet, out var r, out var s))
                    continue;

                var aa = r * (1 - r);
                var bb = s * (1 - s);
                var l = r - 0.5;
                var m = s - 0.5;
                var invA = 1 / aa;
                var invB = 1 / bb;
                var origin = b + r * u;
                var off = e - origin;
                var ex = off.Cross(v) * invDet;
                var ey = u.Cross(off) * invDet;
                var exy = ex * ey;
                if (exy == 0) continue;

                var k = (1 - ex * (ex + 2 * l) * invA - ey * (ey + 2 * m) * invB) / (2 * exy);
                var ab = aa * bb;
                var t2 = ab * k * k;
                if (!(t2 < 1)) continue;

                var inside = true;
                for (var i = 0; i < count; i++)
                {
                    if ((mask & (1 << i)) != 0) continue;
                    if (diagnostics != null) diagnostics.PointEvaluations++;
                    var qoff = active[i] - origin;
                    var qx = qoff.Cross(v) * invDet;
                    var qy = u.Cross(qoff) * invDet;
                    var val = qx * (qx + 2 * l) * invA + 2 * k * qx * qy + qy * (qy + 2 * m) * invB;
                    if (val <= 1 + UnitTolerance) continue;
                    inside = false;
                    break;
                }
                if (!inside) continue;

                var inv = 1 / (1 - t2);
                var cx = (aa * k * m - l) * inv;
                var cy = (bb * k * l - m) * inv;
                var variance = (1 - l * cx * invA - m * cy * invB) * inv * 0.5;
                var we = (cx * cy - ab * k * variance) / exy;
                if (we < -Tolerance) continue;
                var wx = variance + (cx * (cx + 2 * l) - we * ex * (ex + 2 * l)) * invA;
                var wy = 1 - we - wx;
                var wa = cx - we * ex + r * wx;
                var wc = cy - we * ey + s * wy;
                var wb = wx - wa;
                var wd = wy - wc;
                if (wa < -Tolerance || wb < -Tolerance || wc < -Tolerance || wd < -Tolerance)
                    continue;

                ReadOnlySpan<Vector2d> contacts = [a, b, c, d, e];
                ReadOnlySpan<double> weights = [wa, wb, wc, wd, we];
                var fit = Covariance.Weighted(contacts, weights);
                if (!(fit.Det > 0) || !EnclosesActive(fit, active, count)) continue;
                active[0] = a;
                active[1] = b;
                active[2] = c;
                active[3] = d;
                active[4] = e;
                count = 5;
                return fit;
            }
        }

        throw new ArithmeticException("Could not resolve the algebraic enclosing ellipse contacts.");
    }

    private static bool EnclosesActive(Covariance fit, ReadOnlySpan<Vector2d> active, int count)
    {
        var limit = (2 + Tolerance) * fit.Det;
        for (var i = 0; i <= count; i++)
            if (fit.Quadratic(active[i]) > limit) return false;
        return true;
    }

    private static bool TryDiagonalFrame(ReadOnlySpan<Vector2d> quad, out Vector2d a, out Vector2d b,
        out Vector2d c, out Vector2d d, out Vector2d u, out Vector2d v, out double invDet, out double r, out double s)
    {
        a = quad[0];
        for (var i = 1; i <= 3; i++)
        {
            b = quad[i];
            c = quad[1 + i % 3];
            d = quad[1 + (i + 1) % 3];
            u = a - b;
            v = c - d;
            var det = u.Cross(v);
            if (det == 0) continue;
            invDet = 1 / det;
            var db = d - b;
            r = db.Cross(v) * invDet;
            s = db.Cross(u) * invDet;
            if (r > 0 && r < 1 && s > 0 && s < 1) return true;
        }
        b = c = d = u = v = default;
        invDet = r = s = 0;
        return false;
    }
}
