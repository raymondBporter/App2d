using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Kinematics;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using System.Collections.Immutable;
using static App2d.Core.Library.Actors.Humanoids.PersonSkeleton;

using App2d.Core.Library.Actors.Humanoids;

namespace App2d.Core.Library.Equipment.Clothing;

/// <summary>Wizard clothes for the standard person rig, in character units.</summary>
public static class PersonWizardClothing
{
    private const string HatKey = "clothing/wizard-hat", RobeKey = "clothing/wizard-robe", CapeKey = "clothing/cape";
    // The near boot is at -.1039 (leg) - .036 (plate). Keep the skirt in front of it and behind the near sleeve.
    private const float SkirtLayer = -.15f;
    private static readonly RenderMaterial2D Violet = Cloth("#8964ab", "#50355f", "#291b3a");
    private static readonly RenderMaterial2D Brim = Cloth("#735089", "#413052", "#291b3a");
    private static readonly RenderMaterial2D Teal = Cloth("#529e9c", "#245464", "#18343c");
    private static readonly RenderMaterial2D Crimson = Cloth("#cf5567", "#8f2b50", "#4c1934");
    private static readonly RenderMaterial2D Leather = Cloth("#563849", "#322638", "#291d30");
    private static readonly RenderMaterial2D Gold = new() { Fill = "#f8d68b", GradientEnd = "#be854d" };

    // The fixed panels use the same cached 2D art in the icon and on both arms. Only hanging fabric bends.
    private static readonly RenderGraphic Bodice = RenderGraphic.Group(
        Panel("robe-bodice", Teal, -.064f, [new(-.204f, .06f), new(-.222f, .48f), new(-.16f, .62f),
            new(-.08f, .67f), new(.105f, .67f), new(.216f, .52f), new(.19f, .07f)]),
        Panel("robe-lapel", Gold, -.067f, [new(-.11f, .65f), new(-.08f, .66f), new(.111f, .48f),
            new(.03f, .105f), new(0, .105f), new(.075f, .46f)]));
    private static readonly RenderGraphic Belt = RenderGraphic.Group(
        Panel("robe-belt", Leather, SkirtLayer - .004f, [new(-.216f, .05f), new(-.21f, .119f),
            new(.209f, .119f), new(.215f, .05f)]),
        RenderGraphic.Solid(Diamond(.045f, .085f, -.02f, .048f, .043f), Gold, SkirtLayer - .006f, name: "robe-buckle"));
    private static readonly RenderGraphic Shoulder = Panel("robe-shoulder", Teal, -.059f,
        [new(-.14f, -.08f), new(-.12f, .062f), new(-.06f, .127f), new(.059f, .126f),
            new(.13f, .058f), new(.14f, -.082f), new(.065f, -.14f), new(-.075f, -.14f)]);
    private static readonly RenderGraphic UpperSleeve = Panel("robe-upper-sleeve", Teal, -.033f,
        [new(-.091f, -.07f), new(-.086f, .28f), new(.086f, .28f), new(.096f, -.045f), new(.036f, -.08f)]);
    private static readonly RenderGraphic LowerSleeve = RenderGraphic.Group(
        Panel("robe-lower-sleeve", Teal, -.031f,
            [new(-.14f, .041f), new(-.083f, .28f), new(-.055f, .36f), new(.065f, .36f),
                new(.085f, .29f), new(.105f, .064f)]),
        Panel("robe-cuff", Gold, -.033f, [new(-.14f, .041f), new(-.132f, .073f), new(.102f, .096f), new(.105f, .064f)]));

    private static RenderGraphic Panel(string name, RenderMaterial2D material, float layer, Vector2f[] points) =>
        RenderGraphic.Shape(SimplePolygon2D.Create(points), material, layer, name: name);

    private const float HemStart = .953f;
    private const float Waist = .09f, SkirtLength = .73f;
    private static readonly Vector2f CapeAnchor = new(-.15f, .58f);
    private const float CapeDrop = 1.26f, CapeTrail = .36f;
    private static readonly IndexedMesh3D Skirt = Sheet(SkirtPoint, 4, 0, HemStart);
    private static readonly IndexedMesh3D SkirtHem = Sheet(SkirtPoint, 1, HemStart, 1);
    private static readonly IndexedMesh3D Cape = Sheet(CapePoint, 10, 0, HemStart);
    private static readonly IndexedMesh3D CapeHem = Sheet(CapePoint, 1, HemStart, 1);
    private static readonly RenderGraphic Fastener =
        RenderGraphic.Solid(Diamond(0, 0, -.177f, .048f, .048f), Gold, -.07f, name: "cape-fastener");

