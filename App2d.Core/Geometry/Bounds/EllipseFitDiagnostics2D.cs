namespace App2d.Core.Geometry.Bounds;

/// <summary>Optional search counters. Excludes input normalization, final rounding and independent certification.</summary>
public sealed class EllipseFitDiagnostics2D
{
    public int Iterations { get; internal set; }
    public int PointScans { get; internal set; }
    public long PointEvaluations { get; internal set; }
    public long Candidates { get; internal set; }
    public long CubicSolves { get; internal set; }
    public int CircleCalls { get; internal set; }
    public int AwaySteps { get; internal set; }

    internal void Reset()
    {
        Iterations = PointScans = CircleCalls = AwaySteps = 0;
        PointEvaluations = Candidates = CubicSolves = 0;
    }

    internal void Scan(int count)
    {
        PointScans++;
        PointEvaluations += count;
    }
}
