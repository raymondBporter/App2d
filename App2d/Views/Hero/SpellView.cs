using App2d.Core.Audio;
using App2d.Core.Mathematics.Transforms;
using App2d.Rendering;
using App2d.Simulation.Player;
using App2d.Views.Audio;

namespace App2d.Views.Hero;

/// <summary>Deliberately simple cast art. All completion cues come from confirmed simulation events.</summary>
public sealed class SpellView(ISoundEffectSink2D<SoundEffect> sounds) : IDisposable
{
    private PlayerState _state;
    private SoundEffectVoice2D _healVoice;
    private bool _healing;
    private float _pulse, _cancel, _clock, _blastImpact;
    private Vector2f _pulsePosition;
    private Vector2f _impactPosition;

    public void Apply(PlayerState state, IReadOnlyList<WorldEvent> events)
    {
        _state = state;
        for (var i = 0; i < events.Count; i++)
        {
            switch (events[i])
            {
                case EnergyBlastFired fired:
                    sounds.PlayAt(SoundEffect.FireballLaunch, fired.Position);
                    break;
                case EnergyBlastImpact impact:
                    _blastImpact = .16f;
                    _impactPosition = impact.Position;
                    sounds.PlayAt(SoundEffect.FireballImpact, impact.Position);
                    break;
                case HealStarted:
                    StopHeal();
                    _healing = true;
                    _healVoice = sounds.BeginAt(SoundEffect.HealCharge, Center);
                    break;
                case HealCompleted completed:
                    StopHeal();
                    _pulse = .4f;
                    _pulsePosition = completed.Position + new Vector2f(0, 8);
                    sounds.PlayAt(SoundEffect.HealComplete, completed.Position);
                    break;
                case HealCancelled cancelled:
                    StopHeal();
                    _cancel = .18f;
                    sounds.PlayAt(SoundEffect.HealCancel, cancelled.Position);
                    break;
            }
        }
        if (!state.Spells.IsHealing)
        {
            StopHeal();
        }
        else if (!_healing)
        {
            _healing = true;
            _healVoice = sounds.BeginAt(SoundEffect.HealCharge, Center);
        }
        _healVoice.SetPosition(Center);
    }

    private Vector2f Center => _state.Pose.TransformPoint(new(7, 8));

    public void Advance(float dt)
    {
        _clock += dt;
        _pulse = Math.Max(0, _pulse - dt);
        _cancel = Math.Max(0, _cancel - dt);
        _blastImpact = Math.Max(0, _blastImpact - dt);
        if (_healing)
        {
            if (!_healVoice.IsPlaying)
            {
                _healVoice = sounds.BeginAt(SoundEffect.HealCharge, Center);
            }

            _healVoice.SetVolumeScale(.35f + .65f * _state.Spells.HealProgress, .02f);
        }
    }

    public void Draw(Renderer2D renderer)
    {
        var spells = _state.Spells;
        if (spells.IsCastingBlast)
        {
            var progress = spells.BlastProgress;
            var center = _state.Pose.TransformPoint(new(7 + 9 * progress, 8));
            DrawLightningOrb(renderer, Similarity2D.FromTranslation(center, _state.Facing < 0).WithScale(3 + 5 * progress));
            renderer.DrawWorldCircle(center, 16 - 7 * progress, new Color4b(132, 125, 255, 170), 1);
        }
        if (!spells.Blasts.IsDefaultOrEmpty)
        {
            foreach (var blast in spells.Blasts)
            {
                var direction = MathF.Sign(blast.Velocity.X);
                var tail = blast.Position - new Vector2f(direction * 17, 0);
                renderer.DrawWorldSegment(tail, blast.Position, new Color4b(114, 110, 255, 140), 4);
                DrawLightningOrb(renderer, Similarity2D.FromTranslation(blast.Position, direction < 0).WithScale(7));
            }
        }
        if (_blastImpact > 0)
        {
            var fade = _blastImpact / .16f;
            renderer.DrawWorldCircle(_impactPosition, float.Lerp(18, 6, fade), new Color4b(173, 198, 255, (int)(245 * fade)), 2);
        }
        if (_state.Spells.IsHealing)
        {
            var p = Realf.Clamp01(_state.Spells.HealProgress);
            var radius = float.Lerp(26, 10, p);
            renderer.DrawWorldCircle(Center, radius, new Color4b(93, 219, 255, 150), 1.5f);
            renderer.DrawWorldCircle(Center, 3 + p * 5, new Color4b(211, 250, 255, 230), 3f);
            for (var i = 0; i < 6; i++)
            {
                var angle = _clock * 4 + i * MathF.Tau / 6;
                var offset = Vector2f.FromPolar(radius, angle);
                renderer.DrawWorldCircle(Center + offset, 1.5f, new Color4b(179, 245, 255), 2f);
            }
        }
        if (_pulse > 0)
        {
            var p = 1 - _pulse / .4f;
            renderer.DrawWorldCircle(_pulsePosition, float.Lerp(10, 44, p), new Color4b(175, 250, 233, (int)(230 * (1 - p))), 3f);
        }
        if (_cancel > 0)
        {
            renderer.DrawWorldCircle(Center, 10 + (1 - _cancel / .18f) * 10,
                new Color4b(124, 177, 200, (int)(140 * _cancel / .18f)), 1f);
        }
    }

    private static void DrawLightningOrb(Renderer2D renderer, Similarity2D orb)
    {
        var center = orb.Translation;
        var radius = orb.Scale;
        renderer.DrawWorldCircle(center, radius + 1.5f, new Color4b(103, 102, 255, 120), 4);
        renderer.DrawWorldCircle(center, radius, new Color4b(131, 226, 255), 2);
        var white = new Color4b(243, 252, 255);
        Vector2f Point(float x, float y) => orb.TransformPoint(new(x, y));
        var corner = Point(-.36f, -.08f);
        var kink = Point(.32f, .12f);
        renderer.DrawWorldSegment(Point(.28f, .78f), corner, white, 2);
        renderer.DrawWorldSegment(corner, kink, white, 2);
        renderer.DrawWorldSegment(kink, Point(-.24f, -.8f), white, 2);
    }

    private void StopHeal()
    {
        _healVoice.Stop(.025f);
        _healVoice = default;
        _healing = false;
    }
    public void Reset()
    {
        StopHeal();
        _state = default;
        _pulse = _cancel = _blastImpact = 0;
    }
    public void Dispose() => Reset();
}
