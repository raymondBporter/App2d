using App2d.Animation;
using App2d.Core.Audio;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;
using App2d.Simulation.Level;
using App2d.Views.Audio;
using App2d.Views.Hero;
using System.Collections.Immutable;

namespace App2d.Views.Combat;

/// <summary>Draws the level's enemies in the pose the simulation gave them, with what they shoot and throw, and plays their sounds.</summary>
public sealed class EnemiesView(Scene2D scene, TextureCache2D textures, ISoundEffectSink2D<SoundEffect> sounds, Enemies enemies) : IDisposable
{
    private readonly Dictionary<Enemy, View> _views = [];
    private readonly EnemyHitstop _hitstop = new(Hitstop.Curve);

    public void PresentContact(CombatDamage damage) => _hitstop.Present(damage);
    public void ResetContact() => _hitstop.Reset();

    public void Play(EnemyCue cue) => sounds.PlayAt(cue.Cue switch
    {
        "shot" => SoundEffect.BowRelease,
        "heavy" => SoundEffect.HammerImpact,
        "club-windup" => SoundEffect.HammerWindup,
        "rock-search" => SoundEffect.HammerWindup,
        "rock-throw" => SoundEffect.SwordSwing,
        "arrow-impact" => SoundEffect.ArrowImpact,
        "rock-impact" => SoundEffect.HammerImpact,
        "charge-scrape" or "charge-stop" => SoundEffect.PlayerLandHard,
        "charge-rush" => SoundEffect.HammerWindup,
        "pterosaur-screech" => SoundEffect.HammerWindup,
        "pterosaur-rush" or "pterosaur-reset" => SoundEffect.SwordSwing,
        "pterosaur-brake" or "flight-stop" => SoundEffect.PlayerLandHard,
        "shield-block" => SoundEffect.HammerImpact,
        "shield-pullback" => SoundEffect.HammerWindup,
        "shield-bash" => SoundEffect.ShieldSwing,
        "hit" or "bite" => SoundEffect.SwordHit,
        _ => SoundEffect.SwordSwing
    }, cue.Position);

    /// <summary>Brings every enemy's drawing up to date with it. An enemy gets its drawing the first time it is seen playing.</summary>
    public void Sync(SpellView? spells = null, StatusEffectsView? statusEffects = null)
    {
        // By index: the list is seen through its interface, where a foreach would allocate an enumerator every frame.
        var all = enemies.All;
        for (var i = 0; i < all.Count; i++)
        {
            var enemy = all[i];
            if (!_views.TryGetValue(enemy, out var view))
            {
                if (!enemy.IsEnabled)
                {
                    continue;
                }

                _views.Add(enemy, view = new(scene, textures));
            }

            var statusStrength = 0f;
            Color4b statusColor = default;
            if (statusEffects is not null)
            {
                statusEffects.TryGetTint(enemy.Id, out statusColor, out statusStrength);
            }
            view.Update(enemy, _hitstop.Sample(enemy), spells?.BurnHeatOn(enemy.Id) ?? 0, statusColor, statusStrength);
        }
    }

    public void Dispose()
    {
        _hitstop.Reset();
        foreach (var view in _views.Values)
        {
            view.Dispose();
        }

        _views.Clear();
    }

    /// <summary>One enemy's drawing. Nothing here samples animation: the pose comes from the enemy.</summary>
    private sealed class View : IDisposable
    {
        private readonly Scene2D _scene;
        private readonly CharacterVisual2D _visual;
        private readonly ShotViews _shots;
        private ImmutableArray<MeshVertexEffect2D> _heatOnly;
        private ImmutableArray<MeshVertexEffect2D> _statusOnly;
        private ImmutableArray<MeshVertexEffect2D> _heatAndStatus;
        private StickyHeat? _heat;
        private StatusTint? _status;

        public View(Scene2D scene, TextureCache2D textures)
        {
            _scene = scene;
            _shots = new(scene, textures);
            _visual = new() { Scale = WorldUnits.WorldUnitsPerAuthoredUnit };
            scene.Add(_visual, DrawLayers.Enemies);
        }

        public void Update(Enemy enemy, CharacterPose pose, float heat, Color4b statusColor, float statusStrength)
        {
            _visual.IsVisible = enemy.IsEnabled;
            _shots.Update(enemy.Shots, enemy.IsEnabled);
            if (!enemy.IsEnabled) return;
            _visual.Pose = pose;
            _visual.Drawn.Clear();
            enemy.Character.AppendDrawn(_visual.Drawn, pose);
            if (heat > 0 && statusStrength > 0)
            {
                EnsureHeat();
                EnsureStatus();
                _heat!.Strength = heat;
                _status!.Tint = statusColor;
                _status.Strength = statusStrength;
                if (_heatAndStatus.IsDefault) _heatAndStatus = [_status, _heat];
                _visual.VertexEffects = _heatAndStatus;
            }
            else if (heat > 0)
            {
                EnsureHeat();
                _heat!.Strength = heat;
                _visual.VertexEffects = _heatOnly;
            }
            else if (statusStrength > 0)
            {
                EnsureStatus();
                _status!.Tint = statusColor;
                _status.Strength = statusStrength;
                _visual.VertexEffects = _statusOnly;
            }
            else
            {
                _visual.VertexEffects = [];
            }
        }

        private void EnsureHeat()
        {
            if (_heat is null) _heatOnly = [_heat = new()];
        }

        private void EnsureStatus()
        {
            if (_status is null) _statusOnly = [_status = new()];
        }

        public void Dispose()
        {
            _scene.Remove(_visual);
            _shots.Dispose();
        }
    }

    private sealed record StickyHeat : MeshVertexEffect2D
    {
        private static readonly WaveEffect2D Wave = new(new(.09f, 0), new(.7f, 2.5f), 24);
        public float Strength { get; set; }

        public override LayeredVertex Apply(LayeredVertex vertex, float time)
        {
            var point = vertex.Position.XY;
            var phase = MathF.Sin(point.Y * 3.7f - time * 17f) * .5f + .5f;
            var heat = Color4b.Lerp(new(244, 57, 28), new(255, 205, 70), phase);
            heat.A = vertex.Color.A;
            return vertex with
            {
                Position = new(Vector2f.Lerp(point, Wave.Deform(point, time), Strength), vertex.Position.Z),
                Color = Color4b.Lerp(vertex.Color, heat, .8f * Strength)
            };
        }
    }

    private sealed record StatusTint : MeshVertexEffect2D
    {
        public Color4b Tint { get; set; }
        public float Strength { get; set; }

        public override LayeredVertex Apply(LayeredVertex vertex, float time)
        {
            var pulse = .72f + .28f * (MathF.Sin(time * 7f) * .5f + .5f);
            var tint = Tint;
            tint.A = vertex.Color.A;
            return vertex with
            {
                Color = Color4b.Lerp(vertex.Color, tint, Strength * pulse)
            };
        }
    }
}
