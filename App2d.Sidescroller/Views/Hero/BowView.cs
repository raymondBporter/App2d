using App2d.Core.Audio;
using App2d.Simulation.Player;
using App2d.Views.Audio;

namespace App2d.Views.Hero;

/// <summary>Plays the sounds of the player's weapons once per event from each weapon's <see cref="WeaponSounds"/> profile.</summary>
public sealed class BowView(ISoundEffectSink2D<SoundEffect> sounds) : IDisposable
{
    private SoundEffectVoice2D _drawVoice;
    private SoundEffect _activeDrawEffect = SoundEffect.BowDraw;
    private bool _drawing;

    private static WeaponSounds SoundsFor(WeaponId weapon) =>
        !weapon.IsNone && WeaponCatalog.IsKnown(weapon) ? WeaponCatalog.Get(weapon).Sounds : default;

    public void ApplyState(BowState state, IReadOnlyList<WorldEvent> occurrences)
    {
        for (var i = 0; i < occurrences.Count; i++)
        {
            switch (occurrences[i])
            {
                case ChargeCancelled cancelled:
                    sounds.PlayAt(SoundsFor(cancelled.Weapon).CancelDraw ?? SoundEffect.BowRelax, cancelled.Position);
                    break;
                case ArrowShot shot:
                    sounds.PlayAt(SoundsFor(shot.Weapon).Release ?? SoundEffect.BowRelease, shot.Position);
                    break;
                case WeaponThrown thrown:
                    sounds.PlayAt(SoundsFor(thrown.Weapon).Release ?? SoundEffect.SwordSwing, thrown.Position);
                    break;
                case ShotLanded landed:
                    var projectileImpact = SoundsFor(landed.Weapon).ProjectileImpact
                        ?? (landed.Pointed ? SoundEffect.ArrowImpact : SoundEffect.HammerImpact);
                    sounds.PlayAt(projectileImpact, landed.Position);
                    break;
                case SwordImpact impact:
                    sounds.PlayAt(SoundsFor(impact.Weapon).Hit ?? SoundEffect.SwordHit, impact.Position);
                    break;
            }
        }
        if (state.IsCharging)
        {
            var drawEffect = SoundsFor(state.Weapon).Draw ?? SoundEffect.BowDraw;
            if (!_drawing || _activeDrawEffect != drawEffect)
            {
                if (_drawing) Suspend();
                _activeDrawEffect = drawEffect;
                _drawVoice = sounds.BeginAt(drawEffect, state.LaunchPoint);
            }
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
