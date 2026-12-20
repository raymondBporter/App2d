namespace App2d.Core.Rendering;

/// <summary>Blends vertex colors toward a tint while preserving opacity. Optional pulse rate is in radians per second.</summary>
public sealed record TintEffect2D(Color4b Tint, float Strength, float PulseDepth = 0, float PulseRate = 0) : MeshVertexEffect2D
{
    public override LayeredVertex Apply(LayeredVertex vertex, float time)
    {
        var pulse = PulseDepth == 0 ? 1f : 1f - PulseDepth + PulseDepth * (MathF.Sin(time * PulseRate) * .5f + .5f);
        var tint = Tint;
        tint.A = vertex.Color.A;
        return vertex with { Color = Color4b.Lerp(vertex.Color, tint, Strength * pulse) };
    }
}
