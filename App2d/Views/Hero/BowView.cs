using App2d.Core.Audio;
using App2d.Simulation.Player;
using App2d.Views.Audio;

namespace App2d.Views.Hero;

/// <summary>Plays the sounds of the player's weapons once per event: the bow's draw and release, a throw, and what lands.</summary>
public sealed class BowView(ISoundEffectSink2D<SoundEffect> sounds) : IDisposable
{
    private SoundEffectVoice2D _drawVoice;
    private bool _drawing;

    public void ApplyState(BowState state, IReadOnlyList<WorldEvent> occurrences)
    {
        for (var i = 0; i < occurrences.Count; i++)
        {
            switch (occurrences[i])
            {
                case ChargeCancelled cancelled: sounds.PlayAt(SoundEffect.BowRelax, cancelled.Position); break;
                case ArrowShot shot: sounds.PlayAt(SoundEffect.BowRelease, shot.Position); break;
                case WeaponThrown thrown: sounds.PlayAt(SoundEffect.SwordSwing, thrown.Position); break;
                case ShotLanded landed: sounds.PlayAt(landed.Pointed ? SoundEffect.ArrowImpact : SoundEffect.HammerImpact, landed.Position); break;
                case SwordImpact impact: sounds.PlayAt(SoundEffect.SwordHit, impact.Position); break;
            }
        }
        if (state.IsCharging)
        {
            if (!_drawing) _drawVoice = sounds.BeginAt(SoundEffect.BowDraw, state.LaunchPoint);
            _drawVoice.SetPosition(state.LaunchPoint);
        }
        else if (_drawing)
        {
            Suspend();
        }

        _drawing = state.IsCharging;
    }

    public void Suspend()
    {
        _drawVoice.Stop();
        _drawVoice = default;
        _drawing = false;
    }

    public void Reset() => Suspend();

    public void Dispose() => Suspend();
}