    internal static void Register(EquipmentArt resources)
    {
        const string source = nameof(PersonWizardClothing);
        resources.RegisterPart(HatKey, BuildHat, source);
        resources.RegisterPart(RobeKey, BuildRobe, source);
        resources.RegisterPart(CapeKey, BuildCape, source);
    }

    public static Attachment Hat(MountId mount, EquipmentArt? art = null) => (art ?? EquipmentArt.Standard).Part(HatKey).Bind(mount, name: "hat-brim");

    public static RenderGraphic RobeIcon(EquipmentArt? art = null) => (art ?? EquipmentArt.Standard).Part(RobeKey).Visual;

    public static ImmutableArray<Attachment> Robe { get; } =
    [
        Attachment.Graphic("robe-bodice", BodyArt, Bodice),
        Attachment.Solid("robe-skirt", BodyArt, Skirt, Teal, SkirtLayer, PoseSkirt),
        Attachment.Solid("robe-hem", BodyArt, SkirtHem, Gold, SkirtLayer, PoseSkirt),
        Attachment.Graphic("robe-belt", BodyArt, Belt),
        Attachment.Graphic("robe-shoulder-left", LeftShoulderArt, Shoulder),
        Attachment.Graphic("robe-shoulder-right", RightShoulderArt, Shoulder),
        Attachment.Graphic("robe-upper-sleeve-left", LeftUpperArmArt, UpperSleeve),
        Attachment.Graphic("robe-upper-sleeve-right", RightUpperArmArt, UpperSleeve),
        Attachment.Graphic("robe-lower-sleeve-left", LeftForearmArt, LowerSleeve),
        Attachment.Graphic("robe-lower-sleeve-right", RightForearmArt, LowerSleeve),
    ];

    public static RenderGraphic CapeIcon(EquipmentArt? art = null) => (art ?? EquipmentArt.Standard).Part(CapeKey).Visual;

    /// <summary>The mesh is shared. The wind and the two views belong to one wearer.</summary>
    public sealed class CapeRig
    {
        private Vector2f _airflow;
        public Worn CapeArt { get; }

        public CapeRig()
        {
            var cloth = Attachment.Solid("cape-cloth", BodyArt, Cape, Crimson, .31f, Drape);
            var hem = Attachment.Solid("cape-hem", BodyArt, CapeHem, Gold, .31f, Drape);
            var clasp = Attachment.Graphic("cape-fastener", LeftShoulderArt, Fastener);
            // From behind, center the hanging cloth on the spine and leave the clasp on the hidden side.
            var back = Similarity2D.FromRotation(.29f).Translated(new(.31f, .065f));
            CapeArt = new("cape", BodyArt, [cloth, hem, clasp],
                Behind: [cloth.Transformed(back).WithLayerOffset(-.77f), hem.Transformed(back).WithLayerOffset(-.77f)]);
        }

        public void Dress(List<Attachment> drawn, CharacterPose pose, Vector2f airflow)
        {
            _airflow = airflow;
            CapeArt.AppendDrawn(drawn, pose);
        }

        private void Drape(MountId mountId, PosedSkeleton2D pose, Span<Vector3f> vertices, float time)
        {
            var mount = pose.MountFrame2D(mountId);
            var foot = MathF.Min(mount.ToLocal(pose.World[(int)LeftFoot].Translation).Y,
                mount.ToLocal(pose.World[(int)RightFoot].Translation).Y);
            var length = 1.3f - Math.Clamp(foot + .75f, 0, .52f);
            var speed = _airflow.X;
            // Compensate for the chest tipping forward in a dash so the hem still trails the wearer.
            var lean = Math.Clamp(mount.YAxis.X, 0, .8f);
            var (sin, cos) = MathF.SinCos(.29f + (.93f - .72f * lean) * speed - .35f * _airflow.Y);
            var along = new Vector2f(-sin, -cos);
            var across = new Vector2f(cos, -sin);
            foreach (ref var point in vertices)
            {
                // Rotate the flowing part across the wind. The top stays pinned at the shoulders.
                var t = (CapeAnchor.Y - point.Y) / CapeDrop;
                var x = point.X - CapeAnchor.X + CapeTrail * t;
                var wave = MathF.Sin(time * (4.2f + 3.6f * speed) - t * 7.8f + x * 4f);
                var span = Vector2f.Lerp(Vector2f.UnitX, across, t) * (x * (1 - .26f * speed * t));
                var billow = (.04f + .085f * speed) * wave * t + .22f * speed * t * (1 - t);
                var scallop = .5f * x * x + .014f * MathF.Cos(x * 26f);
                var offset = along * ((length - scallop) * t) + span + across * billow;
                point = new(CapeAnchor + offset, point.Z + .018f * wave * t);
            }
        }
    }

