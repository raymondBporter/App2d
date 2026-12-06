using App2d.Core.Validation;

namespace App2d.Core.Geometry;

/// <summary>Checks a geometry or range value and returns that same value without boxing structs.</summary>
public static class GeometryValidation2D
{
    public static T Validated<T>(this T geometry) where T : IValidatable
    {
        // Skip the null test for structs: boxing them just to test for null allocates in debug builds.
        if (!typeof(T).IsValueType && geometry is null) throw new ArgumentNullException(nameof(geometry));
        geometry.Validate();
        return geometry;
    }

    public static T Validated<T>(this T geometry, bool allowUnbounded) where T : IUnboundedValidatable
    {
        if (!typeof(T).IsValueType && geometry is null) throw new ArgumentNullException(nameof(geometry));
        geometry.Validate(allowUnbounded);
        return geometry;
    }
}
