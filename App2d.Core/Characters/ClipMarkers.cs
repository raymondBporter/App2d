using App2d.Core.Animation;

namespace App2d.Core.Characters;

/// <summary>Clip markers that change which side of the character is visible.</summary>
public static class ClipMarkers
{
    /// <summary>From this marker the character is seen from behind, until the next <see cref="ProfileView"/>.</summary>
    public const string BackView = "view-back";
    public const string ProfileView = "view-profile";

    public static bool SeenFromBehind(this SkeletonClip2D clip, float seconds) => clip.LastMarkerName(seconds, name => name is BackView or ProfileView) == BackView;

    /// <summary>Whether the clip marks any profile or back-view change.</summary>
    public static bool HasViewMarkers(this SkeletonClip2D clip)
    {
        foreach (var marker in clip.Markers)
        {
            if (marker.Name is BackView or ProfileView) return true;
        }
        return false;
    }
}