    private static Similarity2D SleeveIcon(int side, float height, float spread) =>
        Similarity2D.FromRotation(-side * .30f).Then(Similarity2D.FromTranslation(new(side * (.16f + spread), height)));

    private static void PoseSkirt(MountId mountId, PosedSkeleton2D pose, Span<Vector3f> vertices, float time)
    {
        var mount = pose.MountFrame2D(mountId);
        var left = mount.ToLocal(pose.World[(int)LeftKnee].Translation);
        var right = mount.ToLocal(pose.World[(int)RightKnee].Translation);
        var leftFoot = mount.ToLocal(pose.World[(int)LeftFoot].Translation);
        var rightFoot = mount.ToLocal(pose.World[(int)RightFoot].Translation);
        var lift = Math.Clamp(MathF.Min(leftFoot.Y, rightFoot.Y) + .73f, 0, .46f);
        var stride = MathF.Abs(left.X - right.X) + .5f * MathF.Abs(leftFoot.X - rightFoot.X);
        var flare = Math.Clamp(stride - .18f, 0, .8f) * .62f;
        var swing = Math.Clamp((left.X + right.X) * .32f + (leftFoot.X + rightFoot.X) * .12f, -.27f, .27f);
        foreach (ref var vertex in vertices)
        {
            var t = (Waist - vertex.Y) / SkirtLength;
            var x = (vertex.X - SkirtCenter(t)) / SkirtHalfWidth(t);
            var ripple = .018f * MathF.Sin(time * 5f + 4f * x - t * 6f);
            var edge = .05f * x * x + .014f * MathF.Cos(x * 9f);
            vertex += new Vector3f((swing + vertex.X * flare + ripple) * t * t,
                lift * t + (edge + ripple) * t * t, ripple * t);
        }
    }

    private static CharacterPart BuildHat() => new(HatKey, RenderGraphic.Group(
        RenderGraphic.Solid(Loft(28, loop: true,
            new(-.015f, .235f, .23f, .20f, Tilt: .05f), new(-.024f, .190f, .445f, .36f, .035f, .085f),
            new(-.022f, .225f, .455f, .367f, .035f, .085f), new(-.013f, .285f, .224f, .195f, Tilt: .07f)), Brim, -.16f, name: "hat-brim"),
        RenderGraphic.Solid(Loft(20, loop: false,
            new(-.015f, .24f, .242f, .217f, Tilt: .047f), new(-.008f, .34f, .224f, .192f, Tilt: .043f),
            new(-.050f, .47f, .171f, .151f, Tilt: .025f), new(-.101f, .59f, .119f, .103f),
            new(-.155f, .70f, .077f, .064f), new(-.234f, .747f, .051f, .042f),
            new(-.321f, .729f, .026f, .022f), new(-.381f, .675f, .006f, .006f)), Violet, -.16f, name: "hat-crown"),
        RenderGraphic.Solid(Loft(20, loop: false,
            new(-.014f, .271f, .246f, .226f, Tilt: .053f), new(-.010f, .337f, .230f, .205f, Tilt: .046f)), Leather, -.16f, name: "hat-band"),
        RenderGraphic.Solid(Diamond(.075f, .278f, -.229f, .047f, .042f), Gold, -.16f, name: "hat-buckle"),
        RenderGraphic.Solid(Diamond(.075f, .278f, -.241f, .024f, .020f), Violet, -.16f, name: "hat-buckle-inset")));

    private static CharacterPart BuildRobe() => new(RobeKey, RenderGraphic.Group(
        Bodice, Belt,
        RenderGraphic.Solid(Skirt, Teal, SkirtLayer, name: "robe-skirt"),
        RenderGraphic.Solid(SkirtHem, Gold, SkirtLayer, name: "robe-hem"),
        Shoulder.Transformed(SleeveIcon(-1, .59f, 0), -.06f),
        Shoulder.Transformed(SleeveIcon(1, .59f, 0), -.06f),
        UpperSleeve.Transformed(SleeveIcon(-1, .30f, .09f), -.06f),
        UpperSleeve.Transformed(SleeveIcon(1, .30f, .09f), -.06f),
        LowerSleeve.Transformed(SleeveIcon(-1, .01f, .15f), -.06f),
        LowerSleeve.Transformed(SleeveIcon(1, .01f, .15f), -.06f)));

