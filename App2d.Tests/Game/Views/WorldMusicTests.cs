using App2d.Core.Audio;
using App2d.Core.Geometry.Primitives;
using App2d.Levels;
using App2d.Simulation.Level;
using App2d.Views.Audio;

namespace App2d.Tests.Game.Views;

public sealed class WorldMusicTests
{
    [Theory]
    [InlineData("piece")]
    [InlineData("mood")]
    [InlineData("fallback")]
    public void RepeatedShortBoundaryVisitsNeverAccumulateIntoAMusicChange(string change)
    {
        Zone[] content = [
            new("a", "A", Rect2f.Create(Vector2f.Zero, new(10, 10))) { Theme = "a" },
            new("b", "B", Rect2f.Create(new(10, 0), new(20, 10))) { Theme = "b" }];
        var initial = new MusicSelection("orchestra", "explore");
        var target = change == "mood" ? new MusicSelection("orchestra", "combat") : new("rock", "drive");
        var soundtrack = new Soundtrack(
            new Dictionary<string, MusicCue2D> { ["orchestra"] = MusicStreamTests.Cue(), ["rock"] = MusicStreamTests.Cue() },
            change == "fallback" ? target : initial,
            new Dictionary<string, MusicSelection> { ["a"] = initial, ["b"] = target });
        var requests = new List<MusicSelection>();
        var director = new MusicDirector(soundtrack, (p, m) => requests.Add(new(p, m)));
        var home = new Vector2f(9.99f, 1);
        var across = new Vector2f(change == "fallback" ? -.01f : 10.01f, 1);
        director.Update(content, home, 0);

        // Almost a minute in the candidate region in total, but never 0.75s
        // continuously. Every retreat must cancel the entire pending dwell.
        for (var visit = 0; visit < 80; visit++)
        {
            director.Update(content, across, 0);
            director.Update(content, across, .74f);
            director.Update(content, home, .01f);
        }
        Assert.Equal(initial, Assert.Single(requests));

        director.Update(content, across, 0);
        director.Update(content, across, .5f);
        director.Update(content, across, .249f);
        Assert.Single(requests);
        director.Update(content, across, .002f);
        Assert.Equal(2, requests.Count);
        Assert.Equal(target, requests[1]);
        for (var frame = 0; frame < 600; frame++)
        {
            director.Update(content, across, 1f / 60);
        }

        Assert.Equal(2, requests.Count); // Staying there never requests another restart.
    }

    [Fact]
    public void CrossingZonesWithTheSameMusicNeverReselectsTheTrack()
    {
        Zone[] content = [
            new("a", "A", Rect2f.Create(Vector2f.Zero, new(10, 10))),
            new("b", "B", Rect2f.Create(new(10, 0), new(20, 10)))];
        var soundtrack = new Soundtrack(new Dictionary<string, MusicCue2D> { ["orchestra"] = MusicStreamTests.Cue() },
            new("orchestra", "explore"), new Dictionary<string, MusicSelection>());
        var requests = 0;
        var director = new MusicDirector(soundtrack, (_, _) => requests++);
        for (var frame = 0; frame < 600; frame++)
        {
            director.Update(content, new(frame % 2 == 0 ? 9.99f : 10.01f, 1), 1f / 60);
        }

        Assert.Equal(1, requests);
    }

