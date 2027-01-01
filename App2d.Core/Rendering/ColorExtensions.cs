using App2d.Core.Validation;
using System.Globalization;
using System.Numerics;

namespace App2d.Core.Rendering;

/// <summary>Color operations shared by renderers. Alpha and RGB channels are stored as straight, unpremultiplied values.</summary>
public static class ColorExtensions
{
    /// <summary>Replaces alpha with a normalized value, preserving RGB.</summary>
    public static Color4b WithAlpha(this Color4b color, float alpha)
    {
        Ensure.Finite(alpha);
        color.A = (byte)MathF.Round(Realf.Clamp01(alpha) * 255f);
        return color;
    }

    /// <summary>Scales the existing alpha by a normalized opacity, preserving RGB.</summary>
    public static Color4b ScaleAlpha(this Color4b color, float opacity)
    {
        Ensure.Finite(opacity);
        color.A = (byte)(color.A * Realf.Clamp01(opacity));
        return color;
    }

    /// <summary>Scales RGB channels, preserving alpha. Results are clamped to byte range and truncated.</summary>
    public static Color4b ScaleRgb(this Color4b color, float factor)
    {
        Ensure.Finite(factor);
        color.R = (byte)Math.Clamp(color.R * factor, 0f, 255f);
        color.G = (byte)Math.Clamp(color.G * factor, 0f, 255f);
        color.B = (byte)Math.Clamp(color.B * factor, 0f, 255f);
        return color;
    }

    /// <summary>Multiplies every channel, alpha included, by a tint; a missing tint leaves the color unchanged.</summary>
    public static Color4b Multiply(this Color4b color, Color4b? tint) => tint is not { } t ? color
        : new((byte)(color.R * t.R / 255), (byte)(color.G * t.G / 255), (byte)(color.B * t.B / 255), (byte)(color.A * t.A / 255));

    /// <summary>Blends RGB toward Rec. 601 luminance (single-channel greyscale) by <paramref name="amount"/> in [0, 1], preserving alpha.</summary>
    public static Color4b Desaturate(this Color4b color, float amount = 1f)
    {
        Ensure.Finite(amount);
        amount = Realf.Clamp01(amount);
        if (amount <= 0f) return color;
        var luma = (byte)Math.Clamp((int)(color.R * 0.299f + color.G * 0.587f + color.B * 0.114f + 0.5f), 0, 255);
        if (amount >= 1f) return new(luma, luma, luma, color.A);
        return new(
            (byte)Math.Clamp((int)(color.R + (luma - color.R) * amount + 0.5f), 0, 255),
            (byte)Math.Clamp((int)(color.G + (luma - color.G) * amount + 0.5f), 0, 255),
            (byte)Math.Clamp((int)(color.B + (luma - color.B) * amount + 0.5f), 0, 255),
            color.A);
    }

    /// <summary>Parses an opaque #RRGGBB color.</summary>
    public static Color4b FromHexRgb(string hex)
    {
        Ensure.NotNull(hex);
        return TryParseRgb(hex, out var color) ? color : throw new FormatException("Expected a #RRGGBB color.");
    }

    /// <summary>Parses eight RGBA hexadecimal digits.</summary>
    public static Color4b FromHexRgba(string hex)
    {
        Ensure.NotNull(hex);
        return TryParseRgba(hex, out var color) ? color : throw new FormatException("Expected eight RGBA hexadecimal digits.");
    }

    public static bool TryParseRgb(ReadOnlySpan<char> text, out Color4b color)
    {
        if (text.Length == 7 && text[0] == '#' && uint.TryParse(text[1..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
        {
            color = new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            return true;
        }
        color = default;
        return false;
    }

    public static bool TryParseRgba(ReadOnlySpan<char> text, out Color4b color)
    {
        if (text.Length == 8 && uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgba))
        {
            color = new((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
            return true;
        }
        color = default;
        return false;
    }

    public static string ToHexRgb(this Color4b color) => $"#{color.R:x2}{color.G:x2}{color.B:x2}";
    public static string ToHexRgba(this Color4b color) => $"{color.R:x2}{color.G:x2}{color.B:x2}{color.A:x2}";

    /// <summary>Converts byte channels to normalized System.Numerics components without premultiplying alpha.</summary>
    public static Vector4 ToNumericsVector4(this Color4b color) => new Vector4(color.R, color.G, color.B, color.A) / 255;

    /// <summary>Clamps normalized System.Numerics components and rounds them to the nearest byte without premultiplying alpha.</summary>
    public static Color4b FromVector4(Vector4 color)
    {
        Ensure.Finite(color);
        color = Vector4.Clamp(color, Vector4.Zero, Vector4.One);
        return new((byte)MathF.Round(color.X * 255), (byte)MathF.Round(color.Y * 255),
            (byte)MathF.Round(color.Z * 255), (byte)MathF.Round(color.W * 255));
    }
}
