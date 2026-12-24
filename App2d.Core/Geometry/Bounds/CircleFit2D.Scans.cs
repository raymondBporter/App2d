using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace App2d.Core.Geometry.Bounds;

public readonly partial record struct CircleFit2D
{
    // Adding one exponent unit sets the high bit only for an all-ones exponent (NaN / Infinity).
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint InvalidFlag(Vector2f p) =>
        ((BitConverter.SingleToUInt32Bits(p.X) & 0x7f800000u) + 0x00800000u) |
        ((BitConverter.SingleToUInt32Bits(p.Y) & 0x7f800000u) + 0x00800000u);

    private struct ExtremeTracker
    {
        public float MinX, MaxX, MinY, MaxY, MinSum, MaxSum, MinDiff, MaxDiff;
        public int Left, Right, Bottom, Top, Sw, Ne, Nw, Se;
        public uint Flags;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ExtremeTracker(Vector2f first)
        {
            Flags = InvalidFlag(first);
            MinX = MaxX = first.X;
            MinY = MaxY = first.Y;
            // Halve before adding/subtracting so finite floats can never overflow on diagonal projections.
            var hx = first.X * 0.5f;
            var hy = first.Y * 0.5f;
            MinSum = MaxSum = hx + hy;
            MinDiff = MaxDiff = hx - hy;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Consider(Vector2f p, int index, bool checkFinite)
        {
            if (checkFinite) Flags |= InvalidFlag(p);
            var x = p.X;
            var y = p.Y;
            var hx = x * 0.5f;
            var hy = y * 0.5f;
            var sum = hx + hy;
            var diff = hx - hy;
            if (x < MinX) { MinX = x; Left = index; }
            if (x > MaxX) { MaxX = x; Right = index; }
            if (y < MinY) { MinY = y; Bottom = index; }
            if (y > MaxY) { MaxY = y; Top = index; }
            if (sum < MinSum) { MinSum = sum; Sw = index; }
            if (sum > MaxSum) { MaxSum = sum; Ne = index; }
            if (diff < MinDiff) { MinDiff = diff; Nw = index; }
            if (diff > MaxDiff) { MaxDiff = diff; Se = index; }
        }

        public readonly int Finish(Span<int> indices, string paramName)
        {
            if ((Flags & 0x80000000u) != 0)
                throw new ArgumentOutOfRangeException(paramName, "All points must be finite.");
            indices[0] = Left; indices[1] = Right;
            indices[2] = Bottom; indices[3] = Top;
            indices[4] = Sw; indices[5] = Ne;
            indices[6] = Nw; indices[7] = Se;
            indices.Sort();
            var count = 1;
            for (var i = 1; i < indices.Length; i++)
                if (indices[i] != indices[count - 1]) indices[count++] = indices[i];
            return count;
        }
    }

    private static int FindEightExtremes(ReadOnlySpan<Vector2f> points, Span<int> indices)
    {
        var tracker = new ExtremeTracker(points[0]);
        var i = 1;
        if (Avx2.IsSupported && points.Length >= 9)
        {
            ref var first = ref MemoryMarshal.GetReference(points);
            var half = Vector256.Create(0.5f);
            var expMask = Vector256.Create(0x7f800000u);
            var expUnit = Vector256.Create(0x00800000u);
            var bad = Vector256<uint>.Zero;
            var vMinX = Vector256.Create(tracker.MinX);
            var vMaxX = Vector256.Create(tracker.MaxX);
            var vMinY = Vector256.Create(tracker.MinY);
            var vMaxY = Vector256.Create(tracker.MaxY);
            var vMinSum = Vector256.Create(tracker.MinSum);
            var vMaxSum = Vector256.Create(tracker.MaxSum);
            var vMinDiff = Vector256.Create(tracker.MinDiff);
            var vMaxDiff = Vector256.Create(tracker.MaxDiff);

            for (; i <= points.Length - 8; i += 8)
            {
                ref var data = ref Unsafe.As<Vector2f, float>(ref Unsafe.Add(ref first, i));
                var v0 = Vector256.LoadUnsafe(ref data);
                var v1 = Vector256.LoadUnsafe(ref data, 8);
                bad |= ((v0.AsUInt32() & expMask) + expUnit) | ((v1.AsUInt32() & expMask) + expUnit);

                // 0x88 = [x0,x1,x4,x5, x2,x3,x6,x7], 0xDD = [y0,y1,y4,y5, y2,y3,y6,y7].
                var xs = Avx.Shuffle(v0, v1, 0x88);
                var ys = Avx.Shuffle(v0, v1, 0xDD);
                var hx = xs * half;
                var hy = ys * half;
                var sums = hx + hy;
                var diffs = hx - hy;

                var beat =
                    Vector256.LessThan(xs, vMinX) | Vector256.GreaterThan(xs, vMaxX) |
                    Vector256.LessThan(ys, vMinY) | Vector256.GreaterThan(ys, vMaxY) |
                    Vector256.LessThan(sums, vMinSum) | Vector256.GreaterThan(sums, vMaxSum) |
                    Vector256.LessThan(diffs, vMinDiff) | Vector256.GreaterThan(diffs, vMaxDiff);
                if (Avx.MoveMask(beat) == 0) continue;

                UpdateBatch(points, i, ref tracker);
                vMinX = Vector256.Create(tracker.MinX);
                vMaxX = Vector256.Create(tracker.MaxX);
                vMinY = Vector256.Create(tracker.MinY);
                vMaxY = Vector256.Create(tracker.MaxY);
                vMinSum = Vector256.Create(tracker.MinSum);
                vMaxSum = Vector256.Create(tracker.MaxSum);
                vMinDiff = Vector256.Create(tracker.MinDiff);
                vMaxDiff = Vector256.Create(tracker.MaxDiff);
            }

            if (Avx.MoveMask(bad.AsSingle()) != 0)
                tracker.Flags |= 0x80000000u;
        }

        for (; i < points.Length; i++)
            tracker.Consider(points[i], i, checkFinite: true);
        return tracker.Finish(indices, nameof(points));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void UpdateBatch(ReadOnlySpan<Vector2f> source, int start, ref ExtremeTracker state)
        {
            for (var k = start; k < start + 8; k++)
                state.Consider(source[k], k, checkFinite: false);
        }
    }

    private static int FindEightExtremesSampled(ReadOnlySpan<Vector2f> points, Span<int> indices, out bool validatedAll)
    {
        const int sampleCount = 256;
        if (points.Length <= sampleCount)
        {
            validatedAll = true;
            return FindEightExtremes(points, indices);
        }

        validatedAll = false;
        var tracker = new ExtremeTracker(points[0]);
        long span = points.Length - 1;
        for (var s = 1; s < sampleCount; s++)
        {
            var idx = (int)(s * span / (sampleCount - 1));
            tracker.Consider(points[idx], idx, checkFinite: true);
        }
        return tracker.Finish(indices, nameof(points));
    }

    // Vector2f stores two sequential floats. Widen before doing either subtraction.
    // UnpackLow/UnpackHigh deinterleave four points into lane order [0, 2, 1, 3] without cross-lane permutes.
    private readonly struct DistanceBatch(Disk disk)
    {
        private readonly Vector256<double> _origin =
            Vector256.Create(disk.Origin.X, disk.Origin.Y, disk.Origin.X, disk.Origin.Y);
        private readonly Vector256<double> _offset =
            Vector256.Create(disk.Offset.X, disk.Offset.Y, disk.Offset.X, disk.Offset.Y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector256<double> Four(ref Vector2f first, int i, out Vector256<double> xs, out Vector256<double> ys)
        {
            ref var data = ref Unsafe.As<Vector2f, float>(ref Unsafe.Add(ref first, i));
            var a = Avx.ConvertToVector256Double(Vector128.LoadUnsafe(ref data)) - _origin - _offset;
            var b = Avx.ConvertToVector256Double(Vector128.LoadUnsafe(ref data, 4)) - _origin - _offset;
            xs = Avx.UnpackLow(a, b);
            ys = Avx.UnpackHigh(a, b);
            return xs * xs + ys * ys;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector256<double> FourValidated(ref Vector2f first, int i, Vector128<uint> expMask,
            Vector128<uint> expUnit, ref Vector128<uint> bad, out Vector256<double> xs, out Vector256<double> ys)
        {
            ref var data = ref Unsafe.As<Vector2f, float>(ref Unsafe.Add(ref first, i));
            var lo = Vector128.LoadUnsafe(ref data);
            var hi = Vector128.LoadUnsafe(ref data, 4);
            bad |= ((lo.AsUInt32() & expMask) + expUnit) | ((hi.AsUInt32() & expMask) + expUnit);
            var a = Avx.ConvertToVector256Double(lo) - _origin - _offset;
            var b = Avx.ConvertToVector256Double(hi) - _origin - _offset;
            xs = Avx.UnpackLow(a, b);
            ys = Avx.UnpackHigh(a, b);
            return xs * xs + ys * ys;
        }
    }

    private static double MaxDistanceSquared(ReadOnlySpan<Vector2f> points, Disk disk, double max)
    {
        var i = 0;
        if (Avx2.IsSupported && points.Length >= 4)
        {
            var batch = new DistanceBatch(disk);
            ref var first = ref MemoryMarshal.GetReference(points);
            var maxima = Vector256.Create(max);
            for (; i <= points.Length - 4; i += 4)
                maxima = Vector256.Max(maxima, batch.Four(ref first, i, out _, out _));
            for (var lane = 0; lane < 4; lane++) max = Math.Max(max, maxima.GetElement(lane));
        }
        for (; i < points.Length; i++) max = Math.Max(max, disk.DistanceSquared(points[i].ToVector2d()));
        return max;
    }

    private interface IValidateFlag { static abstract bool Enabled { get; } }
    private readonly struct ValidateOn : IValidateFlag { public static bool Enabled => true; }
    private readonly struct ValidateOff : IValidateFlag { public static bool Enabled => false; }

    private static int ScanQuadrantsAvx2<TValidate>(ReadOnlySpan<Vector2f> points, Disk disk, double limit,
        Span<double> best, Span<int> indices, ref uint flags) where TValidate : struct, IValidateFlag
    {
        var batch = new DistanceBatch(disk);
        ref var first = ref MemoryMarshal.GetReference(points);
        var expMask = Vector128.Create(0x7f800000u);
        var expUnit = Vector128.Create(0x00800000u);
        var bad = Vector128<uint>.Zero;
        var zero = Vector256<double>.Zero;
        var minThreshold = Vector256.Create(limit);
        var vBest0 = minThreshold;
        var vBest1 = minThreshold;
        var vBest2 = minThreshold;
        var vBest3 = minThreshold;

        var i = 0;
        for (; i <= points.Length - 4; i += 4)
        {
            var distances = TValidate.Enabled
                ? batch.FourValidated(ref first, i, expMask, expUnit, ref bad, out var xs, out var ys)
                : batch.Four(ref first, i, out xs, out ys);
            if (!Vector256.GreaterThanAny(distances, minThreshold)) continue;
            var negX = Vector256.LessThan(xs, zero);
            var negY = Vector256.LessThan(ys, zero);
            var qThreshold = Vector256.ConditionalSelect(
                negY,
                Vector256.ConditionalSelect(negX, vBest3, vBest2),
                Vector256.ConditionalSelect(negX, vBest1, vBest0));
            if (!Vector256.GreaterThanAny(distances, qThreshold)) continue;

            UpdateQuadrants(i, distances, xs, ys, best, indices);
            vBest0 = Vector256.Create(best[0]);
            vBest1 = Vector256.Create(best[1]);
            vBest2 = Vector256.Create(best[2]);
            vBest3 = Vector256.Create(best[3]);
            minThreshold = Vector256.Create(Math.Min(Math.Min(best[0], best[1]), Math.Min(best[2], best[3])));
        }

        if (TValidate.Enabled && Sse.MoveMask(bad.AsSingle()) != 0)
            flags |= 0x80000000u;
        return i;

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void UpdateQuadrants(int baseIndex, Vector256<double> distances, Vector256<double> xs, Vector256<double> ys,
            Span<double> records, Span<int> winners)
        {
            // Visit offsets 0,1,2,3 (lanes 0,2,1,3) in input order for exact scalar parity.
            for (var offset = 0; offset < 4; offset++)
            {
                var lane = offset switch { 1 => 2, 2 => 1, _ => offset };
                var squared = distances.GetElement(lane);
                var q = (xs.GetElement(lane) < 0 ? 1 : 0) | (ys.GetElement(lane) < 0 ? 2 : 0);
                if (squared <= records[q]) continue;
                records[q] = squared;
                winners[q] = baseIndex + offset;
            }
        }
    }

    private static int FindViolators(ReadOnlySpan<Vector2f> points, Disk disk, bool validateFinite,
        Span<int> indices, out double upper)
    {
        var limit = disk.RadiusSquared * (1 + Tolerance);
        Span<double> best = stackalloc double[4];
        best.Fill(limit);
        indices.Fill(-1);
        var flags = 0u;
        var i = 0;

        if (Avx2.IsSupported && points.Length >= 4)
        {
            i = validateFinite
                ? ScanQuadrantsAvx2<ValidateOn>(points, disk, limit, best, indices, ref flags)
                : ScanQuadrantsAvx2<ValidateOff>(points, disk, limit, best, indices, ref flags);
        }

        for (; i < points.Length; i++)
        {
            var p = points[i];
            if (validateFinite) flags |= InvalidFlag(p);
            var delta = p.ToVector2d() - disk.Origin - disk.Offset;
            var squared = delta.LengthSquared();
            if (squared <= limit) continue;
            var q = (delta.X < 0 ? 1 : 0) | (delta.Y < 0 ? 2 : 0);
            if (squared <= best[q]) continue;
            best[q] = squared;
            indices[q] = i;
        }

        if (validateFinite && (flags & 0x80000000u) != 0)
            throw new ArgumentOutOfRangeException(nameof(points), "All points must be finite.");

        upper = 0;
        var count = 0;
        for (var q = 0; q < 4; q++)
        {
            if (indices[q] < 0) continue;
            upper = Math.Max(upper, best[q]);
            indices[count++] = indices[q];
        }
        return count;
    }
}
