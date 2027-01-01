using App2d.Core;
using App2d.Core.Audio;
using App2d.Core.Rendering;
using App2d.Simulation.Enemies;
using App2d.Simulation.Player;
using App2d.Views.Audio;
using App2d.Views.Spells;

namespace App2d.Views.Hero;

/// <summary>Coordinates spell cues, visual timing and draw order for all casters.</summary>
public sealed class SpellView(ISoundEffectSink2D<SoundEffect> sounds, Enemies? enemies = null) : IDisposable
{
    private readonly SpellAudio _audio = new(sounds);
    private readonly CastView _cast = new();
    private readonly SpellProjectileView _projectiles = new();
    private readonly SpellImpactView _impacts = new();
    private PlayerState _state = PlayerState.Empty;
    private const float GrabMissSeconds = .22f;
    private float _grabMiss;
    private float _clock;

    private Vector2f Center => _state.Pose.TransformPoint(new(7, 8));

    public void Apply(PlayerState state, IReadOnlyList<WorldEvent> events)
    {
        _state = state;
        _audio.Apply(state.Spells, Center, events);
        for (var i = 0; i < events.Count; i++)
        {
            var cue = events[i];
            if (cue is RockGrabMissed) _grabMiss = GrabMissSeconds;
            _cast.Apply(cue);
            _projectiles.Apply(cue);
            _impacts.Apply(cue);
        }
    }

    public void Advance(float dt)
    {
        _clock += dt;
        _grabMiss = Math.Max(0, _grabMiss - dt);
        _cast.Advance(dt);
        _projectiles.Advance(dt);
        _impacts.Advance(dt);
        _audio.Advance();
    }

    public void Draw(ICanvas2D canvas)
    {
        CastView.DrawCharge(canvas, _state, _clock);
        TelekinesisView.Draw(canvas, _state.Spells, Center, _clock, _grabMiss / GrabMissSeconds);
        if (enemies is not null)
        {
            foreach (var mage in enemies.Casters)
            {
                if (!mage.IsEnabled) continue;
                var spells = mage.Spells;
                if (spells.IsCasting) CastView.DrawCharge(canvas, spells, mage.CastingHand, mage.FacingLeft, _clock);
                SpellProjectileView.DrawFlights(canvas, spells);
            }
        }
        _projectiles.Draw(canvas, _state.Spells);
        _impacts.Draw(canvas, _clock);
        _projectiles.DrawMeteors(canvas);
        _cast.DrawHealing(canvas, _state.Spells, Center, _clock);
    }

    public float BurnHeatOn(EntityId2D target) => _impacts.BurnHeatOn(target, _state.Spells);

    public void Reset()
    {
        _audio.Reset();
        _cast.Reset();
        _projectiles.Reset();
        _impacts.Reset();
        _state = PlayerState.Empty;
        _grabMiss = 0;
        _clock = 0;
    }

    public void Dispose() => Reset();
}
