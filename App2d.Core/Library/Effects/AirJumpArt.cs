using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;

namespace App2d.Core.Library.Effects;

/// <summary>A cloud under the launch point with wisps left along the initial lift. Each instance owns its reusable shapes.</summary>
public sealed class AirJumpArt
{
    public const float Duration = .42f;
    public static ReadOnlySpan<float> TrailTimes => [.02f, .045f, .07f];

    private const float CloudScale = .75f;
    private const float WispLifetime = .2f;
    private static readonly (Vector2f Offset, float Radius)[] Puffs =
    [
        (new(-19, -5), 10), (new(18, -5), 11), (new(-9, -2), 13), (new(9, -1), 12), (new(0, 0), 14)
    ];

    private readonly (WorldObject2D Shade, WorldObject2D Fill)[] _puffs = new (WorldObject2D, WorldObject2D)[Puffs.Length];
    private readonly WorldObject2D[] _wisps = new WorldObject2D[TrailTimes.Length * 3];
    public RenderGroup2D Visuals { get; } = new() { IsVisible = false };

    public AirJumpArt()
    {
        static WorldObject2D Lobe() => new(Circle2D.Create(1), new CloudInk());
        for (var i = 0; i < _puffs.Length; i++) _puffs[i] = (Lobe(), Lobe());
        // Paint all shadows before the fills so overlapping lobes form one cloud.
        foreach (var (shade, _) in _puffs) Visuals.Add(shade);
        foreach (var (_, fill) in _puffs) Visuals.Add(fill);
        for (var i = 0; i < _wisps.Length; i++) Visuals.Add(_wisps[i] = Lobe());
    }

    public void Sample(Vector2f origin, float age, ReadOnlySpan<Vector2f> trail)
    {
        var position = origin - new Vector2f(0, 9 * CloudScale);
        var t = age / Duration;
        var spread = 1 + 1.5f * t;
        var size = CloudScale * (1 + .25f * MathF.Sin(t * MathF.PI)) * (1 - .65f * t * t);
        var alpha = (int)(235 * (1 - t) * (1 - t));
        for (var i = 0; i < _puffs.Length; i++)
        {
            var (shade, fill) = _puffs[i];
            var center = position + new Vector2f(Puffs[i].Offset.X * spread, Puffs[i].Offset.Y - 24 * t) * CloudScale;
            shade.Position = center - new Vector2f(0, 2);
            fill.Position = center;
            shade.Scale = new Vector2f(Puffs[i].Radius + 1.5f, Puffs[i].Radius * .65f + 1) * size;
            fill.Scale = new Vector2f(Puffs[i].Radius, Puffs[i].Radius * .65f) * size;
            ((CloudInk)shade.Shader).BaseColor = new Color4b(157, 185, 207, alpha);
            ((CloudInk)fill.Shader).BaseColor = new Color4b(242, 249, 255, alpha);
        }
        for (var i = 0; i < _wisps.Length; i++)
        {
            var group = i / 3;
            var lobe = i % 3 - 1;
            var wispAge = age - TrailTimes[group];
            var wisp = _wisps[i];
            wisp.IsVisible = wispAge >= 0 && wispAge < WispLifetime;
            if (!wisp.IsVisible) continue;
            var progress = wispAge / WispLifetime;
            var radius = (7 - group * 1.2f) * (1 - .5f * progress);
            // Wisps inherit a little lift, then linger behind the departing feet.
            wisp.Position = trail[group] - new Vector2f(0, 5) + new Vector2f(lobe * radius * (.7f + progress), 30 * wispAge - 45 * wispAge * wispAge + (lobe == 0 ? 2 : 0));
            wisp.Scale = new Vector2f(radius, radius * .7f);
            ((CloudInk)wisp.Shader).BaseColor = new Color4b(242, 249, 255, (int)((150 - group * 25) * (1 - progress) * (1 - progress)));
        }
    }

    private sealed class CloudInk : IShader2D { public Color4b BaseColor { get; set; } }
}
