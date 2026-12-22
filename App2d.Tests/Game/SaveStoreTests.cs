
namespace App2d.Tests.Game;

public sealed class PlayerSaveStore2DTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "app2d-save-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void SaveRoundTripsAsSmallReadableJson()
    {
        var store = NewStore();

        Assert.True(store.TrySave(new PlayerSave("world-1", 27, 4)));

        Assert.Equal(new PlayerSave("world-1", 27, 4), store.TryLoad());
        var json = File.ReadAllText(store.Path);
        Assert.Contains("\"level\": \"world-1\"", json, StringComparison.Ordinal);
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

    [Theory]
    [InlineData("{ \"level\": \"\", \"savePointId\": 1, \"hitPoints\": 5 }")]
    [InlineData("{ \"level\": \"world-1\", \"savePointId\": -1, \"hitPoints\": 5 }")]
    [InlineData("{ \"level\": \"world-1\", \"savePointId\": 1, \"hitPoints\": 0 }")]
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

    private SaveStore NewStore() =>
        new(Path.Combine(_directory, "save.json"));
}
