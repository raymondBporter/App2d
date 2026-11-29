using App2d.Core.Audio;
using App2d.Core.Characters;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Geometry.Transforms;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using System.Numerics;

namespace App2d.Views;

/// <summary>Draws the level's enemies in the pose the simulation gave them, with what they shoot and throw, and plays their sounds.</summary>
public sealed class EnemyPresentation2D(Scene2D scene, ISoundEffectSink2D<SoundEffect2D> sounds, EnemySystem2D enemies) : IDisposable
{
    private readonly Dictionary<CharacterEnemy2D, View> _views = [];
    private readonly EnemyContactHold2D _hitstop = new(CombatHitstop2D.Curve);

    public void PresentContact(CombatDamage2D damage) => _hitstop.Present(damage);
    public void ResetContact() => _hitstop.Reset();

    public void Play(EnemyCue cue) => sounds.PlayAt(cue.Cue switch
    {
        "shot" => SoundEffect2D.GunFire,
        "heavy" => SoundEffect2D.HammerImpact,
        "club-windup" => SoundEffect2D.HammerWindup,
        "rock-search" => SoundEffect2D.HammerWindup,
        "rock-throw" => SoundEffect2D.SwordSwing,
        "rock-impact" => SoundEffect2D.HammerImpact,
        "charge-scrape" or "charge-stop" => SoundEffect2D.PlayerLandHard,
        "charge-rush" => SoundEffect2D.HammerWindup,
        "pterosaur-screech" => SoundEffect2D.HammerWindup,
        "pterosaur-rush" or "pterosaur-reset" => SoundEffect2D.SwordSwing,
        "pterosaur-brake" or "flight-stop" => SoundEffect2D.PlayerLandHard,
        "shield-block" => SoundEffect2D.HammerImpact,
        "shield-pullback" => SoundEffect2D.HammerWindup,
        "shield-bash" => SoundEffect2D.SwordSwing,
        "hit" or "bite" => SoundEffect2D.SwordHit,
        _ => SoundEffect2D.SwordSwing
    }, cue.Position);

    /// <summary>Brings every enemy's drawing up to date with it. An enemy gets its drawing the first time it is seen playing.</summary>
    public void Sync()
    {
        foreach (var enemy in enemies.All)
        {
            if (!_views.TryGetValue(enemy, out var view))
            {
                if (!enemy.IsEnabled)
                {
                    continue;
                }

                _views.Add(enemy, view = new(scene, enemy.Character));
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
    private sealed class BoltViews(Scene2D scene) : IDisposable
    {
        private static readonly Vector2f[] RockVertices = [new(-.5f, -.15f), new(-.2f, -.5f), new(.35f, -.4f), new(.5f, .1f), new(.2f, .5f), new(-.35f, .4f)];
        private readonly List<(WorldObject2D Visual, Vector2f Size, bool Rock)> _bolts = [];

        public void Update(IReadOnlyList<Bolt> flying, bool visible)
        {
            var count = visible ? flying.Count : 0;
            for (var i = 0; i < count; i++)
            {
                var bolt = flying[i];
                var rock = bolt.Gravity > 0;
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
                visual.IsVisible = true;
            }

            for (var i = count; i < _bolts.Count; i++)
            {
                _bolts[i].Visual.IsVisible = false;
            }
        }

        private (WorldObject2D Visual, Vector2f Size, bool Rock) AddBolt(Vector2f size, bool rock)
        {
            IShape2D shape;
            if (rock)
            {
                var vertices = new Vector2f[RockVertices.Length];
                VertexTransforms2D.Transform(RockVertices, vertices, Matrix3x2.CreateScale(size.ToVector2()));
                shape = ConvexPolygon2D.Builder.Create(vertices);
            }
            else
            {
                shape = AxisAlignedRectangle2D.Builder.CreateFromSize(size);
            }

            var visual = new WorldObject2D(shape, new SolidColorShader(rock ? new Color4b(133, 139, 134) : Color4b.OrangeRed)) { ZIndex = 2 };
            scene.Add(visual);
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
        private readonly Scene2D _scene;
        private readonly WorldObject2D _visual;
        private readonly CharacterShader _shader = new();
        private readonly BoltViews _bolts;
        private readonly Combatant _character;
        // What it throws is in its hand only while it winds up, and leaves at the cue that fires it.
        private readonly CharacterAction? _throw;

        public View(Scene2D scene, Combatant character)
        {
            _character = character;
            _scene = scene;
            _bolts = new(scene);
            _throw = character.Actions.FirstOrDefault(a => a.Projectile?.Gravity > 0);
            _visual = new(AxisAlignedRectangle2D.Builder.CreateFromSize(12, 12, new(0, 2)), _shader)
            {
                Scale = GameWorldUnits2D.WorldUnitsPerAuthoredUnit,
                ZIndex = 1
            };
            scene.Add(_visual);
        }

        public void Update(CharacterEnemy2D enemy, CharacterPose pose)
        {
            _visual.IsVisible = enemy.IsEnabled;
            _bolts.Update(enemy.Bolts, enemy.IsEnabled);
            var holding = _throw is not null && enemy.ActionName == _throw.Name && enemy.ActionSeconds < _throw.Cue(CharacterAnimator.Fire)!.Seconds;
            _shader.Pose = pose;
            _shader.Drawn = _character.Drawn(pose, worn => worn.Muzzle is null || _throw is null || holding);
            _visual.Position = GameWorldUnits2D.AuthoredToWorld(pose.Position);
        }

        public void Dispose()
        {
            _scene.Remove(_visual);
            _bolts.Dispose();
        }
    }
}
