using App2d.Core.Audio;
using App2d.Core.Characters;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;
using App2d.Simulation.Level;
using App2d.Views.Audio;
using App2d.Views.Hero;
using System.Numerics;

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
        "shield-bash" => SoundEffect.SwordSwing,
        "hit" or "bite" => SoundEffect.SwordHit,
        _ => SoundEffect.SwordSwing
    }, cue.Position);

    /// <summary>Brings every enemy's drawing up to date with it. An enemy gets its drawing the first time it is seen playing.</summary>
    public void Sync()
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

                _views.Add(enemy, view = new(scene, textures, enemy.Character));
            }

            view.Update(enemy, _hitstop.Sample(enemy));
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

    /// <summary>Pooled visuals for an enemy's flying bolts and thrown rocks.</summary>
    private sealed class BoltViews(Scene2D scene, TextureCache2D textures) : IDisposable
    {
        private static readonly Vector2f[] RockVertices = [new(-.5f, -.15f), new(-.2f, -.5f), new(.35f, -.4f), new(.5f, .1f), new(.2f, .5f), new(-.35f, .4f)];
        private readonly List<(WorldObject2D Visual, Vector2f Size, bool Rock)> _bolts = [];

        public void Update(IReadOnlyList<Bullet> flying, bool visible)
        {
            var count = visible ? flying.Count : 0;
            for (var i = 0; i < count; i++)
            {
                var bolt = flying[i];
                var rock = !bolt.IsArrow;
                if (i == _bolts.Count)
                {
                    _bolts.Add(AddBolt(bolt.Size, rock));
                }
                else if (_bolts[i].Size != bolt.Size || _bolts[i].Rock != rock)
                {
                    var previous = _bolts[i].Visual;
                    _bolts[i] = AddBolt(bolt.Size, rock);
                    scene.Remove(previous);
                }

                var visual = _bolts[i].Visual;
                visual.Position = bolt.Position;
                if (!rock) visual.Rotation = MathF.Atan2(bolt.Velocity.Y, bolt.Velocity.X);
                visual.IsVisible = true;
            }

            for (var i = count; i < _bolts.Count; i++)
            {
                _bolts[i].Visual.IsVisible = false;
            }
        }

        private (WorldObject2D Visual, Vector2f Size, bool Rock) AddBolt(Vector2f size, bool rock)
        {
            WorldObject2D visual;
            if (rock)
            {
                var vertices = new Vector2f[RockVertices.Length];
                VertexTransforms2D.Transform(RockVertices, vertices, Matrix3x2.CreateScale(size.ToVector2()));
                visual = new(ConvexPolygon2D.Builder.Create(vertices), new SolidColorShader(new Color4b(133, 139, 134)));
            }
            else
            {
                visual = ArrowVisual.Create(textures, size);
            }

            scene.Add(visual, DrawLayers.Shots);
            return (visual, size, rock);
        }

        public void Dispose()
        {
            foreach (var bolt in _bolts)
            {
                scene.Remove(bolt.Visual);
            }
        }
    }

    /// <summary>One enemy's drawing. Nothing here samples animation: the pose comes from the enemy.</summary>
    private sealed class View : IDisposable
    {
        private static readonly Func<Worn, bool> NotThrown = static worn => worn.Muzzle is null;
        private readonly Scene2D _scene;
        private readonly CharacterVisual2D _visual;
        private readonly BoltViews _bolts;
        private readonly Combatant _character;
        // What it throws is in its hand only while it winds up, and leaves at the cue that fires it.
        private readonly CharacterAction? _throw;

        public View(Scene2D scene, TextureCache2D textures, Combatant character)
        {
            _character = character;
            _scene = scene;
            _bolts = new(scene, textures);
            _throw = character.Actions.FirstOrDefault(a => a.Projectile is { Gravity: > 0, IsArrow: false });
            _visual = new() { Scale = WorldUnits.WorldUnitsPerAuthoredUnit };
            scene.Add(_visual, DrawLayers.Enemies);
        }

        public void Update(Enemy enemy, CharacterPose pose)
        {
            _visual.IsVisible = enemy.IsEnabled;
            _bolts.Update(enemy.Bolts, enemy.IsEnabled);
            if (!enemy.IsEnabled) return;
            var holding = _throw is not null && enemy.ActionName == _throw.Name && enemy.ActionSeconds < _throw.Cue(CharacterAnimator.Fire)!.Seconds;
            _visual.Pose = pose;
            _visual.Drawn.Clear();
            // What it throws is left out once it has left the hand.
            _character.AppendDrawn(_visual.Drawn, pose, _throw is null || holding ? null : NotThrown);
            _visual.Position = WorldUnits.AuthoredToWorld(pose.Position);
        }

        public void Dispose()
        {
            _scene.Remove(_visual);
            _bolts.Dispose();
        }
    }
}
