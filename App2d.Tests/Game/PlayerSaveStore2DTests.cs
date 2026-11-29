
namespace App2d.Tests.Game;

public sealed class PlayerSaveStore2DTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "app2d-save-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void SaveRoundTripsAsSmallReadableJson()
    {
        var store = NewStore();

        Assert.True(store.TrySave(new PlayerSave("ember-crossing", 27, 4)));

        Assert.Equal(new PlayerSave("ember-crossing", 27, 4), store.TryLoad());
        var json = File.ReadAllText(store.Path);
        Assert.Contains("\"level\": \"ember-crossing\"", json, StringComparison.Ordinal);
        Assert.Contains("\"savePointId\": 27", json, StringComparison.Ordinal);
        Assert.Contains("\"hitPoints\": 4", json, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingOrMalformedSaveStartsAsNewGame()
    {
        var store = NewStore();
        Assert.Null(store.TryLoad());

        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.Path, "{ definitely not valid json");

        Assert.Null(store.TryLoad());
    }

    [Fact]
    public void CompletedCampaignRoundTripsWithItsCheckpoint()
    {
        var store = NewStore();
        var completed = new PlayerSave("ember-crossing", 27, 16) { Completed = true };

        Assert.True(store.TrySave(completed));
        Assert.Equal(completed, store.TryLoad());
    }

    [Theory]
    [InlineData("{ \"level\": \"\", \"savePointId\": 1, \"hitPoints\": 5 }")]
    [InlineData("{ \"level\": \"ember-crossing\", \"savePointId\": -1, \"hitPoints\": 5 }")]
    [InlineData("{ \"level\": \"ember-crossing\", \"savePointId\": 1, \"hitPoints\": 0 }")]
    public void ASaveWithImpossibleValuesStartsAsNewGame(string json)
    {
        var store = NewStore();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.Path, json);

        Assert.Null(store.TryLoad());
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private PlayerSaveStore2D NewStore() =>
        new(Path.Combine(_directory, "save.json"));
}
