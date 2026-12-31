using App2d.Core.Kinematics;

namespace App2d.Core.Library.Actors.Snakes;

/// <summary>A tail-to-head spine. Each segment aims along the next bone, leaving the head free to turn.</summary>
public static class SnakeSkeleton
{
    public const int Segments = 18;
    public const JointId Head = (JointId)Segments, Jaw = Head + 1;
    public const MountId Face = (MountId)Segments, Chin = Face + 1;
    public static Skeleton2D Skeleton { get; } = Build();

    internal static float Radius(int i) => MathF.Min(.245f, .044f + .027f * i);

    internal static Vector2f Rest(int i)
    {
        var neck = MathF.Max(0, (i - 13) / 5f);
        return new(-2.16f + .18f * i, Radius(i) + .44f * neck * neck);
    }

    private static Skeleton2D Build()
    {
        var joints = new Joint2D[Segments + 2];
        var mounts = new Mount2D[joints.Length];
        for (var i = 0; i <= Segments; i++)
        {
            var id = (JointId)i;
            var name = id == Head ? "head" : $"spine-{i}";
            joints[i] = new(name, i == 0 ? Skeleton2D.NoParent : id - 1, new(Rest(i) - (i == 0 ? default : Rest(i - 1))));
            mounts[i] = id == Head ? Mount2D.On("face", Head) : Mount2D.Aimed(name, id, id + 1);
        }
        joints[(int)Jaw] = new("jaw", Head, new(new(.02f, -.07f)));
        mounts[(int)Chin] = Mount2D.On("chin", Jaw);
        return new(joints) { Mounts = [.. mounts] };
    }
}
