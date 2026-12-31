using App2d.Core.Validation;

namespace App2d.Simulation.Combat;

public sealed class Health
{
    public Health(int maximum)
    {
        Ensure.Positive(maximum);

        BaseMaximum = Maximum = maximum;
        Current = maximum;
    }

    public int BaseMaximum { get; }
    public int Maximum { get; private set; }
    public int Current { get; private set; }
    public bool IsAlive => Current > 0;

    internal void SetMaximumReduction(float fraction)
    {
        Maximum = Math.Max(1, BaseMaximum - (int)MathF.Round(BaseMaximum * fraction));
        Current = Math.Min(Current, Maximum);
    }

    public int Heal(int amount)
    {
        Ensure.Positive(amount);
        if (!IsAlive)
        {
            return 0;
        }

        var restored = Math.Min(amount, Maximum - Current);
        Current += restored;
        return restored;
    }

    public bool Damage(int amount)
    {
        Ensure.Positive(amount);
        if (!IsAlive)
        {
            return false;
        }

        Current = Math.Max(0, Current - amount);
        return true;
    }

    public void Reset() => Current = Maximum;

    public void Reset(int current)
    {
        Ensure.InRange(current, 1, Maximum);

        Current = current;
    }
}