    private static CharacterPart BuildCape() => new(CapeKey, RenderGraphic.Group(
        RenderGraphic.Solid(Cape, Crimson, .31f, name: "cape-cloth"),
        RenderGraphic.Solid(CapeHem, Gold, .31f, name: "cape-hem"),
        Fastener.Transformed(Similarity2D.FromTranslation(new(-.15f, .56f)), -.14f)));

    private static float SkirtCenter(float t) => -.045f * t * t;
    private static float SkirtHalfWidth(float t) => .20f + .13f * t;

    private static Vector3f SkirtPoint(float x, float t) =>
        new(SkirtCenter(t) + x * SkirtHalfWidth(t), Waist - SkirtLength * t,
            -.11f + .11f * x * x + .015f * MathF.Cos(9f * x));

    private static Vector3f CapePoint(float x, float t) =>
        new(CapeAnchor.X - CapeTrail * t + x * (.105f + .22f * t), CapeAnchor.Y - CapeDrop * t,
            .12f + .065f * x + (.004f + .013f * t) * MathF.Cos(x * 9f + t * 1.6f));

    // One surface per panel. Adjacent rows of cloth and trim meet on exactly the same samples.
    private static IndexedMesh3D Sheet(Func<float, float, Vector3f> point, int rows, float top, float bottom)
    {
        const int columns = 10;
        var vertices = new List<Vector3f>();
        var indices = new List<int>();
        for (var row = 0; row <= rows; row++)
        {
            var t = float.Lerp(top, bottom, (float)row / rows);
            for (var col = 0; col <= columns; col++)
            {
                var i = vertices.Count;
                vertices.Add(point(2f * col / columns - 1, t));
                if (row < rows && col < columns)
                    Quad(indices, i, i + 1, i + columns + 2, i + columns + 1);
            }
        }
        return IndexedMesh3D.Create(vertices, indices);
    }

    private static RenderMaterial2D Cloth(string light, string dark, string ink) =>
        new() { Fill = light, GradientEnd = dark, Outline = new(ink, .011f) };

    private static IndexedMesh3D Diamond(float x, float y, float z, float width, float height) =>
        MeshGenerators3D.Extrude(new Vector3f[] { new(x - width, y, z), new(x, y - height, z), new(x + width, y, z), new(x, y + height, z) }, .018f);

    private readonly record struct Ring(float X, float Y, float Width, float Depth, float Fold = 0, float Tilt = 0)
    {
        public Vector3f Point(float angle)
        {
            var (sin, cos) = MathF.SinCos(angle);
            var fold = Fold * MathF.Cos(5f * angle + 2f * Y);
            return new(X + Width * cos * (1 + fold), Y + Tilt * sin + .10f * fold, Depth * sin * (1 + fold));
        }
    }

    private static IndexedMesh3D Loft(int sides, bool loop, params Ring[] rings)
    {
        var vertices = new List<Vector3f>();
        var indices = new List<int>();
        foreach (var ring in rings)
        {
            for (var side = 0; side < sides; side++)
                vertices.Add(ring.Point(MathF.Tau * side / sides));
        }

        for (var row = 0; row < (loop ? rings.Length : rings.Length - 1); row++)
        {
            var nextRow = (row + 1) % rings.Length;
            for (var side = 0; side < sides; side++)
            {
                var nextSide = (side + 1) % sides;
                Quad(indices, row * sides + side, nextRow * sides + side, nextRow * sides + nextSide, row * sides + nextSide);
            }
        }
        if (!loop)
        {
            var bottom = vertices.Count;
            vertices.Add(new(rings[0].X, rings[0].Y, 0));
            var top = vertices.Count;
            vertices.Add(new(rings[^1].X, rings[^1].Y, 0));
            var last = (rings.Length - 1) * sides;
            for (var side = 0; side < sides; side++)
            {
                var next = (side + 1) % sides;
                indices.AddRange([bottom, side, next, top, last + next, last + side]);
            }
        }
        return IndexedMesh3D.Create(vertices, indices);
    }

    private static void Quad(List<int> indices, int a, int b, int c, int d) => indices.AddRange([a, b, c, a, c, d]);
}
