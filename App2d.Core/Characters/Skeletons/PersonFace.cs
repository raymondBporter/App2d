using App2d.Core.Animation;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry;
using App2d.Core.Geometry.Curves;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Mathematics.Curves;
using System.Collections.Immutable;

namespace App2d.Core.Characters.Skeletons;

/// <summary>The person's face, for the head mount of <see cref="PersonSkeleton"/>: eyes, brows and a mouth, and every expression they can make.</summary>
public static class PersonFace
{
    public const string Slot = "face";
    public const string Default = "relaxed";
    public const float WinceSeconds = .38f;
    private const float Layer = -.122f;
    private const int CurveSegments = 32;
    private static readonly Vector2f Origin = new(.065f, 0);

    private sealed record Piece(string Name, AttachmentMaterial Material, float Layer = 0);
    private sealed record Look(string Name, bool Blinks, params ImmutableArray<(string Piece, IGeometryValue2D Geometry)> Shows);

    private static readonly ImmutableArray<Piece> Pieces =
        [
            new("left-pupil", new() { Fill = "#222b32" }),
            new("left-white", new() { Fill = "#ffffff" }, -0.002f),
            new("left-dot", new() { Fill = "#222b32" }, -0.004f),
            new("left-lid", new() { Fill = "#222b32", StrokeWidth = 0.027f }),
            new("left-cross", new() { Fill = "#222b32" }),
            new("left-brow", new() { Fill = "#222b32", StrokeWidth = 0.0324f }),
            new("right-pupil", new() { Fill = "#222b32" }),
            new("right-white", new() { Fill = "#ffffff" }, -0.002f),
            new("right-dot", new() { Fill = "#222b32" }, -0.004f),
            new("right-lid", new() { Fill = "#222b32", StrokeWidth = 0.027f }),
            new("right-cross", new() { Fill = "#222b32" }),
            new("right-brow", new() { Fill = "#222b32", StrokeWidth = 0.0324f }),
            new("mouth", new() { Fill = "#222b32", StrokeWidth = 0.0311f }),
            new("mouth-open", new() { Fill = "#222b32" }),
        ];
    private static readonly ImmutableArray<Look> Looks =
        [
            new("relaxed", true,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0252f, 0.0377f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0252f, 0.0377f)),
                ("mouth", Curve(-0.047f, -0.116f, 0.065f, -0.116f, 0.177f, -0.116f))),
            new("happy", false,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0252f, 0.0377f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0252f, 0.0377f)),
                ("mouth", Curve(-0.047f, -0.116f, 0.065f, -0.1876f, 0.177f, -0.116f))),
            new("focused", true,
                ("left-pupil", Ellipse(-0.0442f, 0.0696f, 0.0252f, 0.0377f)),
                ("right-pupil", Ellipse(0.1854f, 0.0696f, 0.0252f, 0.0377f)),
                ("mouth", Curve(-0.047f, -0.116f, 0.065f, -0.0885f, 0.177f, -0.116f))),
            new("determined", false,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0252f, 0.0113f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0252f, 0.0113f)),
                ("mouth", Curve(-0.0302f, -0.116f, 0.065f, -0.0885f, 0.1602f, -0.116f))),
            new("angry", false,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0252f, 0.0264f)),
                ("left-brow", Line(-0.103f, 0.2059f, 0.0034f, 0.1305f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0252f, 0.0264f)),
                ("right-brow", Line(0.1266f, 0.1305f, 0.233f, 0.2059f)),
                ("mouth", Curve(-0.047f, -0.116f, 0.065f, -0.0168f, 0.177f, -0.116f))),
            new("worried", true,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0252f, 0.0377f)),
                ("left-brow", Line(-0.103f, 0.1488f, 0.0034f, 0.2016f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0252f, 0.0377f)),
                ("right-brow", Line(0.1266f, 0.2016f, 0.233f, 0.1488f)),
                ("mouth", Curve(-0.019f, -0.116f, 0.065f, -0.0168f, 0.149f, -0.116f))),
            new("surprised", false,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0493f, 0.0822f)),
                ("left-white", Ellipse(-0.0498f, 0.0696f, 0.0379f, 0.0691f)),
                ("left-dot", Ellipse(-0.0498f, 0.0696f, 0.0145f, 0.015f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0493f, 0.0822f)),
                ("right-white", Ellipse(0.1798f, 0.0696f, 0.0379f, 0.0691f)),
                ("right-dot", Ellipse(0.1798f, 0.0696f, 0.0145f, 0.015f)),
                ("mouth-open", Ellipse(0.065f, -0.1218f, 0.0616f, 0.0597f))),
            new("panic", false,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0493f, 0.1005f)),
                ("left-white", Ellipse(-0.0498f, 0.0696f, 0.0379f, 0.0844f)),
                ("left-dot", Ellipse(-0.0498f, 0.0696f, 0.0119f, 0.0123f)),
                ("left-brow", Line(-0.103f, 0.1828f, 0.0034f, 0.2092f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0493f, 0.1005f)),
                ("right-white", Ellipse(0.1798f, 0.0696f, 0.0379f, 0.0844f)),
                ("right-dot", Ellipse(0.1798f, 0.0696f, 0.0119f, 0.0123f)),
                ("right-brow", Line(0.1266f, 0.2092f, 0.233f, 0.1828f)),
                ("mouth-open", Ellipse(0.065f, -0.1218f, 0.1232f, 0.0899f))),
            new("hurt", false,
                ("left-lid", Curve(-0.0946f, 0.0754f, -0.0498f, 0.0754f, -0.005f, 0.0754f)),
                ("right-lid", Curve(0.135f, 0.0638f, 0.1798f, 0.0638f, 0.2246f, 0.0638f)),
                ("mouth-open", Ellipse(0.065f, -0.1218f, 0.1232f, 0.0333f))),
            new("strained", false,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0252f, 0.0132f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0252f, 0.0132f)),
                ("mouth", Curve(-0.0582f, -0.116f, 0.065f, -0.0499f, 0.1882f, -0.116f))),
            new("smug", false,
                ("left-pupil", Ellipse(-0.0428f, 0.0797f, 0.0252f, 0.0149f)),
                ("right-pupil", Ellipse(0.1868f, 0.0595f, 0.0252f, 0.0228f)),
                ("mouth", Curve(-0.047f, -0.1302f, 0.065f, -0.1766f, 0.177f, -0.1018f))),
            new("confused", false,
                ("left-pupil", Ellipse(-0.0568f, 0.0841f, 0.0252f, 0.0245f)),
                ("left-brow", Line(-0.103f, 0.1943f, 0.0034f, 0.1943f)),
                ("right-pupil", Ellipse(0.1728f, 0.0551f, 0.0252f, 0.0358f)),
                ("right-brow", Line(0.1266f, 0.1421f, 0.233f, 0.1421f)),
                ("mouth", Curve(-0.0022f, -0.1363f, 0.065f, -0.0664f, 0.1322f, -0.0957f))),
            new("delighted", false,
                ("left-lid", Curve(-0.0946f, 0.0696f, -0.0498f, 0.1479f, -0.005f, 0.0696f)),
                ("right-lid", Curve(0.135f, 0.0696f, 0.1798f, 0.1479f, 0.2246f, 0.0696f)),
                ("mouth-open", Ellipse(0.065f, -0.1218f, 0.1344f, 0.0748f))),
            new("tired", false,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0252f, 0.0113f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0252f, 0.0113f)),
                ("mouth", Curve(-0.0134f, -0.116f, 0.065f, -0.0444f, 0.1434f, -0.116f))),
            new("blink", false,
                ("left-lid", Curve(-0.0946f, 0.0696f, -0.0498f, 0.0696f, -0.005f, 0.0696f)),
                ("right-lid", Curve(0.135f, 0.0696f, 0.1798f, 0.0696f, 0.2246f, 0.0696f)),
                ("mouth", Curve(-0.047f, -0.116f, 0.065f, -0.116f, 0.177f, -0.116f))),
            new("knocked-out", false,
                ("left-cross", Polygon(new(-0.0878f, 0.0999f), new(-0.0791f, 0.109f), new(-0.0498f, 0.0786f), new(-0.0205f, 0.109f), new(-0.0118f, 0.0999f), new(-0.0411f, 0.0696f), new(-0.0118f, 0.0393f), new(-0.0205f, 0.0302f), new(-0.0498f, 0.0606f), new(-0.0791f, 0.0302f), new(-0.0878f, 0.0393f), new(-0.0585f, 0.0696f))),
                ("right-cross", Polygon(new(0.1418f, 0.0999f), new(0.1505f, 0.109f), new(0.1798f, 0.0786f), new(0.2091f, 0.109f), new(0.2178f, 0.0999f), new(0.1885f, 0.0696f), new(0.2178f, 0.0393f), new(0.2091f, 0.0302f), new(0.1798f, 0.0606f), new(0.1505f, 0.0302f), new(0.1418f, 0.0393f), new(0.1711f, 0.0696f))),
                ("mouth-open", Ellipse(0.065f, -0.1218f, 0.0728f, 0.0371f))),
            new("grumpy", false,
                ("left-pupil", Ellipse(-0.0498f, 0.0696f, 0.0252f, 0.0264f)),
                ("left-brow", Line(-0.103f, 0.2059f, 0.0034f, 0.1305f)),
                ("right-pupil", Ellipse(0.1798f, 0.0696f, 0.0252f, 0.0264f)),
                ("right-brow", Line(0.1266f, 0.1305f, 0.233f, 0.2059f)),
                ("mouth", Curve(-0.047f, -0.116f, 0.065f, -0.0168f, 0.177f, -0.116f))),
        ];

    private static readonly AttachmentAnimation AmbientBlink = Blink(3.7f, 3.54f, 3.62f, AttachmentPlayMode.Loop);
    private static readonly AttachmentAnimation QuickBlink = Blink(.16f, 0, .08f, AttachmentPlayMode.Once);

    private static bool IsPupil(string piece) => piece is "left-pupil" or "right-pupil";
    private static string Name(string piece) => Slot + "/" + piece;

    private static AttachmentAnimation Blink(float duration, float open, float closed, AttachmentPlayMode mode)
    {
        var scale = Track.Of<Vector2f>(new(open, Vector2f.One), new(closed, new(1, 0)), new(duration, Vector2f.One));
        return new(duration, [.. Pieces.Where(piece => IsPupil(piece.Name)).Select(piece => AttachmentTrack.ScaleEllipse(Name(piece.Name), scale))], mode);
    }

    public static AttachmentStateTrack State(Track<string> state) => new(Slot, state);

    public static Worn Wear(int mount, float size = 1, string state = Default)
    {
        var states = Looks.ToImmutableDictionary(look => look.Name, look =>
        {
            var geometry = look.Shows.ToDictionary(entry => entry.Piece, entry => entry.Geometry);
            var shown = ImmutableArray.CreateBuilder<Attachment>(geometry.Count);
            foreach (var piece in Pieces)
            {
                if (geometry.TryGetValue(piece.Name, out var value)) shown.Add(Place(piece, value, look.Blinks, mount, size));
            }
            return new AttachmentState(shown.MoveToImmutable(), look.Blinks ? AmbientBlink : null);
        });

        var wincingMouth = states["strained"].Pieces.Single(piece => piece.Name == Name("mouth"));
        var hurt = states["hurt"].Pieces.ToDictionary(piece => piece.Name);
        var clips = ImmutableDictionary<string, AttachmentAnimation>.Empty
            .Add("blink", QuickBlink)
            .Add("wince", new(WinceSeconds, [.. Pieces.Select(piece => AttachmentTrack.Replace(Name(piece.Name), hurt.GetValueOrDefault(Name(piece.Name))))]))
            .Add("mouth-wince", new(.18f, [AttachmentTrack.Replace(wincingMouth.Name, wincingMouth), AttachmentTrack.Replace(Name("mouth-open"), null)]));

        return new(Slot, mount, states[state].Pieces, Behind: []) { Animation = new(state, states, clips) };
    }

    private static Attachment Place(Piece piece, IGeometryValue2D geometry, bool blinks, int mount, float size)
    {
        Vector2f PlacePoint(Vector2f point) => Origin + (point - Origin) * size;
        var name = Name(piece.Name);
        var layer = Layer + piece.Layer;
        switch (geometry)
        {
            case Ellipse2D ellipse:
                var radii = ellipse.Radii * size;
                if (blinks && IsPupil(piece.Name)) radii *= new Vector2f(1, .8f);
                return new MountedShape(name, mount, ellipse with { Center = PlacePoint(ellipse.Center), Radii = radii }, piece.Material, layer);
            case SimplePolygon2D polygon:
                return new MountedShape(name, mount, SimplePolygon2D.Builder.Create(polygon.VertexList.Select(PlacePoint)), piece.Material, layer);
            case LineSegmentCurve2D line:
                return new MountedPath(name, mount, [PlacePoint(line.Start), PlacePoint(line.End)], piece.Material, layer);
            case IControlPointCurve<Vector2f, ICurve2D> curve:
                var placed = new Vector2f[curve.ControlPointCount];
                for (var i = 0; i < placed.Length; i++) placed[i] = PlacePoint(curve.GetControlPoint(i));
                var stroke = new Vector2f[CurveSegments + 1];
                curve.WithControlPoints(placed).Ops.Sample(stroke);
                return new MountedPath(name, mount, [.. stroke], piece.Material, layer);
            default:
                throw new InvalidDataException($"Cannot mount {geometry.Kind} on '{piece.Name}'.");
        }
    }

    /// <summary>A filled ellipse: its centre, then its two radii.</summary>
    private static Ellipse2D Ellipse(float x, float y, float radiusX, float radiusY) => Ellipse2D.Builder.Create(new(radiusX, radiusY), new(x, y));

    /// <summary>A curved stroke: its start, the point it bends toward, and its end.</summary>
    private static QuadraticBezier2D Curve(float startX, float startY, float bendX, float bendY, float endX, float endY) =>
        QuadraticBezier2D.Builder.Create(new(startX, startY), new(bendX, bendY), new(endX, endY));

    /// <summary>A straight stroke from one point to another.</summary>
    private static LineSegmentCurve2D Line(float startX, float startY, float endX, float endY) => LineSegmentCurve2D.Builder.Create(new(startX, startY), new(endX, endY));

    /// <summary>A filled polygon through its corners.</summary>
    private static SimplePolygon2D Polygon(params Vector2f[] corners) => SimplePolygon2D.Builder.Create(corners);

}
