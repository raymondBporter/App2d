using App2d.Core.Validation;

namespace App2d.Core.Collision.Filtering;

/// <summary>Callback-backed pair filter with optional per-item inclusion and initiator pre-filters.</summary>
public sealed class DelegatePairFilter2D<T>(
    Func<T, T, bool> shouldTest,
    Func<T, bool>? shouldInclude = null,
    Func<T, bool>? canInitiate = null) : IPairFilter2D<T>
    where T : class
{
    private readonly Func<T, T, bool> _shouldTest = Ensure.RequireNotNull(shouldTest);

    public bool ShouldInclude(T item) => shouldInclude?.Invoke(item) ?? true;
    public bool CanInitiate(T item) => canInitiate?.Invoke(item) ?? true;
    public bool ShouldTest(T first, T second) => _shouldTest(first, second);
}
