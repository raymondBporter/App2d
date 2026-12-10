using App2d.Core.Objects;
using App2d.Core.Validation;

namespace App2d.Editor;

/// <summary>Samples an object's path from a placement origin for drawing; empty when the object does not move.</summary>
internal static class ObjectPathPreview
{
    public static Vector2f[] Sample(ObjectAsset2D asset, Vector2f origin, int count = 32, float rotation = 0f)
    {
        Ensure.ThrowIfNull(asset);
        Ensure.Positive(count);
        if (asset.Motion is not { } definition)
        {
            return [];
        }

        var motion = definition.CreateMotion(origin, rotation);
        var points = new Vector2f[count + 1];
        for (var i = 0; i <= count; i++)
        {
            points[i] = motion.Position(definition.PeriodSeconds * i / count);
        }

        return points;
    }
}
