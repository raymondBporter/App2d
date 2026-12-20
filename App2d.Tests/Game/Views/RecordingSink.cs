using App2d.Core.Audio;
using App2d.Views.Audio;

namespace App2d.Tests.Game.Views;

internal sealed class RecordingSink : ISoundEffectSink2D<SoundEffect>
{
    public List<RecordingVoice> Voices { get; } = [];
    public List<(SoundEffect Effect, Vector2f Position)> Played { get; } = [];
    public void Play(SoundEffect effect) => Played.Add((effect, Vector2f.Zero));
    public void PlayAt(SoundEffect effect, Vector2f position) => Played.Add((effect, position));
    public SoundEffectVoice2D BeginAt(SoundEffect effect, Vector2f position, float initialVolumeScale = 1f)
    {
        var voice = new RecordingVoice();
        voice.SetPosition(position);
        Voices.Add(voice);
        return new SoundEffectVoice2D(voice);
    }
}

internal sealed class RecordingVoice : ISoundEffectVoice2D
{
    public bool IsPlaying { get; private set; } = true;
    public Vector2f Position { get; private set; }
    public void SetPosition(Vector2f position) => Position = position;
    public void SetVolumeScale(float volume, float seconds)
    {
    }
    public void Stop(float seconds) => IsPlaying = false;
}