    [Fact]
    public void ZoneDwellAvoidsBoundaryChatterAndFallbackAndOverridesWork()
    {
        var a = new Zone("a", "A", Rect2f.Create(Vector2f.Zero, new(10, 10)));
        var b = new Zone("b", "B", Rect2f.Create(new(10, 0), new(20, 10))) { Theme = "b" };
        Zone[] content = [a, b];
        var soundtrack = new Soundtrack(new Dictionary<string, MusicCue2D> { ["orchestra"] = MusicStreamTests.Cue(), ["rock"] = MusicStreamTests.Cue() },
            new("orchestra", "explore"), new Dictionary<string, MusicSelection> { ["b"] = new("rock", "drive") });
        var selected = new List<MusicSelection>();
        var director = new MusicDirector(soundtrack, (p, m) => selected.Add(new(p, m)));
        director.Update(content, new(1, 1), 0);
        Assert.Equal(new("orchestra", "explore"), Assert.Single(selected));
        for (var i = 0; i < 10; i++)
        {
            director.Update(content, new(i % 2 == 0 ? 11 : 9, 1), .1f);
        }

        Assert.Single(selected);
        director.Update(content, new(11, 1), 0);
        director.Update(content, new(11, 1), .8f);
        Assert.Equal(new("rock", "drive"), selected[^1]);
        director.Update(content, new(50, 50), 0);
        director.Update(content, new(50, 50), 1);
        Assert.Equal(new("orchestra", "explore"), selected[^1]);
        Assert.Null(director.CurrentZone);
        director.PieceOverride = "rock";
        director.MoodOverride = "combat";
        director.Update(content, new(1, 1), 0);
        director.Update(content, new(1, 1), 1);
        Assert.Equal(new("rock", "combat"), selected[^1]);
        Assert.Throws<ArgumentException>(() => director.PieceOverride = "missing");
        Assert.Throws<ArgumentException>(() => director.MoodOverride = "missing");
        director.PieceOverride = "auto";
        director.MoodOverride = "auto";
        director.Update(content, new(1, 1), 0);
        director.Update(content, new(1, 1), 1);
        Assert.Equal(new("orchestra", "explore"), selected[^1]);
    }

    [Fact]
    public void MusicFollowsTheZonesThemeNotItsId()
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, """
            {"version":1,"zones":[
                {"id":"zone-1","name":"A","theme":"medieval","minX":0,"minY":0,"maxX":10,"maxY":10},
                {"id":"zone-2","name":"B","theme":"medieval","minX":10,"minY":0,"maxX":20,"maxY":10},
                {"id":"medieval","name":"C","minX":20,"minY":0,"maxX":30,"maxY":10}]}
            """);
        var content = ZonesFile.Load(path);
        File.Delete(path);
        var theme = new MusicSelection("rock", "drive");
        var soundtrack = new Soundtrack(new Dictionary<string, MusicCue2D> { ["orchestra"] = MusicStreamTests.Cue(), ["rock"] = MusicStreamTests.Cue() },
            new("orchestra", "explore"), new Dictionary<string, MusicSelection> { ["medieval"] = theme });

        Assert.Equal(theme, soundtrack.ForZone(content[0]));
        Assert.Equal(theme, soundtrack.ForZone(content[1]));
        Assert.Equal(soundtrack.Default, soundtrack.ForZone(content[2]));
    }

    [Theory]
    [InlineData("crown-of-embers")]
    [InlineData("copper-circuit")]
    public void ShippedOggStemsDecodeAndLoopExactlyWithBoundedBuffers(string id)
    {
        var root = FindRoot();
        var soundtrack = Soundtrack.Load(Path.Combine(root, "Assets/Static/audio/music"));
        var cue = soundtrack.Cues[id];
        using var stream = new MusicStream2D(cue);
        stream.Restart("combat");
        var first = new float[1024 * 2];
        stream.Read(first);
        Assert.Contains(first, x => x != 0);
        var buffer = new float[997 * 2];
        var remaining = cue.LoopFrames - 1024;
        while (remaining > 0)
        {
            var count = (int)Math.Min(remaining, 997);
            stream.Read(buffer.AsSpan(0, count * 2));
            Assert.All(buffer.AsSpan(0, count * 2).ToArray(), x => Assert.True(float.IsFinite(x) && Math.Abs(x) < 1));
            remaining -= count;
        }
        Assert.Equal(0, stream.FramePosition);
        var looped = new float[first.Length];
        stream.Read(looped);
        for (var i = 0; i < first.Length; i++)
        {
            Assert.Equal(first[i], looped[i], 5);
        }
    }

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Assets/Static/audio/music")))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException("Cannot locate durable music assets.");
    }
}
