using App2d.Core.Animation;
using App2d.Core.Kinematics;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;
using Dragon = App2d.Core.Library.Actors.Dragons.DragonSkeleton;

namespace App2d.Core.Library.Actors.Humanoids;

public static class DemonClips
{
    // The wrist trails the elbow. Keep a slow, shallow beat when the hooves are planted.
    private static IEnumerable<JointTrack2D> Wings(params (float Time, float Beat)[] keys)
    {
        var map = DemonBody.Rig.Guest;
        yield return Wing(Dragon.NearWingShoulder, .24f, .68f);
        yield return Wing(Dragon.NearWingElbow, .14f, -.37f, .035f);
        yield return Wing(Dragon.NearWingWrist, .13f, -.38f, .07f);
        yield return Wing(Dragon.FarWingShoulder, -.16f, -.72f);
        yield return Wing(Dragon.FarWingElbow, -.12f, .34f, .035f);
        yield return Wing(Dragon.FarWingWrist, -.21f, .38f, .07f);

        JointTrack2D Wing(JointId bone, float rest, float reach, float lag = 0) =>
            new(map[bone], Turn: Track.Angle([.. keys.Select((k, i) =>
                new Key<float>(i == 0 || i == keys.Length - 1 ? k.Time : k.Time + lag, rest + reach * k.Beat))]));
    }

    public static SkeletonClip2D WithWings(SkeletonClip2D source, float beat)
    {
        var end = source.Duration;
        return new("demon-" + source.Name, end, source.Loop)
        {
            Joints = [.. source.Joints, .. Wings((0, 0), (end * .49f, beat), (end, 0))],
            Limbs = source.Limbs,
            Mounts = source.Mounts,
            Markers = source.Markers,
            Contacts = source.Contacts,
            Travel = source.Travel,
        };
    }

    // Plant both hooves, draw the sword back past the hip and cut across at waist height.
    public static SkeletonClip2D Slash { get; } = new("demon-slash", .78f)
    {
        Joints =
        [
            new(Hips, Track.Of<Vector2f>(new(0, default), new(.23f, new(-.06f, -.08f)),
                new(.4f, new(.06f, -.13f)), new(.78f, default))),
            new(Chest, Track.Of<Vector2f>(new(0, default), new(.23f, new(-.12f, 0)),
                new(.4f, new(.17f, -.035f)), new(.78f, default)),
                Track.Angle(new(0, 0), new(.23f, .1f), new(.4f, -.22f), new(.78f, 0))),
            .. Wings((0, 0), (.24f, .16f), (.47f, -.15f), (.78f, 0)),
        ],
        Limbs =
        [
            new(LeftArm, Track.Of<Vector2f>(new(0, new(.16f, .24f)), new(.23f, new(.4f, .46f)),
                new(.4f, new(-.26f, .27f)), new(.78f, new(.16f, .24f)))),
            new(RightArm, Track.Of<Vector2f>(new(0, new(.37f, .24f)), new(.23f, new(-.34f, .35f)),
                new(.32f, new(.16f, .3f)), new(.4f, new(.49f, .26f)), new(.52f, new(.46f, .18f)), new(.78f, new(.37f, .24f)))),
        ],
        Mounts = [new(SwordHand, Track.Of<Vector3f>(new(0, new(0, 0, .89f)), new(.23f, new(0, -.22f, 1.78f)),
            new(.32f, new(0, -.36f, .33f)), new(.4f, new(0, 0, -.14f)), new(.52f, new(0, .48f, -.5f)), new(.78f, new(0, 0, .89f))))],
        Contacts = [new(LeftLeg, 0, .78f, new(-.14f, 0)), new(RightLeg, 0, .78f, new(.16f, 0))],
        Markers = [new("strike", .35f), new("recover", .52f)],
    };

    public static SkeletonClip2D Cast { get; } = new("demon-fireball", 1)
    {
        Joints =
        [
            new(Chest, Move: Track.Of<Vector2f>(new(0, default), new(.68f, new(-.12f, 0)), new(1, new(.18f, -.03f)))),
            .. Wings((0, 0), (.68f, -.52f), (1, .51f)),
        ],
        Limbs =
        [
            new(LeftArm, Track.Of<Vector2f>(new(0, new(.14f,.24f)), new(.62f, new(.41f,.76f)), new(.93f, new(.68f,.33f)), new(1, new(.68f,.33f)))),
            new(RightArm, Track.Of<Vector2f>(new(0, new(.37f,.24f)), new(.65f, new(.22f,.06f)), new(1, new(.22f,.06f)))),
        ],
        Mounts = [new(SwordHand, Track.Of<Vector3f>(new(0, new(0,0,.89f)), new(.64f, new(0,0,-.68f)), new(1, new(0,0,-.68f))))],
        Contacts = [new(LeftLeg, 0, 1, new(-.13f, 0)), new(RightLeg, 0, 1, new(.14f, 0))],
    };

    // Crouch, drive up with the first downbeat, tuck the feet, then flare as the blade comes down.
    public static SkeletonClip2D Swoop { get; } = new("demon-swoop", 1.26f)
    {
        Joints =
        [
            new(Hips, Track.Of<Vector2f>(new(0,default), new(.16f,new(0,-.17f)), new(.32f,default),
                new(.82f,default), new(.95f,new(0,-.18f)), new(1.26f,default))),
            new(Chest, Track.Of<Vector2f>(new(0,default), new(.23f,new(.12f,0)), new(.54f,new(-.06f,0)),
                new(.91f,new(.3f,-.13f)), new(1.26f,default)), Track.Angle(new(0,0), new(.56f,.09f), new(.92f,-.48f), new(1.26f,0))),
            new(RightShoulder, Turn: Track.Angle(new(0,0), new(.51f,2.1f), new(.73f,2.26f), new(.91f,-.54f), new(1.26f,0))),
            .. Wings((0,0), (.15f,-.82f), (.35f,1.14f), (.57f,-.84f), (.82f,.95f), (1.05f,-.53f), (1.26f,0)),
        ],
        Limbs =
        [
            new(LeftLeg, Track.Of<Vector2f>(new(0,new(-.1f,0)), new(.18f,new(-.1f,0)), new(.48f,new(-.44f,.3f)),
                new(.78f,new(-.52f,.26f)), new(.92f,new(-.14f,0)), new(1.26f,new(-.14f,0)))),
            new(RightLeg, Track.Of<Vector2f>(new(0,new(.12f,0)), new(.18f,new(.12f,0)), new(.54f,new(.12f,.44f)),
                new(.92f,new(.18f,0)), new(1.26f,new(.18f,0)))),
            new(LeftArm, Track.Of<Vector2f>(new(0,new(.16f,.24f)), new(.52f,new(.42f,.43f)), new(.91f,new(-.24f,.23f)), new(1.26f,new(.16f,.24f)))),
            new(RightArm, Track.Of<Vector2f>(new(0,new(.37f,.24f)), new(.6f,new(.31f,.22f)), new(.74f,new(.3f,.23f)),
                new(.91f,new(.41f,.68f)), new(1.26f,new(.37f,.24f)))),
        ],
        Mounts = [new(SwordHand, Track.Of<Vector3f>(new(0,new(0,0,.89f)), new(.56f,new(.7f,-.2f,0)),
            new(.74f,new(.7f,-.2f,0)), new(.91f,new(.31f,0,0)), new(1.26f,new(0,0,.89f))))],
        Markers = [new("takeoff",.18f), new("strike",.81f), new("land",.92f), new("recover",1.04f)],
    };
}
