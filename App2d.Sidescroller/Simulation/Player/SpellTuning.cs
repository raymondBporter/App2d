using App2d.Core.Validation;

namespace App2d.Simulation.Player;

/// <summary>Shared by the session and its clients; casting art follows progress, not fixed clip lengths.</summary>
public sealed record SpellTuning : IValidatable
{
    void IValidatable.Validate() => Validate();

    public int MaximumEnergy { get; init; } = 90;
    public int StartingEnergy { get; init; } = 90;
    public float EnergyPerSecond { get; init; } = 10f;
    public float RayRange { get; init; } = 750f;
    public float RayHalfHeight { get; init; } = 96f;

    public int HealCost { get; init; } = 15;
    public float HealSeconds { get; init; } = 0.30f;
    public float HealFraction { get; init; } = 0.10f;

    public int FireballCost { get; init; } = 20;
    public float FireballSeconds { get; init; } = 0.38f;
    public int FireballDamage { get; init; } = 2;

    public int LightningCost { get; init; } = 25;
    public float LightningSeconds { get; init; } = 0.45f;
    public int LightningDamage { get; init; } = 3;

    public int GreaterHealCost { get; init; } = 30;
    public float GreaterHealSeconds { get; init; } = 0.50f;
    public float GreaterHealFraction { get; init; } = 0.20f;

    public int ExplodeCost { get; init; } = 30;
    public float ExplodeSeconds { get; init; } = 0.60f;
    public float ExplodeFuseSeconds { get; init; } = 1.50f;
    public int ExplodeDamage { get; init; } = 4;

    public int EnergyBoltCost { get; init; } = 30;
    public float EnergyBoltSeconds { get; init; } = 0.60f;
    public int EnergyBoltDamage { get; init; } = 3;

    public int FlamestrikeCost { get; init; } = 40;
    public float FlamestrikeSeconds { get; init; } = 0.66f;
    public int FlamestrikeDamage { get; init; } = 6;

    public int PoisonCost { get; init; } = 20;
    public float PoisonSeconds { get; init; } = 0.38f;
    public int PoisonTickDamage { get; init; } = 1;
    public float PoisonTickIntervalSeconds { get; init; } = 2.0f;
    public int PoisonTickCount { get; init; } = 8;

    public int MeteorSwarmCost { get; init; } = 45;
    public float MeteorSwarmSeconds { get; init; } = 0.70f;
    public int MeteorSwarmDamage { get; init; } = 3;
    public int MeteorSwarmCount { get; init; } = 5;
    public float MeteorSwarmRange { get; init; } = 340f;
    public float MeteorSwarmSpread { get; init; } = 150f;
    public float MeteorSwarmRadius { get; init; } = 68f;

    public int TelekinesisCost { get; init; } = 15;
    public float TelekinesisSeconds { get; init; } = .18f;
    public int TelekinesisDamage { get; init; } = 4;

    public int CurseCost { get; init; } = 20;
    public float CurseSeconds { get; init; } = .45f;
    public float CurseDuration { get; init; } = 20f;
    public float CurseReduction { get; init; } = .2f;

    public int MagicDartCost { get; init; } = 5;
    public float MagicDartSeconds { get; init; } = .15f;
    public int MagicDartDamage { get; init; } = 1;
    public float MagicDartInterruptChance { get; init; } = .5f;

    public SpellStats For(SpellId spell) => SpellCatalog.Get(spell).Stats(this);
    public int CostOf(SpellId spell) => For(spell).Cost;
    public float CastSecondsOf(SpellId spell) => For(spell).CastSeconds;
    public float HealFractionOf(SpellId spell) => For(spell).HealFraction;
    public int DamageOf(SpellId spell) => For(spell).Damage;

    public SpellTuning Validate()
    {
        Ensure.Positive(MaximumEnergy);
        Ensure.InRange(StartingEnergy, 0, MaximumEnergy);
        Ensure.NonNegative(EnergyPerSecond);
        Ensure.Positive(RayRange);
        Ensure.Positive(RayHalfHeight);

        Ensure.InRange(HealCost, 1, MaximumEnergy);
        Ensure.Positive(HealSeconds);
        Ensure.InRange(HealFraction, 0f, 1f, bounds: RangeBounds.OpenClosed);

        Ensure.InRange(FireballCost, 1, MaximumEnergy);
        Ensure.Positive(FireballSeconds);
        Ensure.Positive(FireballDamage);

        Ensure.InRange(LightningCost, 1, MaximumEnergy);
        Ensure.Positive(LightningSeconds);
        Ensure.Positive(LightningDamage);

        Ensure.InRange(GreaterHealCost, 1, MaximumEnergy);
        Ensure.Positive(GreaterHealSeconds);
        Ensure.InRange(GreaterHealFraction, 0f, 1f, bounds: RangeBounds.OpenClosed);

        Ensure.InRange(ExplodeCost, 1, MaximumEnergy);
        Ensure.Positive(ExplodeSeconds);
        Ensure.Positive(ExplodeFuseSeconds);
        Ensure.Positive(ExplodeDamage);

        Ensure.InRange(EnergyBoltCost, 1, MaximumEnergy);
        Ensure.Positive(EnergyBoltSeconds);
        Ensure.Positive(EnergyBoltDamage);

        Ensure.InRange(FlamestrikeCost, 1, MaximumEnergy);
        Ensure.Positive(FlamestrikeSeconds);
        Ensure.Positive(FlamestrikeDamage);

        Ensure.InRange(PoisonCost, 1, MaximumEnergy);
        Ensure.Positive(PoisonSeconds);
        Ensure.Positive(PoisonTickDamage);
        Ensure.Positive(PoisonTickIntervalSeconds);
        Ensure.Positive(PoisonTickCount);

        Ensure.InRange(MeteorSwarmCost, 1, MaximumEnergy);
        Ensure.Positive(MeteorSwarmSeconds);
        Ensure.Positive(MeteorSwarmDamage);
        Ensure.Positive(MeteorSwarmCount);
        Ensure.Positive(MeteorSwarmRange);
        Ensure.NonNegative(MeteorSwarmSpread);
        Ensure.Positive(MeteorSwarmRadius);

        Ensure.InRange(TelekinesisCost, 1, MaximumEnergy);
        Ensure.Positive(TelekinesisSeconds);
        Ensure.Positive(TelekinesisDamage);

        Ensure.InRange(CurseCost, 1, MaximumEnergy);
        Ensure.Positive(CurseSeconds);
        Ensure.Positive(CurseDuration);
        Ensure.InRange(CurseReduction, 0f, 1f, bounds: RangeBounds.OpenClosed);
        Ensure.InRange(MagicDartCost, 1, MaximumEnergy);
        Ensure.Positive(MagicDartSeconds);
        Ensure.Positive(MagicDartDamage);
        Ensure.InRange(MagicDartInterruptChance, 0f, 1f);

        return this;
    }
}
