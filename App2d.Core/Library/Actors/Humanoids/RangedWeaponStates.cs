using App2d.Core.Animation;

namespace App2d.Core.Library.Actors.Humanoids;

/// <summary>Attachment states shared by the ranged clips and the artwork that displays them.</summary>
public static class RangedWeaponStates
{
    private static readonly string[] BowStages =
        ["nocked", "1/8", "1/4", "3/8", "half", "5/8", "3/4", "7/8", "full"];

    internal static AttachmentStateTrack BowDraw(float duration, bool release)
    {
        var count = BowStages.Length;
        var keys = new Key<string>[release ? count + 1 : count];
        for (var i = 0; i < count; i++) keys[i] = new(duration * i / count, BowStages[i]);
        if (release) keys[^1] = new(duration, "rest");
        return new("bow", Track.Held<string>(keys));
    }

    public static (float Draw, bool Nocked) ParseBowState(string? state)
    {
        if (string.IsNullOrEmpty(state) || state == "rest") return (0f, false);
        for (var i = 0; i < BowStages.Length; i++)
        {
            if (BowStages[i] == state) return ((float)i / (BowStages.Length - 1), true);
        }
        return (0f, false);
    }

    public static bool IsBowState(string state) => state is "" or "rest" || Array.IndexOf(BowStages, state) >= 0;

    private static readonly string[] CrossbowStages = ["1/4", "1/2", "3/4", "cocked", "loaded"];

    internal static AttachmentStateTrack CrossbowDrawTrack(float duration)
    {
        var scale = duration / 0.68f;
        return new("crossbow", Track.Held<string>(
            new(0f, "rest"),
            new(0.14f * scale, "1/4"),
            new(0.22f * scale, "1/2"),
            new(0.30f * scale, "3/4"),
            new(0.36f * scale, "cocked"),
            new(0.54f * scale, "loaded")));
    }

    internal static AttachmentStateTrack CrossbowWallShotTrack() =>
        new("crossbow", Track.Held<string>(new(0f, "loaded"), new(0.02f, "rest")));

    public static (float Draw, bool Loaded) ParseCrossbowState(string? state) => state switch
    {
        "1/4" => (0.25f, false),
        "1/2" => (0.50f, false),
        "3/4" => (0.75f, false),
        "cocked" => (1.0f, false),
        "loaded" => (1.0f, true),
        _ => (0f, false)
    };

    public static bool IsCrossbowState(string state) =>
        string.IsNullOrEmpty(state) || state == "rest" || Array.IndexOf(CrossbowStages, state) >= 0;
}
