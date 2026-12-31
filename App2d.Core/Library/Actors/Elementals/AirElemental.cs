using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Rendering;
using System.Collections.Immutable;

namespace App2d.Core.Library.Actors.Elementals;

/// <summary>A single rotating funnel with a second mount for anything that rides the wind.</summary>
public static class AirElemental
{
    public const JointId Funnel = (JointId)0;
    public const MountId Wind = (MountId)0, Spark = (MountId)1;

    public static Skeleton2D Skeleton { get; } = new(new Joint2D("funnel", Skeleton2D.NoParent, default))
    {
        Mounts = [Mount2D.On("wind", Funnel), Mount2D.On("spark", Funnel, new(new(.43f, 1.25f)))]
    };

    public static ImmutableArray<Attachment> BuildBody(CollisionMask wind = default) =>
    [
        Attachment.Graphic("twister", Wind, Vortex(), stateSlot: "vortex",
            colliders: PartCollider.Optional("wind", wind,
                ConvexPolygon2D.Create([new(-.12f, .1f), new(.12f, .1f), new(.68f, 1.8f), new(-.68f, 1.8f)])))
    ];

    public static SkeletonClip2D Swirl { get; } = new("swirl", 1.2f, loop: true)
    {
        Joints = [new(Funnel, Turn: Track.Angle(new(0, -.06f), new(.6f, .06f), new(1.2f, -.06f)))]
    };

    public static SkeletonClip2D GatherStorm { get; } = new("gather-storm", .6f)
    {
        Joints = [new(Funnel, Turn: Track.Angle(new(0, 0), new(.45f, .14f), new(.6f, -.2f)))]
    };

    public static SkeletonClip2D Dissipate { get; } = new("dissipate", .55f)
    {
        AttachmentStates = [new("vortex", Track.Held<string>(new(0, "weak"), new(.18f, "gust"), new(.38f, "dust")))]
    };

    // A column of overlapping crescents. Their tips reach out past the core and curl
    // upwards. Dust and glints pass alternately in front of and behind the wind.
    public static RenderGraphic Vortex() => RenderGraphic.Dynamic(Rect2f.Create(new(-1.3f, 0), new(1.3f, 2.25f)),
        static (mesh, frame, layer, in context) =>
        {
            var time = context.Time;
            var count = context.State switch { "weak" => 6, "gust" => 3, "dust" => 1, _ => 9 };
            var previous = mesh.Layer;
            for (var i = 0; i < count; i++)
            {
                var t = i / 8f;
                var phase = time * 7 - i * .85f;
                var x = .12f * MathF.Sin(phase * .65f);
                var y = .09f + t * 1.69f + .023f * MathF.Cos(phase);
                var w = .14f + t * .72f;
                var h = .085f + t * .097f;
                var z = layer - i * .012f;
                RenderGraphic.PaintEllipse(mesh, new(x, y), new(w, h), frame, new(53, 75, 114), z);
                RenderGraphic.PaintEllipse(mesh, new(x, y + .046f), new(w * .96f, h * .9f), frame, new(176, 210, 231), z - .001f);
                RenderGraphic.PaintEllipse(mesh, new(x, y + .055f), new(w * .76f, h * .68f), frame, new(63, 92, 134), z - .002f);

                // Sweep a tapered band across the front, with a thin white crest.
                Vector3f low = default, middle = default, high = default;
                for (var j = 0; j <= 24; j++)
                {
                    var u = j / 12f - 1;
                    var span = 1 - u * u;
                    var dx = w * (u * 1.28f + .19f * MathF.Sin(phase));
                    var dy = h * (.95f - span * 2.14f + u * .86f);
                    var a = frame.TransformPoint(new(x + dx, y + dy, 0));
                    var b = frame.TransformPoint(new(x + dx, y + dy + span * h * .69f, 0));
                    var c = frame.TransformPoint(new(x + dx, y + dy + span * h * 1.03f, 0));
                    if (j > 0)
                    {
                        mesh.Layer = z - .004f;
                        var shadow = new Color4b(119, 161, 202);
                        mesh.Triangle(low, a, b, shadow);
                        mesh.Triangle(low, b, middle, shadow);
                        mesh.Triangle(middle, b, c, Color4b.White);
                        mesh.Triangle(middle, c, high, Color4b.White);
                    }
                    (low, middle, high) = (a, b, c);
                }

                var orbit = MathF.Sin(phase);
                var side = MathF.Cos(phase);
                RenderGraphic.PaintEllipse(mesh, new(x + (w + .26f) * orbit, y - .15f * side), new(.065f, .028f),
                    frame, i % 2 == 0 ? Color4b.White : new(62, 80, 125), layer - .14f * side);
            }
            mesh.Layer = previous;
        }, static state => state is "weak" or "gust" or "dust");
}
