using App2d.Core.Validation;
using System.Buffers;

namespace App2d.Core.Geometry.Bounds;

public readonly partial record struct EllipseFit2D
{
    /// <summary>
    /// Maximizes log det of the weighted covariance by Frank-Wolfe steps toward
    /// or away from one point. Returns the current enclosure on budget exhaustion.
    /// </summary>
    public static EllipseFit2D MinimumAreaDual(ReadOnlySpan<Vector2f> points, double relativeTolerance = 1e-8,
        int maxIterations = 1024, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        Ensure.Positive(relativeTolerance);
        Ensure.Positive(maxIterations);
        var frame = Frame.Create(points, out var a, out var b, out var c);
        if (frame.Det == 0) return frame.Segment;
        var rented = ArrayPool<double>.Shared.Rent(points.Length);
        try
        {
            var weights = rented.AsSpan(0, points.Length);
            // Uniform mass on the three frame vertices is feasible and full rank.
            // Starting dense would require one away step per unwanted point.
            weights.Clear();
            weights[a] = weights[b] = weights[c] = 1d / 3;
            for (var step = 0; ; step++)
            {
                var fit = Moments(frame, points, weights, 1);
                diagnostics?.Scan(points.Length);
                diagnostics?.Scan(points.Length);
                if (!(fit.Det > 0)) throw new ArithmeticException("The dual covariance lost rank.");
                if (step == maxIterations) return frame.Enclose(fit, points);

                var far = 0;
                var near = 0;
                var max = 0d;
                var min = double.PositiveInfinity;
                for (var i = 0; i < points.Length; i++)
                {
                    var q = fit.Quadratic(frame.Local(points[i]));
                    if (q > max) { max = q; far = i; }
                    if (weights[i] > 0 && q < min) { min = q; near = i; }
                }
                diagnostics?.Scan(points.Length);
                max /= fit.Det;
                min /= fit.Det;
                if (max <= 2 * (1 + relativeTolerance)) return frame.Enclose(fit, points);

                // Along w + h(e_i - w), det(C_new)/det(C) = (1-h)²(1+h*q_i).
                // Its interior maximum is at h = (q_i - 2)/(3*q_i).
                var away = 2 - min > max - 2;
                var index = away ? near : far;
                var qIndex = away ? min : max;
                var end = -weights[index] / (1 - weights[index]);
                var h = qIndex <= 0 ? end : (qIndex - 2) / (3 * qIndex);
                var drop = away && h <= end;
                if (drop) h = end;
                for (var i = 0; i < weights.Length; i++) weights[i] *= 1 - h;
                weights[index] = drop ? 0 : weights[index] + h;
                if (diagnostics != null)
                {
                    diagnostics.Iterations++;
                    if (away) diagnostics.AwaySteps++;
                }
            }
        }
        finally { ArrayPool<double>.Shared.Return(rented); }
    }

    /// <summary>
    /// Minimizes the enclosing-circle radius over determinant-one metrics using nested
    /// golden-section searches. The circle oracle receives float points. The returned
    /// ellipse is rechecked in double precision against the original input.
    /// </summary>
    public static EllipseFit2D MinimumAreaCircle(ReadOnlySpan<Vector2f> points, int refinements = 34,
        EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        Ensure.Positive(refinements);
        var frame = Frame.Create(points);
        if (frame.Det == 0) return frame.Segment;
        var rented = ArrayPool<Vector2f>.Shared.Rent(points.Length);
        try
        {
            var search = new MetricSearch(frame, points, rented.AsSpan(0, points.Length), refinements, diagnostics);
            return search.Run();
        }
        finally { ArrayPool<Vector2f>.Shared.Return(rented); }
    }

    private ref struct MetricSearch(Frame frame, ReadOnlySpan<Vector2f> input, Span<Vector2f> workspace,
        int refinements, EllipseFitDiagnostics2D? stats)
    {
        private readonly ReadOnlySpan<Vector2f> points = input;
        private readonly Span<Vector2f> buffer = workspace;
        private double _best = double.PositiveInfinity;
        private Covariance _shape;
        private double _bound;

        public EllipseFit2D Run()
        {
            // The normalized cloud includes 0, e1 and e2. If F <= F(I),
            // both diagonal entries of G are <= 4 F(I) by the diameter bound.
            _bound = 4 * Evaluate(0, 0);
            Minimize(true, 0);
            return frame.Enclose(_shape, points, isDual: false);
        }

        private double Minimize(bool outer, double v)
        {
            const double ratio = 0.61803398874989485;
            var lo = -_bound;
            var hi = _bound;
            var x = hi - ratio * (hi - lo);
            var y = lo + ratio * (hi - lo);
            var fx = outer ? Minimize(false, x) : Evaluate(v, x);
            var fy = outer ? Minimize(false, y) : Evaluate(v, y);
            for (var i = 0; i < refinements; i++)
            {
                if (stats != null) stats.Iterations++;
                if (fx < fy)
                {
                    hi = y;
                    y = x;
                    fy = fx;
                    x = hi - ratio * (hi - lo);
                    fx = outer ? Minimize(false, x) : Evaluate(v, x);
                }
                else
                {
                    lo = x;
                    x = y;
                    fx = fy;
                    y = lo + ratio * (hi - lo);
                    fy = outer ? Minimize(false, y) : Evaluate(v, y);
                }
            }
            return Math.Min(fx, fy);
        }

        private double Evaluate(double v, double w)
        {
            var u = Math.Sqrt(1 + v * v + w * w);
            var alpha = Math.Sqrt(u + v);
            var beta = w / alpha;
            for (var i = 0; i < points.Length; i++)
            {
                var p = frame.Local(points[i]);
                buffer[i] = new((float)(alpha * p.X + beta * p.Y), (float)(p.Y / alpha));
            }
            var disk = CircleFit2D.MinimumEnclosingCircle(buffer);
            if (stats != null) stats.CircleCalls++;
            // Evaluate the oracle's center on unrounded coordinates to avoid
            // selecting a metric just because its transformed points rounded inward.
            var center = new Vector2d(disk.Center.X / alpha - beta * disk.Center.Y, alpha * disk.Center.Y);
            var radiusSquared = 0d;
            foreach (var point in points)
            {
                var d = frame.Local(point) - center;
                var x = alpha * d.X + beta * d.Y;
                var y = d.Y / alpha;
                radiusSquared = Math.Max(radiusSquared, x * x + y * y);
            }
            stats?.Scan(points.Length);
            stats?.Scan(points.Length);
            if (radiusSquared < _best)
            {
                _best = radiusSquared;
                _shape = new(center, u - v, -w, u + v);
            }
            return radiusSquared;
        }
    }

    /// <summary>
    /// Damped Newton log-barrier search in (alpha, beta, gamma, u, v). The final
    /// center and shape come directly from the triangular map. No support refinement.
    /// </summary>
    public static EllipseFit2D MinimumAreaBarrier(ReadOnlySpan<Vector2f> points, double relativeTolerance = 1e-8,
        EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        Ensure.Positive(relativeTolerance);
        var frame = Frame.Create(points);
        if (frame.Det == 0) return frame.Segment;
        // In the seed frame |x| <= 2 and |y| <= 1 by the extremum and altitude choices.
        Span<double> x = [0.25, 0, 0.25, 0, 0];
        Span<double> trial = stackalloc double[5];
        Span<double> step = stackalloc double[5];
        Span<double> hessian = stackalloc double[25];
        var target = Math.Clamp(relativeTolerance, 1e-12, 1);
        // Start with an appreciable barrier on each point, even when thousands
        // of nearly coincident interior points outnumber the active constraints.
        for (var gap = (double)points.Length; ; gap = Math.Max(target, gap * 0.2))
        {
            var mu = gap / points.Length;
            for (var iteration = 0; iteration < 50; iteration++)
            {
                var value = BarrierValue(frame, points, x, mu, step, hessian, diagnostics);
                if (!SolvePositiveDefinite(hessian, step)) break;
                var decrement = 0d;
                for (var i = 0; i < 5; i++)
                {
                    var row = 0d;
                    for (var j = i; j < 5; j++) row += hessian[j * 5 + i] * step[j];
                    decrement += row * row;
                }
                if (decrement <= 1e-14) break;

                var length = 1d;
                while (length > 1e-15)
                {
                    for (var i = 0; i < 5; i++) trial[i] = x[i] - length * step[i];
                    var next = BarrierValue(frame, points, trial, mu, default, default, diagnostics);
                    if (next <= value - 0.01 * length * decrement) break;
                    length *= 0.5;
                }
                if (length <= 1e-15) break;
                trial.CopyTo(x);
                if (diagnostics != null) diagnostics.Iterations++;
            }
            if (gap <= target) break;
        }
        var a = 1 / x[0];
        var g = 1 / x[2];
        var b = -x[1] * a * g;
        var center = new Vector2d(a * x[3] + b * x[4], g * x[4]);
        return frame.Enclose(new(center, a * a + b * b, b * g, g * g), points, isDual: false);
    }

    private static double BarrierValue(Frame frame, ReadOnlySpan<Vector2f> points, ReadOnlySpan<double> x,
        double mu, Span<double> gradient, Span<double> hessian, EllipseFitDiagnostics2D? stats)
    {
        if (!(x[0] > 0 && x[2] > 0)) return double.PositiveInfinity;
        var logSlacks = 0d;
        var derivatives = !gradient.IsEmpty;
        if (derivatives)
        {
            gradient.Clear();
            hessian.Clear();
            gradient[0] = -1 / x[0];
            gradient[2] = -1 / x[2];
            hessian[0] = gradient[0] * gradient[0];
            hessian[12] = gradient[2] * gradient[2];
        }
        Span<double> dx = stackalloc double[5];
        Span<double> dy = stackalloc double[5];
        Span<double> normal = stackalloc double[5];
        dx.Clear();
        dy.Clear();
        dx[3] = dy[4] = -1;
        if (stats != null) stats.PointScans++;
        foreach (var point in points)
        {
            if (stats != null) stats.PointEvaluations++;
            var p = frame.Local(point);
            var u = x[0] * p.X + x[1] * p.Y - x[3];
            var v = x[2] * p.Y - x[4];
            var slack = 1 - u * u - v * v;
            if (!(slack > 0)) return double.PositiveInfinity;
            logSlacks += Math.Log(slack);
            if (!derivatives) continue;
            dx[0] = p.X;
            dx[1] = dy[2] = p.Y;
            var scale = 2 * mu / slack;
            for (var i = 0; i < 5; i++)
            {
                normal[i] = u * dx[i] + v * dy[i];
                gradient[i] += scale * normal[i];
                for (var j = 0; j <= i; j++)
                    hessian[5 * i + j] += scale * (dx[i] * dx[j] + dy[i] * dy[j] + 2 * normal[i] * normal[j] / slack);
            }
        }
        return -Math.Log(x[0]) - Math.Log(x[2]) - mu * logSlacks;
    }

    // In-place Cholesky factorization of the lower triangle and two triangular solves.
    internal static bool SolvePositiveDefinite(Span<double> matrix, Span<double> rhs)
    {
        var n = rhs.Length;
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j <= i; j++)
            {
                var a = matrix[i * n + j];
                for (var k = 0; k < j; k++) a -= matrix[i * n + k] * matrix[j * n + k];
                if (i == j && !(a > 0)) return false;
                matrix[i * n + j] = i == j ? Math.Sqrt(a) : a / matrix[j * n + j];
            }
            for (var j = 0; j < i; j++) rhs[i] -= matrix[i * n + j] * rhs[j];
            rhs[i] /= matrix[i * n + i];
        }
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = i + 1; j < n; j++) rhs[i] -= matrix[j * n + i] * rhs[j];
            rhs[i] /= matrix[i * n + i];
        }
        return true;
    }

    /// <summary>
    /// Sun-Freund Dual Reduced Newton (DRN) with active-set pricing on the lifted 3x3
    /// homogeneous dual formulation. Solves the dual Newton system only on the tiny active
    /// support (typically 3 to 8 points) and drops zero weights after each solve.
    /// </summary>
    public static EllipseFit2D MinimumAreaDualNewton(ReadOnlySpan<Vector2f> points, double relativeTolerance = 1e-11,
        int maxPricingSteps = 128, EllipseFitDiagnostics2D? diagnostics = null)
    {
        diagnostics?.Reset();
        Ensure.Positive(relativeTolerance);
        Ensure.Positive(maxPricingSteps);
        var frame = Frame.Create(points, out var a, out var b, out var c);
        if (frame.Det == 0) return frame.Segment;

        const int MaxActive = 24;
        Span<Vector2d> support = stackalloc Vector2d[MaxActive];
        Span<double> weights = stackalloc double[MaxActive];
        support[0] = default;
        support[1] = Vector2d.UnitX;
        support[2] = Vector2d.UnitY;
        weights[0] = weights[1] = weights[2] = 1d / 3;
        var activeCount = 3;

        Span<double> gram = stackalloc double[MaxActive * MaxActive];
        Span<double> hessian = stackalloc double[MaxActive * MaxActive];
        Span<double> rhsG = stackalloc double[MaxActive];
        Span<double> rhsOne = stackalloc double[MaxActive];
        Span<double> delta = stackalloc double[MaxActive];
        Span<double> trial = stackalloc double[MaxActive];

        var fit = Covariance.Triangle(support[0], support[1], support[2]);
        var scaledU = frame.U * frame.InverseDet;
        var scaledV = frame.V * frame.InverseDet;

        for (var outer = 0; outer < maxPricingSteps; outer++)
        {
            diagnostics?.Scan(points.Length);
            var limit = 2 * (1 + relativeTolerance) * fit.Det;
            var max = limit;
            var farPoint = default(Vector2f);
            var origin = frame.Origin;
            var cx = fit.Center.X;
            var cy = fit.Center.Y;
            var xx = fit.XX;
            var twoXy = 2 * fit.XY;
            var yy = fit.YY;

            foreach (var point in points)
            {
                var d = point.ToVector2d() - origin;
                var x = d.X * scaledV.Y - d.Y * scaledV.X - cx;
                var y = scaledU.X * d.Y - scaledU.Y * d.X - cy;
                var dist = x * (yy * x - twoXy * y) + xx * y * y;
                if (dist <= max) continue;
                max = dist;
                farPoint = point;
            }

            if (max <= limit)
                return frame.Enclose(fit, points);

            var far = frame.Local(farPoint);

            if (activeCount == MaxActive)
            {
                // Drop the smallest-weight point if the working set ever fills up.
                var minIdx = 0;
                for (var i = 1; i < activeCount; i++)
                    if (weights[i] < weights[minIdx]) minIdx = i;
                var dropW = weights[minIdx];
                support[minIdx] = support[--activeCount];
                weights[minIdx] = weights[activeCount];
                var renorm = 1 / (1 - dropW);
                for (var i = 0; i < activeCount; i++) weights[i] *= renorm;
            }

            // Take one exact Wolfe-Atwood step toward the new point to enter the interior cleanly.
            var qFar = max / fit.Det;
            var stepIn = Math.Clamp((qFar - 2) / (3 * qFar), 1e-6, 0.5);
            for (var i = 0; i < activeCount; i++) weights[i] *= 1 - stepIn;
            support[activeCount] = far;
            weights[activeCount] = stepIn;
            activeCount++;
            fit = Covariance.Weighted(support[..activeCount], weights[..activeCount]);

            // Inner Dual Reduced Newton solve on the small active set.
            var innerTol = Math.Min(relativeTolerance * 0.25, 1e-12);
            for (var inner = 0; inner < 40; inner++)
            {
                if (diagnostics != null) diagnostics.Iterations++;
                var invDet = 1 / fit.Det;
                var invXX = fit.YY * invDet;
                var invXY = -fit.XY * invDet;
                var invYY = fit.XX * invDet;

                var maxQ = 0d;
                var minQ = double.PositiveInfinity;
                var maxIdx = 0;
                var minIdx = 0;
                for (var i = 0; i < activeCount; i++)
                {
                    var di = support[i] - fit.Center;
                    var gx = invXX * di.X + invXY * di.Y;
                    var gy = invXY * di.X + invYY * di.Y;
                    var qi = di.X * gx + di.Y * gy;
                    if (qi > maxQ) { maxQ = qi; maxIdx = i; }
                    if (qi < minQ) { minQ = qi; minIdx = i; }
                    rhsG[i] = qi + 1; // -g_i = q_i + 1
                    rhsOne[i] = 1;
                    gram[i * activeCount + i] = qi + 1;
                    for (var j = 0; j < i; j++)
                    {
                        var dj = support[j] - fit.Center;
                        var gij = 1 + dj.X * gx + dj.Y * gy;
                        gram[i * activeCount + j] = gij;
                    }
                }

                if (maxQ <= 2 * (1 + innerTol) && minQ >= 2 * (1 - innerTol))
                    break;

                // Hessian of -log det M(w) is the Hadamard square H_ij = G_ij^2, damped for rank <= 6.
                var trace = 0d;
                for (var i = 0; i < activeCount; i++)
                {
                    var diag = gram[i * activeCount + i];
                    trace += diag * diag;
                }
                var damp = Math.Max(1e-12, 1e-12 * trace / activeCount);
                for (var i = 0; i < activeCount; i++)
                {
                    for (var j = 0; j <= i; j++)
                    {
                        var gij = gram[i * activeCount + j];
                        hessian[i * activeCount + j] = gij * gij + (i == j ? damp : 0);
                    }
                }

                var m = activeCount;
                var newtonOk = FactorCholesky(hessian, m);
                var directional = 0d;
                if (newtonOk)
                {
                    SolveCholesky(hessian, rhsG[..m]);
                    SolveCholesky(hessian, rhsOne[..m]);
                    var sumU = 0d;
                    var sumV = 0d;
                    for (var i = 0; i < m; i++) { sumU += rhsG[i]; sumV += rhsOne[i]; }
                    var nu = sumU / sumV;
                    for (var i = 0; i < m; i++)
                    {
                        delta[i] = rhsG[i] - nu * rhsOne[i];
                        // g_i = -(q_i + 1); directional = sum g_i * delta_i = -sum (q_i + 1) * delta_i
                        directional -= gram[i * m + i] * delta[i];
                    }
                }

                if (!newtonOk || !(directional < -1e-16))
                {
                    // Fallback to one exact Wolfe-Atwood step on the active set if Newton stalls.
                    var away = 2 - minQ > maxQ - 2;
                    var idx = away ? minIdx : maxIdx;
                    var qi = away ? minQ : maxQ;
                    var end = -weights[idx] / (1 - weights[idx]);
                    var h = qi <= 0 ? end : (qi - 2) / (3 * qi);
                    var drop = away && h <= end;
                    if (drop) h = end;
                    for (var i = 0; i < m; i++) weights[i] *= 1 - h;
                    weights[idx] = drop ? 0 : weights[idx] + h;
                    if (away && diagnostics != null) diagnostics.AwaySteps++;
                }
                else
                {
                    var alphaMax = 1d;
                    for (var i = 0; i < m; i++)
                    {
                        if (delta[i] < 0)
                        {
                            var bound = -weights[i] / delta[i];
                            if (bound < alphaMax) alphaMax = bound;
                        }
                    }

                    var alpha = alphaMax;
                    var oldLogDet = Math.Log(fit.Det);
                    var accepted = false;
                    Covariance nextFit = default;
                    for (var bt = 0; bt < 32; bt++)
                    {
                        var sumW = 0d;
                        for (var i = 0; i < m; i++)
                        {
                            var w = Math.Max(0, weights[i] + alpha * delta[i]);
                            trial[i] = w;
                            sumW += w;
                        }
                        if (sumW > 0)
                        {
                            var invSum = 1 / sumW;
                            for (var i = 0; i < m; i++) trial[i] *= invSum;
                            nextFit = Covariance.Weighted(support[..m], trial[..m]);
                            if (nextFit.Det > 0 && Math.Log(nextFit.Det) >= oldLogDet - 1e-4 * alpha * directional)
                            {
                                accepted = true;
                                break;
                            }
                        }
                        alpha *= 0.5;
                    }
                    if (!accepted) break;
                    trial[..m].CopyTo(weights);
                    fit = nextFit;
                }

                // Prune zero-weight points from the active support.
                var write = 0;
                var sum = 0d;
                for (var i = 0; i < activeCount; i++)
                {
                    if (weights[i] <= 1e-15) continue;
                    support[write] = support[i];
                    weights[write] = weights[i];
                    sum += weights[i];
                    write++;
                }
                if (write < activeCount && write >= 3)
                {
                    var invSum = 1 / sum;
                    for (var i = 0; i < write; i++) weights[i] *= invSum;
                    activeCount = write;
                    fit = Covariance.Weighted(support[..activeCount], weights[..activeCount]);
                }
                else if (write == activeCount)
                {
                    fit = Covariance.Weighted(support[..activeCount], weights[..activeCount]);
                }
            }
        }
        return frame.Enclose(fit, points);
    }

    private static bool FactorCholesky(Span<double> matrix, int n)
    {
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j <= i; j++)
            {
                var a = matrix[i * n + j];
                for (var k = 0; k < j; k++) a -= matrix[i * n + k] * matrix[j * n + k];
                if (i == j && !(a > 0)) return false;
                matrix[i * n + j] = i == j ? Math.Sqrt(a) : a / matrix[j * n + j];
            }
        }
        return true;
    }

    private static void SolveCholesky(ReadOnlySpan<double> factor, Span<double> rhs)
    {
        var n = rhs.Length;
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < i; j++) rhs[i] -= factor[i * n + j] * rhs[j];
            rhs[i] /= factor[i * n + i];
        }
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = i + 1; j < n; j++) rhs[i] -= factor[j * n + i] * rhs[j];
            rhs[i] /= factor[i * n + i];
        }
    }
}
