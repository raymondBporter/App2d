namespace App2d.Core.Geometry.Contacts;

// Normal points in the direction that moves the first object out of the second. Point lies on the second object's surface;
// the matching point on the first object is Point - Normal * PenetrationDepth.
public readonly record struct CollisionContact2D(Vector2f Point, Vector2f Normal, float PenetrationDepth)
{
    public Vector2f MinimumTranslationVector => Normal * PenetrationDepth;

    /// <summary>The same contact with the two objects exchanged: the point moves to the other surface and the normal reverses.</summary>
    public CollisionContact2D Flipped() => new(Point - Normal * PenetrationDepth, -Normal, PenetrationDepth);
}
