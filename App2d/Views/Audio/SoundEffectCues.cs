using App2d.Core.Audio;
using System.Collections.Immutable;

namespace App2d.Views.Audio;

/// <summary>The game's sound table: which clips each <see cref="SoundEffect"/> plays, how loud, and how it carries.</summary>
public static class SoundEffectCues
{
    /// <summary>Attenuation for cues without their own: full volume within 96 world units, silent beyond 800.</summary>
    public static SoundFalloff2D DefaultFalloff { get; } = new(96f, 800f);

    public static ImmutableDictionary<SoundEffect, SoundCue2D> Cues { get; } = new Dictionary<SoundEffect, SoundCue2D>
    {
        [SoundEffect.PlayerFootstep] = SoundCue2D.Of(0.36f, "player-footstep-01", "player-footstep-02", "player-footstep-03", "player-footstep-04"),
        [SoundEffect.PlayerJump] = SoundCue2D.Of(0.62f, "player-jump"),
        [SoundEffect.PlayerLandSoft] = SoundCue2D.Of(0.48f, "player-land-soft"),
        [SoundEffect.PlayerLandHard] = SoundCue2D.Of(0.72f, "player-land-hard"),
        [SoundEffect.SwordSwing] = SoundCue2D.Of(0.60f, "sword-swing-01", "sword-swing-02"),
        [SoundEffect.SwordHit] = SoundCue2D.Of(0.75f, "sword-hit-01", "sword-hit-02", "sword-hit-03"),
        [SoundEffect.FireballLaunch] = SoundCue2D.Of(0.64f, "fireball-launch"),
        [SoundEffect.FireballImpact] = SoundCue2D.Of(0.70f, "fireball-impact"),
        [SoundEffect.PlayerHurt] = SoundCue2D.Of(0.80f, "player-hurt"),
        [SoundEffect.EnemyHurt] = SoundCue2D.Of(0.55f, "enemy-hurt-01", "enemy-hurt-02"),
        [SoundEffect.EnemyDeath] = SoundCue2D.Of(0.75f, "enemy-death"),
        [SoundEffect.HammerWindup] = SoundCue2D.Of(0.62f, "hammer-windup"),
        // The hammer is the one impact that should be heard from across the arena.
        [SoundEffect.HammerImpact] = SoundCue2D.Of(0.86f, "hammer-impact") with { Falloff = new(128f, 1200f) },
        [SoundEffect.PlayerRespawn] = SoundCue2D.Of(0.70f, "player-respawn"),
        [SoundEffect.GoalReached] = SoundCue2D.Of(0.82f, "goal-reached"),
        // A sustained charge must hold its pitch or it warbles.
        [SoundEffect.BowDraw] = SoundCue2D.Of(0.45f, "bow-draw") with { PitchJitter = false },
        [SoundEffect.BowRelease] = SoundCue2D.Of(0.72f, "bow-release"),
        [SoundEffect.BowRelax] = SoundCue2D.Of(0.34f, "player-land-soft"),
        [SoundEffect.ArrowImpact] = SoundCue2D.Of(0.5f, "sword-hit-03"),
        [SoundEffect.HealCharge] = SoundCue2D.Of(0.3f, "heal-charge"),
        [SoundEffect.HealComplete] = SoundCue2D.Of(0.55f, "heal-complete"),
        [SoundEffect.HealCancel] = SoundCue2D.Of(0.25f, "heal-cancel")
    }.ToImmutableDictionary();

    /// <summary>Attenuation for a cue played at a position.</summary>
    public static SoundFalloff2D Falloff(SoundEffect effect) => Cues.TryGetValue(effect, out var cue) && cue.Falloff is { } falloff ? falloff : DefaultFalloff;
}
