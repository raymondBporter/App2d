using App2d.Core.Rendering;

namespace App2d.Core.Library.Effects;

/// <summary>A cloud under the launch point with wisps left along the initial lift, drawn directly onto any <see cref="ICanvas2D"/>.</summary>
public static class AirJumpArt
{
    public const float Duration = .42f;
    public static ReadOnlySpan<float> TrailTimes => [.02f, .045f, .07f];

    private const float CloudScale = .75f;
    private const float WispLifetime = .2f;
    private static readonly (Vector2f Offset, float Radius)[] Puffs =
    [
        (new(-19, -5), 10), (new(18, -5), 11), (new(-9, -2), 13), (new(9, -1), 12), (new(0, 0), 14)
    ];

    public static void Draw(ICanvas2D canvas, Vector2f origin, float age, ReadOnlySpan<Vector2f> trail)
    {
        if (age < 0f || age >= Duration) return;
        var position = origin - new Vector2f(0, 9 * CloudScale);
        var t = age / Duration;
        var spread = 1 + 1.5f * t;
        var size = CloudScale * (1 + .25f * MathF.Sin(t * MathF.PI)) * (1 - .65f * t * t);
        var alpha = (int)(235 * (1 - t) * (1 - t));
        var shadeColor = new Color4b(157, 185, 207, alpha);
        var fillColor = new Color4b(242, 249, 255, alpha);

        // Paint all shadows before the fills so overlapping lobes form one cloud.
        foreach (var puff in Puffs)
        {
            var center = position + new Vector2f(puff.Offset.X * spread, puff.Offset.Y - 24 * t) * CloudScale;
            canvas.DrawEllipse(center - new Vector2f(0, 2),
                new Vector2f(puff.Radius + 1.5f, puff.Radius * .65f + 1) * size, shadeColor);
        }

        foreach (var puff in Puffs)
        {
            var center = position + new Vector2f(puff.Offset.X * spread, puff.Offset.Y - 24 * t) * CloudScale;
            canvas.DrawEllipse(center,
                new Vector2f(puff.Radius, puff.Radius * .65f) * size, fillColor);
        }

        for (var group = 0; group < TrailTimes.Length && group < trail.Length; group++)
        {
            var wispAge = age - TrailTimes[group];
            if (wispAge < 0f || wispAge >= WispLifetime) continue;
            var progress = wispAge / WispLifetime;
            var radius = (7 - group * 1.2f) * (1 - .5f * progress);
            var wispColor = new Color4b(242, 249, 255, (int)((150 - group * 25) * (1 - progress) * (1 - progress)));
            for (var lobe = -1; lobe <= 1; lobe++)
            {
                var center = trail[group] - new Vector2f(0, 5) +
                    new Vector2f(lobe * radius * (.7f + progress), 30 * wispAge - 45 * wispAge * wispAge + (lobe == 0 ? 2 : 0));
                canvas.DrawEllipse(center, new Vector2f(radius, radius * .7f), wispColor);
            }
        }
    }
}
