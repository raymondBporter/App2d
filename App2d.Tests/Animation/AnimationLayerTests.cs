using App2d.Core.Animation;
using App2d.Core.Timing;

namespace App2d.Tests.Animation;

public sealed class AnimationLayerTests
{
    [Fact]
    public void CrossfadeSamplesBothMovingTracksAndKeepsTheirKeyframeRules()
    {
        var lower = Track.Linear(new(0, 0), new(4, 8));
        var upper = new Track<float>(Interpolation.Linear<float>().WithProgress(Easingf.Power(2)), new(0, 8), new(2, 16));
        var playback = new ClipPlayback(2, PlaybackEndMode.PingPong, fadeInSeconds: 2, releaseStart: 2, fadeOutSeconds: 2);
        var layer = new AnimationLayer<float>(playback, start: 10, (_, time) => upper.Sample(time), Interpolation.Linear<float>());

        // Halfway into the crossfade the two clips show 2 and 10. The upper keys ease, the crossfade is linear.
        Assert.Equal(6, layer.Sample(lower.Sample(1), 11));
        Assert.Equal(16, layer.Sample(lower.Sample(2), 12));
        // On the way back the upper clip shows 10 again, while the lower one has advanced to 6.
        Assert.Equal(8, layer.Sample(lower.Sample(3), 13));
        Assert.Equal(8, layer.Sample(lower.Sample(3), 13));
        Assert.True(layer.IsFinished(14));
        Assert.Equal(8, layer.Sample(lower.Sample(4), 14));
    }

    [Fact]
    public void RepeatingAStopKeepsTheOriginalReleaseDeadline()
    {
        var layer = new AnimationLayer<float>(new(1, PlaybackEndMode.Loop), 0, (_, _) => 8, Interpolation.Linear<float>());
        layer.Stop(1, layer.Sample(0, 1), fadeSeconds: 2);
        var halfway = layer.Sample(2, 2);
        Assert.Equal(5, halfway);
        layer.Stop(2, halfway, fadeSeconds: 2);
        Assert.True(layer.IsFinished(3));
        Assert.Equal(4, layer.Sample(4, 3));
    }
}
