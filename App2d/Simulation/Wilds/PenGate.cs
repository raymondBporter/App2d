using App2d.Core.Library.Materials;

namespace App2d.Simulation.Wilds;

public sealed class PenGate(float x, int boards, int releaseDirection)
{
    public static MaterialProfile Profile => MaterialProfiles.Get(Material.Wood);
    public Vector2f Center { get; } = new(x, 46);
    public int ReleaseDirection { get; } = releaseDirection;
    public int Boards { get; internal set; } = boards;
    public int Initial { get; } = boards;
    public float HitAt { get; internal set; } = -10;
    public bool Open => Boards == 0;
}
