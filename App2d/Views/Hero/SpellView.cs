using App2d.Core;
using App2d.Core.Audio;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Player;
using App2d.Views.Audio;

namespace App2d.Views.Hero;

/// <summary>Deliberately simple untextured cast art. All completion cues come from confirmed simulation events.</summary>
public sealed class SpellView(ISoundEffectSink2D<SoundEffect> sounds) : IDisposable
{
    private const float ExplosionSeconds = .42f;
    private const float FizzleSeconds = .16f;
    private const float BoltImpactSeconds = .16f;
    private const float FireballImpactSeconds = .20f;
    private const float LightningHitSeconds = .28f;
    private const float LightningMissSeconds = .18f;
    private const float FlamestrikePillarSeconds = .55f;
    private const float FlamestrikeBurnSeconds = .75f;
    private const float FlamestrikeMissSeconds = .18f;
    private const float PoisonHitBurstSeconds = .34f;
    private const float PoisonMissBurstSeconds = .18f;
    private const float SkyRiftSeconds = .55f;
    private const float MeteorBlastSeconds = .46f;
    private const float SkyDropHeight = 460f;
    private const float PillarHeight = 135f;

    private static readonly Circle2D Disk = Circle2D.Create(1);
    private readonly record struct FireBurst(Vector2f Position, EntityId2D Target, float Remaining);
    private readonly record struct LightningBolt(Vector2f Position, EntityId2D Target, float Remaining, float Duration, int Seed);
    private readonly record struct FlamePillar(Vector2f GroundPosition, Vector2f Position, EntityId2D Target, float Remaining, float Duration, float BurnRemaining);
    private readonly record struct PoisonBurst(Vector2f Position, bool IsHit, float Remaining, float Duration);
    private readonly record struct SkyRift(Vector2f Position, float Remaining);
    private readonly record struct MeteorBlast(Vector2f Position, float Remaining);

    private readonly List<FireBurst> _fireBursts = [];
    private readonly List<LightningBolt> _lightningBolts = [];
    private readonly List<FlamePillar> _flamePillars = [];
    private readonly List<PoisonBurst> _poisonBursts = [];
    private readonly List<SkyRift> _skyRifts = [];
    private readonly List<MeteorBlast> _meteorBlasts = [];
    private PlayerState _state;
    private SoundEffectVoice2D _healVoice;
    private bool _healing;
    private SpellId _healSpell = SpellId.GreaterHeal;
    private SpellId _pulseSpell = SpellId.GreaterHeal;
    private int _boltSeed;
    private float _pulse, _cancel, _clock, _boltImpact, _fireballImpact;
    private Vector2f _pulsePosition;
    private Vector2f _boltImpactPosition;
    private Vector2f _fireballImpactPosition;

