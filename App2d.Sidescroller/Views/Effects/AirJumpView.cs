using App2d.Core.Library.Effects;
using App2d.Core.Rendering;
using App2d.Core.Validation;

namespace App2d.Views.Effects;

/// <summary>Replays one air jump and samples the feet at the times requested by the artwork.</summary>
internal sealed class AirJumpView : IDisposable
{
    private readonly Scene2D _scene;
    private readonly RenderPass2D _pass;
    private readonly Vector2f[] _trail = new Vector2f[AirJumpArt.TrailTimes.Length];
    private Vector2f _origin, _previousFeet;
    private float _age;

    public AirJumpView(Scene2D scene)
    {
        _scene = scene;
        _pass = new RenderPass2D(renderer => AirJumpArt.Draw(renderer, _origin, _age, _trail)) { IsVisible = false };
        scene.Add(_pass, DrawLayers.Effects);
    }

    public void Present(Vector2f feet)
    {
        _origin = _previousFeet = feet;
        _age = 0;
        _trail.AsSpan().Fill(feet);
        _pass.IsVisible = true;
    }

    public void Advance(float dt, Vector2f feet)
    {
        Ensure.NonNegative(dt);
        if (!_pass.IsVisible) return;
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
    }

    public void Reset() => _pass.IsVisible = false;

    public void Dispose() => _scene.Remove(_pass);
}
