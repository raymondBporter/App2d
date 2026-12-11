using App2d.Core.Mathematics.Transforms;
using App2d.Core.Validation;

namespace App2d.Core.Rendering;

/// <summary>Displaces existing vertices along a direction as a sine wave passes across the artwork.</summary>
/// <param name="Amplitude">Maximum signed displacement in artwork-local units.</param>
/// <param name="SpatialFrequency">Phase change in radians per local unit along X and Y.</param>
/// <param name="TemporalFrequency">Phase change in radians per second.</param>
/// <param name="Phase">Initial phase at the origin in radians.</param>
public sealed record WaveEffect2D(Vector2f Amplitude, Vector2f SpatialFrequency, float TemporalFrequency, float Phase = 0) : VertexEffect2D
{
    public override Vector2f Deform(Vector2f point, float time) =>
        point + Amplitude * MathF.Sin(point.Dot(SpatialFrequency) + TemporalFrequency * time + Phase);

    public override RenderEffect2D Transformed(Similarity2D transform)
    {
        // Amplitude is a distance; frequency counts radians per distance.
        var frequency = transform.TransformDirection(SpatialFrequency / transform.Scale) / transform.Scale;
        return this with
        {
            Amplitude = transform.TransformDirection(Amplitude),
            SpatialFrequency = frequency,
            Phase = Phase - transform.Translation.Dot(frequency)
        };
    }

    public override void Validate()
    {
        Ensure.Finite(Amplitude);
        Ensure.Finite(SpatialFrequency);
        Ensure.Finite(TemporalFrequency);
        Ensure.Finite(Phase);
    }
}
