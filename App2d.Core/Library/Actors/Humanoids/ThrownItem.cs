using App2d.Core.Characters;

namespace App2d.Core.Library.Actors.Humanoids;

/// <summary>The clip decides when a thrown item is in hand. With no throw playing it stays hidden inside its carrier.</summary>
public static class ThrownItem
{
    public const string Slot = "thrown-item";
    public const string Held = "held";

    public static Worn Animate(Worn item) => item with
    {
        Name = Slot,
        Pieces = [.. item.Pieces.Select(piece => piece with { StateSlot = Slot, ShownOnlyIn = Held })]
    };
}
