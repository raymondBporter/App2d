namespace App2d.Core.Collision.Filtering;

/// <summary>Early eligibility for an unordered pair. Implementations must give the same answer in either argument order.</summary>
public interface IPairFilter2D<in T>
    where T : class
{
    /// <summary>Whether <paramref name="item"/> can participate in any pair at all, checked before broad-phase queries.</summary>
    bool ShouldInclude(T item) => true;

    /// <summary>
    /// Whether <paramref name="item"/> can initiate a pair. At least one member of every accepted pair must return true.
    /// </summary>
    bool CanInitiate(T item) => true;

    bool ShouldTest(T first, T second);
}
