using App2d.Core.Audio;
using App2d.Simulation.Player;

namespace App2d.Views.Audio;

/// <summary>Plays confirmed spell cues and keeps a healing voice attached to the caster.</summary>
internal sealed class SpellAudio(ISoundEffectSink2D<SoundEffect> sounds)
{
    private SoundEffectVoice2D _healVoice;
    private bool _healing;
    private Vector2f _center;
    private float _progress;

    public void Apply(SpellState spells, Vector2f center, IReadOnlyList<WorldEvent> events)
    {
        _center = center;
        _progress = spells.HealProgress;
        for (var i = 0; i < events.Count; i++)
        {
            if (events[i] is not WeaponEvent cue) continue;
            if (cue is HealStarted or HealCompleted or HealCancelled) Reset();
            if (cue is HealStarted) StartHeal();

            SoundEffect? effect = cue switch
            {
                RockThrown => SoundEffect.SwordSwing,
                CurseFired or MagicDartFired => SoundEffect.FireballLaunch,
                CurseImpact or MagicDartImpact => SoundEffect.FireballImpact,
                RockShattered => SoundEffect.HammerImpact,
                EnergyBoltFired or FireballFired or ExplodeFired or MeteorSwarmCast => SoundEffect.FireballLaunch,
                EnergyBoltImpact or FireballImpact or ExplodeDetonated or FlamestrikeHit or MeteorImpact => SoundEffect.FireballImpact,
                LightningStruck strike => strike.TargetId.IsValid ? SoundEffect.HammerImpact : SoundEffect.FireballImpact,
                PoisonCast poison => poison.TargetId.IsValid ? SoundEffect.HealComplete : SoundEffect.HealCancel,
                HealCompleted => SoundEffect.HealComplete,
                HealCancelled => SoundEffect.HealCancel,
                _ => null
            };
            if (effect is { } sound) sounds.PlayAt(sound, cue.Position);
        }

        if (!spells.IsHealing) Reset();
        else if (!_healing) StartHeal();
        _healVoice.SetPosition(center);
    }

    private void StartHeal()
    {
        _healing = true;
        _healVoice = sounds.BeginAt(SoundEffect.HealCharge, _center);
    }

    public void Advance()
    {
        if (!_healing) return;
        if (!_healVoice.IsPlaying) StartHeal();
        _healVoice.SetVolumeScale(.35f + .65f * _progress, .02f);
    }

    public void Reset()
    {
        _healVoice.Stop(.025f);
        _healVoice = default;
        _healing = false;
    }
}
