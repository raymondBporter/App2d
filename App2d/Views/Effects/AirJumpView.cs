using App2d.Core.Library.Effects;
using App2d.Core.Rendering;
using App2d.Core.Validation;

namespace App2d.Views.Effects;

/// <summary>Replays one air jump and samples the feet at the times requested by the artwork.</summary>
internal sealed class AirJumpView : IDisposable
{
    private readonly Scene2D _scene;
    private readonly AirJumpArt _art = new();
    private readonly Vector2f[] _trail = new Vector2f[AirJumpArt.TrailTimes.Length];
    private Vector2f _origin, _previousFeet;
    private float _age;

    public AirJumpView(Scene2D scene)
    {
        _scene = scene;
        scene.Add(_art.Visuals, DrawLayers.Effects);
    }

    public void Present(Vector2f feet)
    {
        _origin = _previousFeet = feet;
        _age = 0;
        _trail.AsSpan().Fill(feet);
        _art.Visuals.IsVisible = true;
        _art.Sample(_origin, _age, _trail);
    }

    public void Advance(float dt, Vector2f feet)
    {
        Ensure.NonNegative(dt);
        if (!_art.Visuals.IsVisible) return;
        var previousAge = _age;
        _age += dt;
        if (_age >= AirJumpArt.Duration)
        {
            Reset();
            return;
        }

        // A single frame can cross multiple sample times.
        for (var i = 0; i < _trail.Length; i++)
        {
            var time = AirJumpArt.TrailTimes[i];
            if (previousAge < time && _age >= time)
                _trail[i] = Vector2f.Lerp(_previousFeet, feet, (time - previousAge) / dt);
        }
        _previousFeet = feet;
        _art.Sample(_origin, _age, _trail);
    }

    public void Reset() => _art.Visuals.IsVisible = false;

    public void Dispose() => _scene.Remove(_art.Visuals);
}
