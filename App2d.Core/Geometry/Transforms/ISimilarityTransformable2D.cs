using App2d.Core.Mathematics.Transforms;

namespace App2d.Core.Geometry.Transforms;

/// <summary>A geometry value that can express its image under a similarity.</summary>
public interface ISimilarityTransformable2D<out TResult>
{
    TResult Transform(Similarity2D pose);
}
