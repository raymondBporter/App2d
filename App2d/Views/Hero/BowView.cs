using App2d.Core.Audio;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Player;
using App2d.Views.Audio;

namespace App2d.Views.Hero;

/// <summary>Shows arrows in flight and plays draw, release and impact sounds once per event.</summary>
public sealed class BowView(Scene2D scene, TextureCache2D textures, ISoundEffectSink2D<SoundEffect> sounds) : IDisposable
{
    private readonly List<WorldObject2D> _arrows = [];
    private SoundEffectVoice2D _drawVoice;
    private bool _drawing;

    public void ApplyState(BowState state, IReadOnlyList<WorldEvent> occurrences)
    {
        for (var i = 0; i < occurrences.Count; i++)
        {
            switch (occurrences[i])
            {
                case ChargeCancelled cancelled: sounds.PlayAt(SoundEffect.BowRelax, cancelled.Position); break;
                case ArrowFired fired: sounds.PlayAt(SoundEffect.BowRelease, fired.Position); break;
                case BulletImpact impact: sounds.PlayAt(SoundEffect.ArrowImpact, impact.Position); break;
                case SwordImpact impact: sounds.PlayAt(SoundEffect.SwordHit, impact.Position); break;
                case RockThrown thrown: sounds.PlayAt(SoundEffect.SwordSwing, thrown.Position); break;
                case RockImpact impact: sounds.PlayAt(SoundEffect.HammerImpact, impact.Position); break;
            }
        }
        if (state.IsCharging)
        {
            if (!_drawing) _drawVoice = sounds.BeginAt(SoundEffect.BowDraw, state.MuzzlePosition);
            _drawVoice.SetPosition(state.MuzzlePosition);
        }
        else if (_drawing)
        {
            Suspend();
        }

        _drawing = state.IsCharging;

        var count = state.Projectiles.IsDefault ? 0 : state.Projectiles.Length;
        for (var i = 0; i < count; i++)
        {
            if (i == _arrows.Count)
            {
                var arrow = ArrowVisual.Create(textures, new(30f, 7f));
                scene.Add(arrow, DrawLayers.Shots);
                _arrows.Add(arrow);
            }
            var projectile = state.Projectiles[i];
            var visual = _arrows[i];
            visual.IsVisible = true;
            visual.Position = projectile.Position;
            visual.Rotation = projectile.Velocity.AngleRadians;
        }
        for (var i = count; i < _arrows.Count; i++) _arrows[i].IsVisible = false;
    }

    public void Suspend()
    {
        _drawVoice.Stop();
        _drawVoice = default;
        _drawing = false;
    }

    public void Reset()
    {
        Suspend();
        foreach (var arrow in _arrows) arrow.IsVisible = false;
    }

    public void Dispose()
    {
        Reset();
        foreach (var arrow in _arrows) scene.Remove(arrow);
        _arrows.Clear();
    }
}

internal static class ArrowVisual
{
    public static WorldObject2D Create(TextureCache2D textures, Vector2f size) =>
        new(AxisAlignedRectangle2D.FromSize(size), new SpriteShader2D(textures.Load("effects/bow/arrow.png")));
}