    public void Apply(PlayerState state, IReadOnlyList<WorldEvent> events)
    {
        _state = state;
        for (var i = 0; i < events.Count; i++)
        {
            switch (events[i])
            {
                case EnergyBoltFired fired:
                    sounds.PlayAt(SoundEffect.FireballLaunch, fired.Position);
                    break;
                case EnergyBoltImpact impact:
                    _boltImpact = BoltImpactSeconds;
                    _boltImpactPosition = impact.Position;
                    sounds.PlayAt(SoundEffect.FireballImpact, impact.Position);
                    break;
                case FireballFired fired:
                    sounds.PlayAt(SoundEffect.FireballLaunch, fired.Position);
                    break;
                case FireballImpact impact:
                    _fireballImpact = FireballImpactSeconds;
                    _fireballImpactPosition = impact.Position;
                    sounds.PlayAt(SoundEffect.FireballImpact, impact.Position);
                    break;
                case ExplodeFired fired:
                    sounds.PlayAt(SoundEffect.FireballLaunch, fired.Position);
                    break;
                case ExplodeFizzled fizzle:
                    _fireBursts.Add(new(fizzle.Position, default, FizzleSeconds));
                    break;
                case ExplodeDetonated detonation:
                    _fireBursts.Add(new(detonation.Position, detonation.TargetId, ExplosionSeconds));
                    sounds.PlayAt(SoundEffect.FireballImpact, detonation.Position);
                    break;
                case LightningStruck struck:
                    var isHit = struck.TargetId.IsValid;
                    var duration = isHit ? LightningHitSeconds : LightningMissSeconds;
                    _lightningBolts.Add(new(struck.Position, struck.TargetId, duration, duration, ++_boltSeed));
                    sounds.PlayAt(isHit ? SoundEffect.HammerImpact : SoundEffect.FireballImpact, struck.Position);
                    break;
                case FlamestrikeHit hit:
                    if (hit.TargetId.IsValid)
                    {
                        _flamePillars.Add(new(hit.GroundPosition, hit.Position, hit.TargetId, FlamestrikePillarSeconds, FlamestrikePillarSeconds, FlamestrikeBurnSeconds));
                    }
                    else
                    {
                        _flamePillars.Add(new(hit.Position, hit.Position, default, FlamestrikeMissSeconds, FlamestrikeMissSeconds, 0f));
                    }
                    sounds.PlayAt(SoundEffect.FireballImpact, hit.Position);
                    break;
                case PoisonCast poison:
                    var poisonHit = poison.TargetId.IsValid;
                    var poisonDuration = poisonHit ? PoisonHitBurstSeconds : PoisonMissBurstSeconds;
                    _poisonBursts.Add(new(poison.Position, poisonHit, poisonDuration, poisonDuration));
                    sounds.PlayAt(poisonHit ? SoundEffect.HealComplete : SoundEffect.HealCancel, poison.Position);
                    break;
                case MeteorSwarmCast swarm:
                    _skyRifts.Add(new(swarm.SkyOrigin, SkyRiftSeconds));
                    sounds.PlayAt(SoundEffect.FireballLaunch, swarm.Position);
                    break;
                case MeteorImpact meteor:
                    _meteorBlasts.Add(new(meteor.Position, MeteorBlastSeconds));
                    sounds.PlayAt(SoundEffect.FireballImpact, meteor.Position);
                    break;
                case HealStarted started:
                    StopHeal();
                    _healing = true;
                    _healSpell = started.Spell;
                    _healVoice = sounds.BeginAt(SoundEffect.HealCharge, Center);
                    break;
                case HealCompleted completed:
                    StopHeal();
                    _pulseSpell = completed.Spell;
                    _pulse = completed.Spell == SpellId.Heal ? .28f : .4f;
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
            _healSpell = state.Spells.ActiveSpell;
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
        _boltImpact = Math.Max(0, _boltImpact - dt);
        _fireballImpact = Math.Max(0, _fireballImpact - dt);

        for (var i = _fireBursts.Count - 1; i >= 0; i--)
        {
            var burst = _fireBursts[i];
            if (burst.Remaining <= dt) _fireBursts.RemoveAt(i);
            else _fireBursts[i] = burst with { Remaining = burst.Remaining - dt };
        }
        for (var i = _lightningBolts.Count - 1; i >= 0; i--)
        {
            var bolt = _lightningBolts[i];
            if (bolt.Remaining <= dt) _lightningBolts.RemoveAt(i);
            else _lightningBolts[i] = bolt with { Remaining = bolt.Remaining - dt };
        }
        for (var i = _flamePillars.Count - 1; i >= 0; i--)
        {
            var pillar = _flamePillars[i];
            var remaining = Math.Max(0f, pillar.Remaining - dt);
            var burn = Math.Max(0f, pillar.BurnRemaining - dt);
            if (remaining <= 0f && burn <= 0f) _flamePillars.RemoveAt(i);
            else _flamePillars[i] = pillar with { Remaining = remaining, BurnRemaining = burn };
        }
        for (var i = _poisonBursts.Count - 1; i >= 0; i--)
        {
            var burst = _poisonBursts[i];
            if (burst.Remaining <= dt) _poisonBursts.RemoveAt(i);
            else _poisonBursts[i] = burst with { Remaining = burst.Remaining - dt };
        }
        for (var i = _skyRifts.Count - 1; i >= 0; i--)
        {
            var rift = _skyRifts[i];
            if (rift.Remaining <= dt) _skyRifts.RemoveAt(i);
            else _skyRifts[i] = rift with { Remaining = rift.Remaining - dt };
        }
        for (var i = _meteorBlasts.Count - 1; i >= 0; i--)
        {
            var blast = _meteorBlasts[i];
            if (blast.Remaining <= dt) _meteorBlasts.RemoveAt(i);
            else _meteorBlasts[i] = blast with { Remaining = blast.Remaining - dt };
        }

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

        if (spells.CastProgress > 0 && spells.ActiveSpell != SpellId.None && !SpellCatalog.IsSelfCast(spells.ActiveSpell))
        {
            DrawActiveCast(renderer, spells.ActiveSpell, spells.CastProgress);
        }

        if (!spells.EnergyBolts.IsDefaultOrEmpty)
        {
            foreach (var bolt in spells.EnergyBolts)
            {
                var direction = MathF.Sign(bolt.Velocity.X);
                var tail = bolt.Position - new Vector2f(direction * 17, 0);
                renderer.DrawWorldSegment(tail, bolt.Position, new Color4b(114, 110, 255, 140), 4);
                DrawLightningOrb(renderer, Similarity2D.FromTranslation(bolt.Position, direction < 0).WithScale(7));
            }
        }
        if (_boltImpact > 0)
        {
            var fade = _boltImpact / BoltImpactSeconds;
            renderer.DrawWorldCircle(_boltImpactPosition, float.Lerp(18, 6, fade), new Color4b(173, 198, 255, (int)(245 * fade)), 2);
        }

        if (!spells.Fireballs.IsDefaultOrEmpty)
        {
            foreach (var fireball in spells.Fireballs)
            {
                var direction = MathF.Sign(fireball.Velocity.X);
                var tail = fireball.Position - new Vector2f(direction * 14, 0);
                renderer.DrawWorldSegment(tail, fireball.Position, new Color4b(255, 148, 56, 185), 3.5f);
                DrawEmber(renderer, fireball.Position, 5.5f);
            }
        }
        if (_fireballImpact > 0)
        {
            var fade = _fireballImpact / FireballImpactSeconds;
            DrawDisk(renderer, _fireballImpactPosition, float.Lerp(14, 4, fade), new Color4b(255, 110, 32, (int)(210 * fade)));
            renderer.DrawWorldCircle(_fireballImpactPosition, float.Lerp(22, 6, fade), new Color4b(255, 206, 92, (int)(240 * fade)), 2);
        }

        DrawExplodeEffects(renderer, spells);
        DrawLightningBolts(renderer);
        DrawFlamePillars(renderer);
        DrawPoisonBursts(renderer);
        DrawMeteorEffects(renderer, spells);

        if (spells.IsHealing)
        {
            var isSmall = _healSpell == SpellId.Heal;
            var p = Realf.Clamp01(spells.HealProgress);
            var radius = isSmall ? float.Lerp(20, 8, p) : float.Lerp(26, 10, p);
            var ringColor = isSmall ? new Color4b(110, 240, 175, 160) : new Color4b(93, 219, 255, 150);
            var coreColor = isSmall ? new Color4b(215, 255, 232, 235) : new Color4b(211, 250, 255, 230);
            var sparkColor = isSmall ? new Color4b(165, 250, 205) : new Color4b(179, 245, 255);
            var count = isSmall ? 4 : 6;
            renderer.DrawWorldCircle(Center, radius, ringColor, 1.5f);
            renderer.DrawWorldCircle(Center, 3 + p * 5, coreColor, 3f);
            for (var i = 0; i < count; i++)
            {
                var angle = _clock * (isSmall ? 5.5f : 4f) + i * MathF.Tau / count;
                var offset = Vector2f.FromPolar(radius, angle);
                renderer.DrawWorldCircle(Center + offset, 1.5f, sparkColor, 2f);
            }
        }
        if (_pulse > 0)
        {
            var isSmall = _pulseSpell == SpellId.Heal;
            var duration = isSmall ? .28f : .4f;
            var p = 1 - _pulse / duration;
            var color = isSmall
                ? new Color4b(145, 248, 198, (int)(230 * (1 - p)))
                : new Color4b(175, 250, 233, (int)(230 * (1 - p)));
            renderer.DrawWorldCircle(_pulsePosition, isSmall ? float.Lerp(8, 32, p) : float.Lerp(10, 44, p), color, 3f);
        }
        if (_cancel > 0)
        {
            renderer.DrawWorldCircle(Center, 10 + (1 - _cancel / .18f) * 10,
                new Color4b(124, 177, 200, (int)(140 * _cancel / .18f)), 1f);
        }
    }

    public float BurnHeatOn(EntityId2D target)
    {
        var heat = 0f;
        var charges = _state.Spells.ExplodeCharges;
        if (!charges.IsDefaultOrEmpty)
        {
            foreach (var charge in charges)
                if (charge.TargetId == target) heat = MathF.Max(heat, .24f + .52f * charge.FuseProgress);
        }
        foreach (var burst in _fireBursts)
            if (burst.Target == target) heat = MathF.Max(heat, burst.Remaining / ExplosionSeconds);
        foreach (var pillar in _flamePillars)
        {
            if (pillar.Target == target && pillar.BurnRemaining > 0f)
                heat = MathF.Max(heat, .85f * (pillar.BurnRemaining / FlamestrikeBurnSeconds));
        }

        return heat;
    }

    private void DrawActiveCast(Renderer2D renderer, SpellId spell, float progress)
    {
        var center = _state.Pose.TransformPoint(new(7 + 9 * progress, 8));
        switch (spell)
        {
            case SpellId.EnergyBolt:
                DrawLightningOrb(renderer, Similarity2D.FromTranslation(center, _state.Facing < 0).WithScale(3 + 5 * progress));
                renderer.DrawWorldCircle(center, 16 - 7 * progress, new Color4b(132, 125, 255, 170), 1);
                break;
            case SpellId.Fireball:
                DrawEmber(renderer, center, 2.5f + 4f * progress);
                renderer.DrawWorldCircle(center, 14 - 6 * progress, new Color4b(255, 164, 58, 170), 1.2f);
                break;
            case SpellId.Explode:
                DrawEmber(renderer, center, 3 + 5 * progress);
                break;
            case SpellId.Lightning:
                DrawLightningOrb(renderer, Similarity2D.FromTranslation(center, _state.Facing < 0).WithScale(3 + 4.5f * progress));
                for (var i = 0; i < 3; i++)
                {
                    var angle = _clock * 14f + i * MathF.Tau / 3f;
                    var a = center + Vector2f.FromPolar(7 + 4 * progress, angle);
                    var b = center + Vector2f.FromPolar(12 + 5 * progress, angle + .35f);
                    var c = center + Vector2f.FromPolar(16 + 4 * progress, angle - .1f);
                    renderer.DrawWorldSegment(a, b, new Color4b(135, 228, 255, 210), 1.5f);
                    renderer.DrawWorldSegment(b, c, new Color4b(240, 252, 255, 230), 1.0f);
                }
                break;
            case SpellId.Flamestrike:
                renderer.DrawWorldCircle(center, 18 - 6 * progress, new Color4b(255, 86, 38, 190), 1.8f);
                renderer.DrawWorldCircle(center, 11 - 3 * progress, new Color4b(255, 198, 72, 220), 1.3f);
                Span<Vector2f> tongue = stackalloc Vector2f[3];
                for (var i = 0; i < 3; i++)
                {
                    var xOff = (i - 1) * 5.5f;
                    var sway = MathF.Sin(_clock * 18f + i * 2.1f) * 2.5f;
                    var h = (8f + 9f * progress) * (i == 1 ? 1.25f : 0.85f);
                    tongue[0] = center + new Vector2f(xOff - 3.5f, -3f);
                    tongue[1] = center + new Vector2f(xOff + 3.5f, -3f);
                    tongue[2] = center + new Vector2f(xOff + sway, h);
                    renderer.DrawWorldConvexPolygon(tongue, i == 1 ? new Color4b(255, 222, 92, 230) : new Color4b(255, 92, 32, 210));
                }
                break;
            case SpellId.Poison:
                DrawDisk(renderer, center, 3f + 4.5f * progress, new Color4b(46, 148, 52, 220));
                DrawDisk(renderer, center, 2f + 2.8f * progress, new Color4b(122, 246, 118, 240));
                renderer.DrawWorldCircle(center, 15 - 6 * progress, new Color4b(92, 226, 104, 185), 1.3f);
                for (var i = 0; i < 4; i++)
                {
                    var angle = _clock * 7.5f + i * MathF.Tau / 4f;
                    var drop = center + Vector2f.FromPolar(8 + 5 * progress, angle);
                    DrawDisk(renderer, drop, 2.2f, new Color4b(148, 255, 128, 230));
                }
                break;
            case SpellId.MeteorSwarm:
                DrawEmber(renderer, center, 3.5f + 5f * progress);
                renderer.DrawWorldCircle(center, 19 - 5 * progress, new Color4b(255, 114, 46, 195), 1.6f);
                for (var i = 0; i < 3; i++)
                {
                    var angle = _clock * 6f + i * MathF.Tau / 3f;
                    var chunk = center + Vector2f.FromPolar(10 + 6 * progress, angle);
                    DrawDisk(renderer, chunk, 3.4f, new Color4b(96, 36, 26, 235));
                    DrawDisk(renderer, chunk, 2.1f, new Color4b(255, 148, 52, 240));
                }
                break;
        }
    }

    private void DrawExplodeEffects(Renderer2D renderer, SpellState spells)
    {
        if (!spells.ExplodeShots.IsDefaultOrEmpty)
        {
            foreach (var shot in spells.ExplodeShots)
            {
                var tail = shot.Position - new Vector2f(MathF.Sign(shot.Velocity.X) * 16, 0);
                renderer.DrawWorldSegment(tail, shot.Position, new Color4b(247, 96, 40, 190), 4);
                DrawEmber(renderer, shot.Position, 7);
            }
        }
        if (!spells.ExplodeCharges.IsDefaultOrEmpty)
        {
            foreach (var charge in spells.ExplodeCharges)
            {
                var progress = charge.FuseProgress;
                var pulse = .5f + .5f * MathF.Cos(MathF.Tau * (progress + 5 * progress * progress));
                var radius = 6 + 3 * progress + 2 * pulse;
                renderer.DrawWorldCircle(charge.Position, radius + 3, new Color4b(255, 106, 37, (int)(95 + 100 * pulse)), 1.5f);
                DrawEmber(renderer, charge.Position, radius);
            }
        }
        foreach (var burst in _fireBursts)
        {
            if (burst.Target.IsValid)
            {
                DrawExplosion(renderer, burst.Position, 1 - burst.Remaining / ExplosionSeconds);
            }
            else
            {
                var fade = burst.Remaining / FizzleSeconds;
                DrawDisk(renderer, burst.Position, float.Lerp(12, 4, fade), new Color4b(255, 125, 43, (int)(185 * fade)));
            }
        }
    }

    private void DrawLightningBolts(Renderer2D renderer)
    {
        Span<Vector2f> path = stackalloc Vector2f[10];
        Span<Vector2f> branch = stackalloc Vector2f[3];

        foreach (var bolt in _lightningBolts)
        {
            var fade = Realf.Clamp01(bolt.Remaining / bolt.Duration);
            if (bolt.Target.IsValid)
            {
                var top = bolt.Position + new Vector2f(MathF.Sin(bolt.Seed * 3.1f) * 26f, SkyDropHeight);
                for (var i = 0; i < path.Length; i++)
                {
                    var t = i / (float)(path.Length - 1);
                    var p = Vector2f.Lerp(top, bolt.Position, t);
                    if (i > 0 && i < path.Length - 1)
                    {
                        var jitter = MathF.Sin(bolt.Seed * 7.3f + i * 2.9f + _clock * 28f) * 20f;
                        p = new(p.X + jitter, p.Y);
                    }
                    path[i] = p;
                }

                renderer.DrawWorldPolyline(path, new Color4b(90, 175, 255, (int)(110 * fade)), 11f * fade + 3f);
                renderer.DrawWorldPolyline(path, new Color4b(135, 228, 255, (int)(225 * fade)), 5f * fade + 1.5f);
                renderer.DrawWorldPolyline(path, new Color4b(245, 253, 255, (int)(255 * fade)), 2f * fade + 0.8f);

                // Two small forked side branches off the main bolt.
                for (var b = 0; b < 2; b++)
                {
                    var startIndex = b == 0 ? 3 : 6;
                    var dir = b == 0 ? -1f : 1f;
                    var origin = path[startIndex];
                    branch[0] = origin;
                    branch[1] = origin + new Vector2f(dir * 26f, -34f);
                    branch[2] = origin + new Vector2f(dir * 48f, -72f);
                    renderer.DrawWorldPolyline(branch, new Color4b(135, 228, 255, (int)(180 * fade)), 3f * fade + 0.5f);
                    renderer.DrawWorldPolyline(branch, new Color4b(245, 253, 255, (int)(230 * fade)), 1.2f * fade + 0.4f);
                }

                var expansion = 1 - fade;
                DrawDisk(renderer, bolt.Position, 10 + 18 * fade, new Color4b(230, 250, 255, (int)(220 * fade)));
                renderer.DrawWorldCircle(bolt.Position, 14 + 42 * expansion, new Color4b(135, 228, 255, (int)(220 * fade)), 2.5f * fade + 0.5f);
            }
            else
            {
                // Wall-blocked or miss sparks.
                for (var s = 0; s < 3; s++)
                {
                    var angle = bolt.Seed * 1.7f + s * MathF.Tau / 3f;
                    var mid = bolt.Position + Vector2f.FromPolar(11, angle + .35f);
                    var tip = bolt.Position + Vector2f.FromPolar(21, angle - .1f);
                    renderer.DrawWorldSegment(bolt.Position, mid, new Color4b(135, 228, 255, (int)(220 * fade)), 2.2f);
                    renderer.DrawWorldSegment(mid, tip, new Color4b(245, 253, 255, (int)(240 * fade)), 1.2f);
                }
                renderer.DrawWorldCircle(bolt.Position, float.Lerp(20, 6, fade), new Color4b(175, 238, 255, (int)(210 * fade)), 1.8f);
            }
        }
    }

    private void DrawFlamePillars(Renderer2D renderer)
    {
        Span<Vector2f> poly = stackalloc Vector2f[5];

        foreach (var pillar in _flamePillars)
        {
            if (pillar.Remaining <= 0f) continue;
            var fade = Realf.Clamp01(pillar.Remaining / pillar.Duration);
            var progress = 1f - fade;

            if (!pillar.Target.IsValid)
            {
                DrawDisk(renderer, pillar.Position, float.Lerp(16, 5, fade), new Color4b(255, 112, 34, (int)(195 * fade)));
                renderer.DrawWorldCircle(pillar.Position, float.Lerp(22, 6, fade), new Color4b(255, 200, 74, (int)(190 * fade)), 1.5f);
                continue;
            }

            var ground = pillar.GroundPosition;
            var rise = MathF.Min(1f, progress * 4.5f);
            var height = PillarHeight * rise * (0.65f + 0.35f * fade);
            var widthScale = 0.6f + 0.4f * fade;

            // Ground coal base & expanding heat ring.
            DrawDisk(renderer, ground, 22f * widthScale + 8f, new Color4b(180, 42, 22, (int)(210 * fade)));
            DrawDisk(renderer, ground, 14f * widthScale + 4f, new Color4b(255, 175, 52, (int)(230 * fade)));
            renderer.DrawWorldCircle(ground, 18f + 50f * progress, new Color4b(255, 120, 36, (int)(200 * fade)), 2f * fade + 0.5f);

            // Outer crimson-red tongue.
            WriteFlameTongue(poly, ground, 34f * widthScale, height, MathF.Sin(_clock * 22f) * 9f);
            renderer.DrawWorldConvexPolygon(poly, new Color4b(205, 36, 22, (int)(220 * fade)));

            // Mid bright-orange tongue.
            WriteFlameTongue(poly, ground, 23f * widthScale, height * 0.86f, MathF.Sin(_clock * 27f + 1.4f) * 7f);
            renderer.DrawWorldConvexPolygon(poly, new Color4b(255, 108, 28, (int)(235 * fade)));

            // Inner yellow-white spire.
            WriteFlameTongue(poly, ground, 12f * widthScale, height * 0.64f, MathF.Sin(_clock * 31f + 2.8f) * 4f);
            renderer.DrawWorldConvexPolygon(poly, new Color4b(255, 236, 130, (int)(245 * fade)));

            // Rising spark disks.
            for (var i = 0; i < 6; i++)
            {
                var sparkX = MathF.Sin(i * 2.3f + _clock * 8f) * 24f;
                var sparkY = ((progress * 1.4f + i * 0.19f) % 1f) * (PillarHeight * 1.15f);
                var sparkPos = ground + new Vector2f(sparkX, sparkY);
                DrawDisk(renderer, sparkPos, 1.8f + 2.4f * fade, new Color4b(255, 215, 90, (int)(230 * fade)));
            }
        }
    }

    private static void WriteFlameTongue(Span<Vector2f> poly, Vector2f ground, float halfWidth, float height, float sway)
    {
        poly[0] = ground + new Vector2f(-halfWidth, -2f);
        poly[1] = ground + new Vector2f(halfWidth, -2f);
        poly[2] = ground + new Vector2f(halfWidth * 0.72f + sway * 0.4f, height * 0.45f);
        poly[3] = ground + new Vector2f(sway, height);
        poly[4] = ground + new Vector2f(-halfWidth * 0.72f + sway * 0.4f, height * 0.45f);
    }

    private void DrawPoisonBursts(Renderer2D renderer)
    {
        for (var i = 0; i < _poisonBursts.Count; i++)
        {
            var burst = _poisonBursts[i];
            var fade = Realf.Clamp01(burst.Remaining / burst.Duration);
            var progress = 1f - fade;

            if (burst.IsHit)
            {
                DrawDisk(renderer, burst.Position, float.Lerp(10f, 34f, progress), new Color4b(58, 188, 66, (int)(160 * fade)));
                renderer.DrawWorldCircle(burst.Position, float.Lerp(12f, 44f, progress), new Color4b(110, 245, 112, (int)(230 * fade)), 2.5f * fade + 0.5f);
                for (var d = 0; d < 6; d++)
                {
                    var angle = d * MathF.Tau / 6f + 0.3f;
                    var pos = burst.Position + Vector2f.FromPolar(12f + 30f * progress, angle);
                    DrawDisk(renderer, pos, 2.5f + 2.5f * fade, new Color4b(150, 255, 128, (int)(235 * fade)));
                }
            }
            else
            {
                DrawDisk(renderer, burst.Position, float.Lerp(6f, 16f, progress), new Color4b(76, 208, 86, (int)(170 * fade)));
                renderer.DrawWorldCircle(burst.Position, float.Lerp(8f, 22f, progress), new Color4b(132, 245, 128, (int)(200 * fade)), 1.5f);
            }
        }
    }

    private void DrawMeteorEffects(Renderer2D renderer, SpellState spells)
    {
        for (var i = 0; i < _skyRifts.Count; i++)
        {
            var rift = _skyRifts[i];
            var fade = Realf.Clamp01(rift.Remaining / SkyRiftSeconds);
            var width = 34f + 26f * (1f - fade);
            DrawDisk(renderer, rift.Position, width * 0.55f, new Color4b(180, 44, 24, (int)(145 * fade)));
            renderer.DrawWorldCircle(rift.Position, width, new Color4b(255, 134, 48, (int)(205 * fade)), 2.5f * fade + 0.5f);
            DrawDisk(renderer, rift.Position, width * 0.28f, new Color4b(255, 226, 122, (int)(220 * fade)));
        }

        if (!spells.Meteors.IsDefaultOrEmpty)
        {
            Span<Vector2f> rock = stackalloc Vector2f[5];
            for (var i = 0; i < spells.Meteors.Length; i++)
            {
                var meteor = spells.Meteors[i];
                var dir = meteor.Velocity.LengthSquared() > 0.001f
                    ? Vector2f.Normalize(meteor.Velocity)
                    : new Vector2f(0f, -1f);
                var back = -dir;
                var perp = new Vector2f(-dir.Y, dir.X);

                renderer.DrawWorldSegment(meteor.Position + back * 54f, meteor.Position, new Color4b(188, 42, 22, 130), 14f);
                renderer.DrawWorldSegment(meteor.Position + back * 36f, meteor.Position, new Color4b(255, 118, 36, 200), 8.5f);
                renderer.DrawWorldSegment(meteor.Position + back * 18f, meteor.Position, new Color4b(255, 222, 108, 240), 4.2f);

                rock[0] = meteor.Position + dir * 11f;
                rock[1] = meteor.Position + dir * 2f + perp * 10f;
                rock[2] = meteor.Position + back * 10f + perp * 7f;
                rock[3] = meteor.Position + back * 11f - perp * 7f;
                rock[4] = meteor.Position + dir * 2f - perp * 10f;
                renderer.DrawWorldConvexPolygon(rock, new Color4b(84, 32, 24));
                DrawEmber(renderer, meteor.Position + dir * 1.5f, 6.2f);
            }
        }

        for (var i = 0; i < _meteorBlasts.Count; i++)
        {
            var blast = _meteorBlasts[i];
            var progress = 1f - Realf.Clamp01(blast.Remaining / MeteorBlastSeconds);
            var fade = 1f - progress;
            DrawExplosion(renderer, blast.Position, progress);
            for (var d = 0; d < 5; d++)
            {
                var angle = 0.25f + d * 0.62f;
                var debrisPos = blast.Position + new Vector2f(MathF.Cos(angle) * 58f * progress, MathF.Sin(angle) * 52f * progress - 36f * progress * progress);
                DrawDisk(renderer, debrisPos, 2.2f + 2.4f * fade, new Color4b(74, 30, 22, (int)(235 * fade)));
                DrawDisk(renderer, debrisPos, 1.2f + 1.2f * fade, new Color4b(255, 152, 54, (int)(220 * fade)));
            }
        }
    }

    private static void DrawEmber(Renderer2D renderer, Vector2f center, float radius)
    {
        DrawDisk(renderer, center, radius + 1.5f, new Color4b(113, 29, 26));
        DrawDisk(renderer, center, radius, new Color4b(246, 82, 30));
        DrawDisk(renderer, center + new Vector2f(0, radius * .18f), radius * .61f, new Color4b(255, 194, 58));
        DrawDisk(renderer, center + new Vector2f(-radius * .15f, radius * .27f), radius * .25f, new Color4b(255, 246, 171));
    }

    private static void DrawExplosion(Renderer2D renderer, Vector2f center, float progress)
    {
        var expansion = 1 - (1 - progress) * (1 - progress);
        var fade = 1 - progress;
        renderer.DrawWorldCircle(center, 15 + 54 * expansion, new Color4b(255, 146, 50, (int)(210 * fade)), 1 + 2 * fade);
        DrawDisk(renderer, center, 14 + 23 * expansion, new Color4b(179, 40, 28, (int)(225 * fade)));
        for (var i = 0; i < 8; i++)
        {
            var angle = (i + .25f) * MathF.Tau / 8;
            var direction = Vector2f.FromPolar(1, angle);
            var puff = center + direction * (10 + (i % 2 == 0 ? 24 : 33) * expansion);
            var radius = (i % 2 == 0 ? 13 : 10) * (.7f + .5f * expansion);
            DrawDisk(renderer, puff, radius, new Color4b(255, 78, 29, (int)(253 * fade)));
            DrawDisk(renderer, puff - direction * (radius * .28f), radius * .62f, new Color4b(255, 164, 42, (int)(245 * fade)));
            var spark = center + direction * (16 + 49 * progress);
            DrawDisk(renderer, spark, 1.2f + 2 * fade, new Color4b(255, 224, 100, (int)(240 * fade)));
        }
        DrawDisk(renderer, center, 8 + 18 * expansion, new Color4b(255, 206, 70, (int)(255 * fade * fade)));
        DrawDisk(renderer, center, 4 + 10 * expansion, new Color4b(255, 250, 192, (int)(255 * fade * fade)));
    }

    private static void DrawDisk(Renderer2D renderer, Vector2f center, float radius, Color4b color) =>
        renderer.Draw(Disk, RenderMaterial2D.FromColors(color), Similarity2D.FromTranslation(center).WithScale(radius).ToMatrix());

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
        _fireBursts.Clear();
        _lightningBolts.Clear();
        _flamePillars.Clear();
        _poisonBursts.Clear();
        _skyRifts.Clear();
        _meteorBlasts.Clear();
        _pulse = _cancel = _boltImpact = _fireballImpact = 0;
    }

    public void Dispose() => Reset();
}
