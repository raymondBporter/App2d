using App2d.Core.Validation;
using System.Runtime.CompilerServices;

namespace App2d.Views.Level;

internal static class AssetId
{
    public static void Validate(
        string id,
        [CallerArgumentExpression(nameof(id))] string? paramName = null)
    {
        Ensure.ThrowIfNullOrWhiteSpace(id, paramName);
        Ensure.ThrowIf(id[0] == '-' ||
            id[^1] == '-' ||
            id.Contains("--", StringComparison.Ordinal) ||
            id.Any(character =>
                character is not (>= 'a' and <= 'z') and
                    not (>= '0' and <= '9') and
                    not '-'),
            "Asset IDs must use lowercase kebab case.", paramName);
    }
}
