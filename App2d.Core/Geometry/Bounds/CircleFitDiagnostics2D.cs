using System.Diagnostics;

namespace App2d.Core.Geometry.Bounds;

/// <summary>Optional per-call measurements. Reusing an instance resets it on the next fit.</summary>
public sealed class CircleFitDiagnostics2D
{
    public CircleSolverWork2D SeedWork { get; } = new();
    public CircleSolverWork2D SolverWork { get; } = new();
    public long DirectionalEvaluations { get; internal set; }
    public int SeedCount { get; internal set; }
    public int PrefixCount { get; internal set; }
    public int ActiveCount { get; internal set; }
    public int ActiveRounds { get; internal set; }
    public bool ActiveFallback { get; internal set; }
    public TimeSpan ActiveScanTime { get; internal set; }
    /// <summary>All verification evaluations, including any initial probes.</summary>
    public long VerificationIterations { get; internal set; }
    public int ProbeIterations { get; internal set; }
    public int SampleCount { get; internal set; }
    public int SampleSurvivors { get; internal set; }
    public bool FilterSkipped { get; internal set; }
    public bool SeedOptimal { get; internal set; }
    public bool FullSolverInvoked { get; internal set; }
    public int UpperBoundEvaluations { get; internal set; }
    public int RejectionIterations { get; internal set; }
    public int RejectedCount { get; internal set; }
    public int SurvivorCount { get; internal set; }
    public double? LowerRadius { get; internal set; }
    public double? UpperRadius { get; internal set; }
    public double? RejectionRadius { get; internal set; }
    public int NumericalFailures { get; internal set; }
    // A repeated active index is a numerical fallback. An ordinary round cap is not.
    public int NumericalFallbacks { get; internal set; }

    public TimeSpan TotalTime { get; private set; }
    public long AllocatedBytes { get; private set; }
    /// <summary>Directional extrema and the initial support search, excluding subsequent active rounds.</summary>
    public TimeSpan SeedTime { get; internal set; }
    public TimeSpan VerificationTime { get; internal set; }
    public TimeSpan SampleTime { get; internal set; }
    public TimeSpan UpperBoundTime { get; internal set; }
    public TimeSpan RejectionTime { get; internal set; }
    public TimeSpan ShuffleTime => SeedWork.ShuffleTime + SolverWork.ShuffleTime;
    public TimeSpan SolverTime => SeedWork.SolverTime + SolverWork.SolverTime;

    private long _start;
    private long _allocated;

    internal void Begin()
    {
        SeedWork.Reset();
        SolverWork.Reset();
        DirectionalEvaluations = 0;
        PrefixCount = ActiveCount = ActiveRounds = 0;
        ActiveFallback = false;
        ActiveScanTime = default;
        SeedCount = UpperBoundEvaluations = RejectionIterations = 0;
        VerificationIterations = 0;
        ProbeIterations = SampleCount = SampleSurvivors = 0;
        FilterSkipped = false;
        RejectedCount = SurvivorCount = NumericalFailures = NumericalFallbacks = 0;
        SeedOptimal = FullSolverInvoked = false;
        LowerRadius = UpperRadius = RejectionRadius = null;
        SeedTime = VerificationTime = SampleTime = UpperBoundTime = RejectionTime = default;
        _allocated = GC.GetAllocatedBytesForCurrentThread();
        _start = Stopwatch.GetTimestamp();
    }

    internal void End()
    {
        TotalTime = Stopwatch.GetElapsedTime(_start);
        AllocatedBytes = GC.GetAllocatedBytesForCurrentThread() - _allocated;
    }
}

/// <summary>Work across the small subset solves or the incremental solver.</summary>
public sealed class CircleSolverWork2D
{
    public long OuterIterations { get; internal set; }
    public long OuterRebuilds { get; internal set; }
    public long MiddleIterations { get; internal set; }
    public long MiddleRebuilds { get; internal set; }
    public long InnerIterations { get; internal set; }
    public long Evaluations => OuterIterations + MiddleIterations + InnerIterations;
    public long DiameterConstructions { get; internal set; }
    public long CircumcircleConstructions { get; internal set; }
    public long ParameterUpdates { get; internal set; }
    public long LinearDivisions => ParameterUpdates;
    public TimeSpan ShuffleTime { get; internal set; }
    public TimeSpan SolverTime { get; internal set; }

    internal void Reset()
    {
        OuterIterations = OuterRebuilds = MiddleIterations = MiddleRebuilds = InnerIterations = 0;
        DiameterConstructions = CircumcircleConstructions = ParameterUpdates = 0;
        ShuffleTime = SolverTime = default;
    }
}
