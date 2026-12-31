namespace App2d.Core.Library.Materials;

/// <summary>Reference mass is in game kilograms. Buoyancy is displaced water mass / body mass at full immersion.
/// Friction, conductivity and flammability are ratios. Temperature is in degrees Celsius.</summary>
public readonly record struct MaterialProfile(Material Kind, float Mass, float Friction, float Buoyancy,
    float Conductivity, float Temperature, float Flammability, float Durability)
{
    public float Weight => Mass * 9.81f;
    public float BuoyantAcceleration(float immersion) => Math.Clamp(immersion, 0, 1) * Buoyancy - 1;
    public MaterialProfile Scaled(float volume) => this with { Mass = Mass * Math.Clamp(volume, .01f, 1000) };
}
