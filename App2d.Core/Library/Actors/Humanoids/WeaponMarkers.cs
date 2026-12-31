using App2d.Core.Animation;

namespace App2d.Core.Library.Actors.Humanoids;

/// <summary>Clip markers for drawing a weapon and showing the trail of a swing.</summary>
public static class WeaponMarkers
{
    /// <summary>The sword leaves the back for the hand here, and returns at <see cref="Sheathe"/>.</summary>
    public const string Draw = "sword-draw";
    public const string Sheathe = "sword-sheathe";
    /// <summary>The blade leaves a trail until the next "swoosh-end" or the clip's end. Later swings use "swoosh-2" and "swoosh-2-end".</summary>
    public const string Swoosh = "swoosh";
    public const string SwooshEnd = "swoosh-end";

    /// <summary>A clip that only sheathes holds the sword from its start.</summary>
    public static bool SwordInHand(this SkeletonClip2D clip, float seconds)
    {
        var (draw, sheathe) = (clip.Marker(Draw), clip.Marker(Sheathe));
        return (draw is { } drawn ? seconds >= drawn : sheathe is not null) && (sheathe is not { } sheathed || seconds < sheathed);
    }

    private static bool IsSwoosh(string name) => name == Swoosh || name.StartsWith(Swoosh + "-", StringComparison.Ordinal);

    /// <summary>Whether the blade is leaving a trail at a time.</summary>
    public static bool Swooshing(this SkeletonClip2D clip, float seconds) =>
        clip.LastMarkerName(seconds, IsSwoosh) is { } last && !last.EndsWith("-end", StringComparison.Ordinal);
}
