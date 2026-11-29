using App2d.Core;
using App2d.Core.Audio;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Textures;

namespace App2d.Tests.Game;

public sealed class WeaponPresentationTests
{
    [Fact]
    public void AcceptedEventsDoNotAdvanceTimeAndEffectsExpireWithoutAnotherMessage()
    {
        using var textures = new TextureCache2D(TestAssetPath.Root);
        var scene = new Scene2D();
        var sounds = new RecordingSink();
        using var view = new GunView(scene, textures, sounds);
        view.ApplyState(GunState.Empty, [new GunFired(Vector2f.Zero)]);
        Assert.Contains(scene, item => item.IsVisible);
        for (var i = 0; i < 10; i++)
        {
            view.ApplyState(GunState.Empty, []);
        }

        Assert.Contains(scene, item => item.IsVisible);
        view.Advance(0.2f);
        Assert.DoesNotContain(scene, item => item.IsVisible);
        Assert.Single(sounds.Played, p => p.Effect == SoundEffect.GunFire);
    }

    [Fact]
    public void AttachingAndSuspendingAViewManagesChargeVoiceFromState()
    {
        using var textures = new TextureCache2D(TestAssetPath.Root);
        var scene = new Scene2D();
        var sounds = new RecordingSink();
        using var view = new GunView(scene, textures, sounds);
        var charging = new GunState(true, 0.5f, new Vector2f(40f, 5f), []);
        view.Update(charging, [], 0f);
        var voice = Assert.Single(sounds.Voices);
        Assert.True(voice.IsPlaying);
        Assert.Equal(charging.MuzzlePosition, voice.Position);
        view.Update(charging with
        {
            MuzzlePosition = new Vector2f(80f, 5f)
        }, [], 0.01f);
        Assert.Single(sounds.Voices);
        Assert.Equal(new Vector2f(80f, 5f), voice.Position);
        view.Suspend();
        Assert.False(voice.IsPlaying);
        Assert.DoesNotContain(scene, item => item.IsVisible);
        view.Update(GunState.Empty, [], 0.01f);
        Assert.Single(sounds.Voices);
        Assert.DoesNotContain(scene, item => item.IsVisible);
    }

    [Fact]
    public void OldTrailsFadeIndependentlyOfNewProjectilesAndImmediateImpactsStillPlay()
    {
        using var textures = new TextureCache2D(TestAssetPath.Root);
        var scene = new Scene2D();
        var sounds = new RecordingSink();
        var view = new GunView(scene, textures, sounds);
        var first = new BulletState(EntityId2D.Create(), new Vector2f(100f, 0f), new Vector2f(1250f, 0f), Vector2f.Zero);
        var boltTexture = textures.Load("effects/gun/bolt.png");
        var state = new GunState(false, 0f, Vector2f.Zero, [first]);
        view.Update(state, [], 0f);
        Assert.Equal(2, scene.Count(item => item.IsVisible)); // Bolt and trail.
        var second = first with
        {
            Id = EntityId2D.Create(),
            Position = new Vector2f(20f, 0f)
        };
        view.Update(state with
        {
            Projectiles = [second]
        }, [new BulletImpact(first.Position, first.Id)], 0.01f);
        Assert.Equal(3, scene.Count(item => item.IsVisible)); // New bolt/trail plus fading old trail.
        Assert.Single(scene, item => item.IsVisible && ((SpriteShader2D)item.Shader).Texture == boltTexture);
        view.Update(state with
        {
            Projectiles = [second]
        }, [], 0.06f);
        Assert.Equal(2, scene.Count(item => item.IsVisible));
        view.Update(GunState.Empty, [new GunFired(Vector2f.Zero),
            new BulletImpact(new Vector2f(40f, 0f), EntityId2D.Create())], 0.01f);
        Assert.Equal(2, sounds.Played.Count(p => p.Effect == SoundEffect.GunImpact));
        Assert.Contains((SoundEffect.GunFire, Vector2f.Zero), sounds.Played);
        view.Update(GunState.Empty, [], 0.1f);
        Assert.DoesNotContain(scene, item => item.IsVisible);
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
