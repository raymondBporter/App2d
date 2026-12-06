using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Transforms;

/// <summary>A 2D geometry value that can express its image under a similarity transform.</summary>
public interface ITransformable2D<out TResult>
{
    TResult Transform(Similarity2D pose);
}
