using App2d.Core;
using App2d.Core.Audio;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;
using App2d.Simulation.Player;
using App2d.Views.Audio;
using App2d.Views.Hero;

namespace App2d.Tests.Game.Views;

public sealed class WeaponPresentationTests
{
    [Fact]
    public void AttachingAndSuspendingAViewManagesChargeVoiceFromState()
    {
        using var textures = new TextureCache2D(TestAssetPath.Root);
        var scene = new Scene2D();
        var sounds = new RecordingSink();
        using var view = new BowView(scene, textures, sounds);
        var charging = new BowState(true, 0.5f, new Vector2f(40f, 5f), []);
        view.ApplyState(charging, []);
        var voice = Assert.Single(sounds.Voices);
        Assert.True(voice.IsPlaying);
        Assert.Equal(charging.MuzzlePosition, voice.Position);
        view.ApplyState(charging with
        {
            MuzzlePosition = new Vector2f(80f, 5f)
        }, []);
        Assert.Single(sounds.Voices);
        Assert.Equal(new Vector2f(80f, 5f), voice.Position);
        view.Suspend();
        Assert.False(voice.IsPlaying);
        Assert.DoesNotContain(scene.WorldObjects, item => item.IsVisible);
        view.ApplyState(BowState.Empty, []);
        Assert.Single(sounds.Voices);
        Assert.DoesNotContain(scene.WorldObjects, item => item.IsVisible);
    }

    [Fact]
    public void ArrowsReuseTheirVisualAndImmediateImpactsStillPlay()
    {
        using var textures = new TextureCache2D(TestAssetPath.Root);
        var scene = new Scene2D();
        var sounds = new RecordingSink();
        var view = new BowView(scene, textures, sounds);
        var first = new BulletState(EntityId2D.Create(), new Vector2f(100f, 0f), new Vector2f(1250f, 0f), Vector2f.Zero);
        var boltTexture = textures.Load("effects/bow/arrow.png");
        var state = new BowState(false, 0f, Vector2f.Zero, [first]);
        view.ApplyState(state, []);
        var visual = Assert.Single(scene.WorldObjects, item => item.IsVisible);
        var second = first with
        {
            Id = EntityId2D.Create(),
            Position = new Vector2f(20f, 0f)
        };
        view.ApplyState(state with
        {
            Projectiles = [second]
        }, [new BulletImpact(first.Position, first.Id)]);
        Assert.Same(visual, Assert.Single(scene.WorldObjects, item => item.IsVisible));
        Assert.Equal(second.Position, visual.Position);
        Assert.Single(scene.WorldObjects, item => item.IsVisible && ((SpriteShader2D)item.Shader).Texture == boltTexture);
        view.ApplyState(state with
        {
            Projectiles = [second]
        }, []);
        Assert.Single(scene.WorldObjects, item => item.IsVisible);
        view.ApplyState(BowState.Empty, [new ArrowFired(Vector2f.Zero),
            new BulletImpact(new Vector2f(40f, 0f), EntityId2D.Create())]);
        Assert.Equal(2, sounds.Played.Count(p => p.Effect == SoundEffect.ArrowImpact));
        Assert.Contains((SoundEffect.BowRelease, Vector2f.Zero), sounds.Played);
        view.ApplyState(BowState.Empty, []);
        Assert.DoesNotContain(scene.WorldObjects, item => item.IsVisible);
        view.Dispose();
        Assert.Empty(scene);
    }

    private sealed class RecordingSink : ISoundEffectSink2D<SoundEffect>
    {
        public List<Voice> Voices { get; } = [];
        public List<(SoundEffect Effect, Vector2f Position)> Played { get; } = [];
        public void Play(SoundEffect effect) => Played.Add((effect, Vector2f.Zero));
        public void PlayAt(SoundEffect effect, Vector2f position) => Played.Add((effect, position));
        public SoundEffectVoice2D BeginAt(SoundEffect effect, Vector2f position, float initialVolumeScale = 1f)
        {
            var voice = new Voice();
            voice.SetPosition(position);
            Voices.Add(voice);
            return new SoundEffectVoice2D(voice);
        }
    }

    private sealed class Voice : ISoundEffectVoice2D
    {
        public bool IsPlaying { get; private set; } = true;
        public Vector2f Position { get; private set; }
        public void SetPosition(Vector2f position) => Position = position;
        public void SetVolumeScale(float volume, float seconds)
        {
        }
        public void Stop(float seconds) => IsPlaying = false;
    }
}
