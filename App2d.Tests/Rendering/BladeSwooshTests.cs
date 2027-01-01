using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using App2d.Views.Hero;

namespace App2d.Tests.Rendering;

public sealed class BladeSwooshTests
{
    [Fact]
    public void DrawingLayersDoNotChangeTheRecordedSpatialPath()
    {
        static LayeredMesh Build(float layer)
        {
            var swoosh = new BladeSwoosh();
            var (firstGuard, firstTip) = At(0);
            var (lastGuard, lastTip) = At(75);
            swoosh.Record(0, firstGuard, firstTip, true, layer);
            swoosh.Record(.1f, lastGuard, lastTip, true, layer + .5f);
            var mesh = new LayeredMesh();
            swoosh.Build(mesh);
            return mesh;
        }
        var first = Build(0).Vertices.ToArray();
        var second = Build(8).Vertices.ToArray();
        Assert.NotEmpty(first);
        Assert.Equal(first.Select(v => v.Position), second.Select(v => v.Position));
        Assert.All(first.Zip(second), pair => Assert.Equal(8, pair.Second.Layer - pair.First.Layer, 4));
    }

    private static (Vector3f Guard, Vector3f Tip) At(float degrees)
    {
        var (s, c) = MathF.SinCos(Angles.DegreesToRadians(degrees));
        return (new(c * .1f, s * .1f, 0), new(c * .9f, s * .9f, 0));
    }

    private static LayeredMesh Swing(params (float Time, float Degrees, bool On)[] frames) => Swing(0, frames);

    private static LayeredMesh Swing(int sweep, params (float Time, float Degrees, bool On)[] frames)
    {
        var swoosh = new BladeSwoosh
        {
            Style = SwooshStyle.Primary with { Material = SwooshStyle.Primary.Material with { Outline = null } },
            Sweep = sweep
        };
        foreach (var (time, degrees, on) in frames)
        {
            var (g, t) = At(degrees);
            swoosh.Record(time, g, t, on);
        }
        var mesh = new LayeredMesh();
        swoosh.Build(mesh);
        return mesh;
    }

    [Fact]
    public void TwoFarApartFramesPutTheTipBackOnItsArc()
    {
        // One 90 degree step: a chord would sag to 0.64 at 45 degrees; the rebuilt rotation keeps the tip at 0.9.
        var mesh = Swing((0, 90, true), (1 / 60f, 0, true));
        var near45 = mesh.Vertices.ToArray().Select(v => new Vector2f(v.Position.X, v.Position.Y))
            .Where(p => MathF.Abs(Angles.RadiansToDegrees(p.AngleRadians) - 45) < 4).Max(p => p.Length());
        Assert.InRange(near45, .88f, .905f);
        Assert.All(mesh.Vertices.ToArray(), v => Assert.True(new Vector2f(v.Position.X, v.Position.Y).Length() <= .901f));
    }

    [Fact]
    public void ANearHalfTurnStepKeepsTurningTheWayTheSwingWas()
    {
        // Clockwise 60 degrees, then 170 more in one frame: the shorter way round (190 counter-clockwise) would sweep
        // the trail back over the start. The trail must stay on the clockwise side (x >= 0 half, bar the thin guard end).
        var mesh = Swing((0, 90, true), (1 / 60f, 30, true), (2 / 60f, -140, true));
        var points = mesh.Vertices.ToArray().Select(v => new Vector2f(v.Position.X, v.Position.Y)).Where(p => p.Length() > .3f).ToArray();
        Assert.Contains(points, p => MathF.Abs(Angles.RadiansToDegrees(p.AngleRadians) + 45) < 6);
        Assert.DoesNotContain(points, p => MathF.Abs(Angles.RadiansToDegrees(p.AngleRadians) - 160) < 10);
    }

    [Fact]
    public void ASweepHintSendsAFirstStepOverTheTopInsteadOfUnderneath()
    {
        // 200 degrees back (pointing down-back) to 10 degrees in one step: the shorter way (170) passes underneath.
        static bool Under(LayeredMesh mesh) => mesh.Vertices.ToArray().Any(v => v.Position.Y < -.5f);
        static bool Over(LayeredMesh mesh) => mesh.Vertices.ToArray().Any(v => v.Position.Y > .5f);
        var guessed = Swing((0, 200, true), (1 / 60f, 10, true));
        Assert.True(Under(guessed) && !Over(guessed));
        var hinted = Swing(-1, (0, 200, true), (1 / 60f, 10, true));
        Assert.True(Over(hinted) && !Under(hinted));
    }

    [Fact]
    public void ASideSwingNarrowsWhereTheBladePointsAtTheCameraInsteadOfLooping()
    {
        // A blade turning about the vertical axis from pointing back to pointing forward, in two steps through pointing at
        // the camera (-Z). In the screen plane that is back, a short stub, forward: the trail must stay near the guard's
        // height rather than sweep a half circle over the top or underneath.
        var swoosh = new BladeSwoosh
        {
            Style = SwooshStyle.Primary with { Material = SwooshStyle.Primary.Material with { Outline = null } }
        };
        static (Vector3f, Vector3f) Yaw(float degrees)
        {
            var (s, c) = MathF.SinCos(Angles.DegreesToRadians(degrees));
            return (Vector3f.Zero, new(c * .9f, 0, -s * .9f));
        }
        foreach (var (time, degrees) in new[] { (0f, 180f), (1 / 60f, 90f), (2 / 60f, 0f) })
        {
            var (g, t) = Yaw(degrees);
            swoosh.Record(time, g, t, true);
        }
        var mesh = new LayeredMesh();
        swoosh.Build(mesh);
        Assert.True(mesh.Count > 0);
        Assert.All(mesh.Vertices.ToArray(), v => Assert.InRange(v.Position.Y, -.01f, .01f));
        Assert.Contains(mesh.Vertices.ToArray(), v => v.Position.Z < -.8f);
    }

    [Fact]
    public void TheTrailClearsAfterTheSwingAndANewSwingStartsFresh()
    {
        Assert.True(Swing((0, 90, true), (1 / 60f, 0, true), (2 / 60f, -20, false)).Count > 0);
        Assert.Equal(0, Swing((0, 90, true), (1 / 60f, 0, true), (.2f, -20, false)).Count);
        // The second swing's trail never reaches back into the first.
        var second = Swing((0, 90, true), (1 / 60f, 0, true), (.1f, 0, false), (.2f, 180, true), (.2f + 1 / 60f, 170, true));
        Assert.All(second.Vertices.ToArray(), v => Assert.True(v.Position.X < 0 || v.Position.Length() < .2f));
    }

    [Fact]
    public void SwooshMarkersOpenAndCloseTheTrail()
    {
        var clip = new Core.Animation.SkeletonClip2D("swing", .2f)
        {
            Markers = [new("swoosh-2", .15f), new("swoosh-2-end", .2f), new(WeaponMarkers.Swoosh, .05f), new(WeaponMarkers.SwooshEnd, .1f)]
        };
        Assert.False(clip.Swooshing(.04f));
        Assert.True(clip.Swooshing(.05f));
        Assert.False(clip.Swooshing(.1f));
        Assert.True(clip.Swooshing(.15f));
        Assert.False(clip.Swooshing(.2f));
    }
}
