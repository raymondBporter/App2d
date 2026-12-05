using App2d.Core.Mathematics.Curves;
using App2d.Core.Validation;

namespace App2d.Core.Geometry.Curves;

public readonly partial record struct RoundedPolylineCurve2D
{
    /// <summary>
    /// The same curve over points and measurements its caller keeps, for something that rounds a different polyline every
    /// frame, such as a limb through its joints: nothing is copied and nothing is allocated. The curve itself is this, over
    /// the arrays it owns.
    /// </summary>
    internal readonly ref struct Borrowed
    {
        private readonly ReadOnlySpan<Vector2f> _points;
        private readonly ReadOnlySpan<float> _distance, _trim;

        internal Borrowed(ReadOnlySpan<Vector2f> points, ReadOnlySpan<float> distance, ReadOnlySpan<float> trim)
        {
            _points = points;
            _distance = distance;
            _trim = trim;
        }

        internal float Length => _distance.Length > 0 ? _distance[^1] : 0;

        internal SampleLocation Locate(float amount)
        {
            var points = _points;
            var distance = _distance;
            var trim = _trim;
            if (Length <= 1e-8f)
            {
                var progress = Realf.Clamp01(amount) * (points.Length - 1);
                var index = Math.Min(points.Length - 2, (int)progress);
                return new(index, progress - index, SpanKind.Line);
            }
            var s = Realf.Clamp01(amount) * Length;
            for (var i = 1; i < points.Length - 1; i++)
            {
                if (trim[i] > 1e-8f && s >= distance[i] - trim[i] && s <= distance[i] + trim[i])
                {
                    var (before, after) = CornerFractions(i);
                    return new(i, (s - distance[i] + trim[i]) / (2 * trim[i]), SpanKind.Corner, before, after);
                }
            }

            for (var i = 0; i < points.Length - 1; i++)
            {
                if (distance[i + 1] > distance[i] && s <= distance[i + 1])
                {
                    return new(i, (s - distance[i]) / (distance[i + 1] - distance[i]), SpanKind.Line);
                }
            }

            return new(points.Length - 2, 1, SpanKind.Line);
        }

        internal (float Before, float After) CornerFractions(int index)
        {
            var distance = _distance;
            var trim = _trim[index];
            return (trim / (distance[index] - distance[index - 1]), trim / (distance[index + 1] - distance[index]));
        }

        internal QuadraticBezier2D Corner(int index, float before, float after)
        {
            var points = _points;
            var control = points[index];
            return QuadraticBezier2D.Builder.Create(
                Vector2f.Lerp(control, points[index - 1], before), control, Vector2f.Lerp(control, points[index + 1], after));
        }

        internal SampleLocation LocateSample(float amount)
        {
            if (amount <= 0) return new(0, 0, SpanKind.Point);
            if (amount >= 1) return new(_points.Length - 1, 0, SpanKind.Point);
            return Locate(amount);
        }

        internal Vector2f Evaluate(SampleLocation sample)
        {
            var points = _points;
            return sample.Kind switch
            {
                SpanKind.Point => points[sample.Index],
                SpanKind.Line => Vector2f.Lerp(points[sample.Index], points[sample.Index + 1], sample.Fraction),
                _ => Corner(sample.Index, sample.Before, sample.After).Evaluate(sample.Fraction)
            };
        }

        /// <summary>A point of the curve and a caller-supplied scalar, such as a layer, interpolated with the same fillet weights.</summary>
        internal (Vector2f Position, float Value) EvaluateWithAttribute(ReadOnlySpan<float> values, float amount)
        {
            if (values.Length != _points.Length) throw new ArgumentException("Provide one value per control point.", nameof(values));
            var sample = LocateSample(amount);
            return (Evaluate(sample), Interpolate(values, sample));
        }

        internal int SampleCapacity(int sections) => checked(Ensure.Positive(sections) + 1 + 3 * Math.Max(0, _points.Length - 2));

        internal ReadOnlySpan<float> SampleParameters(int sections, Span<float> buffer)
        {
            var count = 0;
            for (var i = 0; i <= sections; i++) buffer[count++] = i / (float)sections;
            if (Length > 1e-8f)
            {
                var distance = _distance;
                var trim = _trim;
                for (var i = 1; i < _points.Length - 1; i++)
                {
                    buffer[count++] = (distance[i] - trim[i]) / Length;
                    buffer[count++] = distance[i] / Length;
                    buffer[count++] = (distance[i] + trim[i]) / Length;
                }
            }
            var samples = buffer[..count];
            samples.Sort();
            var unique = 1;
            for (var i = 1; i < samples.Length; i++)
                if (!samples[i].Equals(samples[unique - 1])) samples[unique++] = samples[i];
            return samples[..unique];
        }
    }

    /// <summary>
    /// The curve through <paramref name="points"/>, measured into <paramref name="distance"/> and <paramref name="trim"/>:
    /// one entry of each per point. All three stay the caller's and must outlive the result.
    /// </summary>
    internal static Borrowed Borrow(ReadOnlySpan<Vector2f> points, float softness, Span<float> distance, Span<float> trim)
    {
        Validate(points, softness);
        Ensure.ThrowIf(distance.Length != points.Length || trim.Length != points.Length, "Provide one distance and one trim per point.", nameof(distance));
        Measure(points, softness, distance, trim);
        return new(points, distance, trim);
    }

    /// <summary>Each point's distance along the polyline, and how much of the spans beside it its fillet takes.</summary>
    private static void Measure(ReadOnlySpan<Vector2f> points, float softness, Span<float> distance, Span<float> trim)
    {
        distance.Clear();
        trim.Clear();
        for (var i = 1; i < points.Length; i++)
        {
            distance[i] = distance[i - 1] + Vector2f.Distance(points[i - 1], points[i]);
        }

        var scale = .48f * Realf.Clamp01(float.IsFinite(softness) ? softness : 0);
        for (var i = 1; i < points.Length - 1; i++)
        {
            trim[i] = scale * MathF.Min(distance[i] - distance[i - 1], distance[i + 1] - distance[i]);
        }
    }
}
