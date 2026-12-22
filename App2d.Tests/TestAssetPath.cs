namespace App2d.Tests;

internal static class TestAssetPath
{
    public static string Root { get; } = Find("Runtime");

    /// <summary>The durable, hand-authored assets root (as opposed to the disposable <see cref="Root"/>).</summary>
    public static string StaticRoot { get; } = Find("Static");

    /// <summary>An object that moves along a path, for tests that need one. No level uses it.</summary>
    public static string Lift { get; } = Path.Combine(AppContext.BaseDirectory, "Game", "Data", "lift.json");

    private static string Find(string assetsSubdirectory)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "Assets", assetsSubdirectory);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            $"Assets/{assetsSubdirectory} was not found.");
    }
}
