using App2d.Core.Geometry.Curves;
using App2d.Core.Mathematics.Curves;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Timing;
using App2d.Core.Validation;

namespace App2d.Core.Physics.Motion;

/// <summary>
/// Repeating or one-shot translation composed from a geometric curve and a progress map.
/// Progress outside [0, 1] extends the curve along its endpoint tangents, within a loose sanity limit.
/// </summary>
public sealed class CurveMotion2D : IKinematicMotion2D
{
    private const double ProgressOvershootAllowance = .5d;
    private readonly ISampler _sampler;
    private readonly Similarity2D _pathPose;

    public CurveMotion2D(ICurve2D curve, double periodSeconds, ProgressMapd progress, Vector2f origin = default, bool repeat = true, float rotation = 0f)
    {
        Curve = Ensure.RequireNotNull(curve);
        _sampler = CreateSampler(curve);
        Progress = Ensure.RequireNotNull(progress);
        Ensure.ThrowIf(progress.IsContinuous == false, "Motion paths require a continuous progress map.", nameof(progress));
        PeriodSeconds = Ensure.Positive(periodSeconds);
        _pathPose = Similarity2D.FromRotation(rotation).WithTranslation(origin);
        Repeat = repeat;

        var beginning = EvaluateProgress(CheckedProgress(Progress.Evaluate(0d)));
        var ending = EvaluateProgress(CheckedProgress(Progress.Evaluate(1d)));
        Ensure.Finite(beginning);
        Ensure.Finite(ending);
        var tolerance = 0.001f + MathF.Max(beginning.Length(), ending.Length()) * 0.000001f;
        Ensure.ThrowIf(repeat && Vector2f.Distance(beginning, ending) > tolerance,
            "A repeating motion must return to its starting position.", nameof(progress));
    }

    public ICurve2D Curve { get; }
    public ProgressMapd Progress { get; }
    public double PeriodSeconds { get; }
    public Vector2f Origin => _pathPose.Translation;
    public bool Repeat { get; }

    public Vector2f Position(double seconds) => _pathPose.TransformPoint(EvaluateProgress(CheckedProgress(Progress.Evaluate(Phase(seconds)))));

    public Vector2f Velocity(double seconds)
    {
        var phase = Phase(seconds);
        if (!Repeat && seconds >= PeriodSeconds) return Vector2f.Zero;
        var progress = CheckedProgress(Progress.Evaluate(phase));
        var derivative = Progress.Derivative(phase);
        Ensure.Finite(derivative, nameof(Progress));
        return _pathPose.TransformDirection(_sampler.Derivative(progress)) * (float)(derivative / PeriodSeconds);
    }

    // Progress that overshoots [0, 1] runs straight along the endpoint tangent.
    private Vector2f EvaluateProgress(float progress) => _sampler.Evaluate(progress);

    private double Phase(double seconds)
    {
        return PlaybackClock.SampleTime(seconds, PeriodSeconds, Repeat ? PlaybackEndMode.Loop : PlaybackEndMode.Hold) / PeriodSeconds;
    }

    private static float CheckedProgress(double progress)
    {
        Ensure.InRange(progress, -ProgressOvershootAllowance, 1d + ProgressOvershootAllowance);
        return (float)progress;
    }

    private static ISampler CreateSampler(ICurve2D curve) => curve switch
    {
        LineSegmentCurve2D line => new TypedSampler<LineSegmentCurve2D>(line),
        PolylineCurve2D polyline => new TypedSampler<PolylineCurve2D>(polyline),
        RoundedPolylineCurve2D rounded => new TypedSampler<RoundedPolylineCurve2D>(rounded),
        Arc2D arc => new TypedSampler<Arc2D>(arc),
        QuadraticBezier2D quadratic => new TypedSampler<QuadraticBezier2D>(quadratic),
        CubicBezier2D cubic => new TypedSampler<CubicBezier2D>(cubic),
        BSpline2D spline => new TypedSampler<BSpline2D>(spline),
        _ => new TypedSampler<ICurve2D>(curve),
    };

    private interface ISampler
    {
        Vector2f Evaluate(float progress);
        Vector2f Derivative(float progress);
    }

    private sealed class TypedSampler<TCurve>(TCurve curve) : ISampler where TCurve : ICurve2D
    {
        private readonly Extrapolated<TCurve, Vector2f, float> _extended = curve.Ops.Extended().Source;
        public Vector2f Evaluate(float progress) => _extended.Evaluate(progress);
        public Vector2f Derivative(float progress) => _extended.Derivative(progress);
    }
}
