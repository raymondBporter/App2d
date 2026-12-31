using App2d.Core.Characters.Attachments;
using App2d.Core.Geometry.Meshes;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Simulation.Player;
using System.Collections.Immutable;
using static App2d.Core.Rendering.Paints;

namespace App2d.Cast;

/// <summary>Grip-local steel shields. The decorated face points along -Z, the handle along +Z.</summary>
internal static class MetalShields
{
    internal sealed record Design(WeaponId Kind, string Name, Vector2f[] Outline, float GuardWidth)
    {
        public string PartKey => $"shields/{Kind.Id}";
        public ImmutableArray<PartCollider> Colliders { get; } = MakeColliders(Kind, Outline, GuardWidth);
    }

    public static ImmutableArray<Design> All { get; } =
    [
        new(WeaponId.Buckler, "Steel buckler", Circle(.23f), .58f),
        new(WeaponId.RoundShield, "Round shield", Circle(.435f), .48f),
        new(WeaponId.HeaterShield, "Heater shield", [
            new(0,-.56f), new(.117f,-.464f), new(.214f,-.363f), new(.293f,-.25f), new(.349f,-.12f),
            new(.383f,.025f), new(.4f,.18f), new(.4f,.48f), new(-.4f,.48f), new(-.4f,.18f),
            new(-.383f,.025f), new(-.349f,-.12f), new(-.293f,-.25f), new(-.214f,-.363f), new(-.117f,-.464f)
        ], .48f),
        new(WeaponId.TowerShield, "Tower shield", [
            new(-.35f,-.72f), new(.35f,-.72f), new(.448f,-.62f), new(.47f,0), new(.448f,.62f),
            new(.35f,.72f), new(-.35f,.72f), new(-.448f,.62f), new(-.47f,0), new(-.448f,-.62f)
        ], .47f),
    ];

    private static ImmutableArray<PartCollider> MakeColliders(WeaponId kind, Vector2f[] outline, float width)
    {
        // Gameplay sensors rotate in 2D. Narrow the face to its projected width at the raised grip,
        // allowing for the solid rim and raised boss. Guard and bash always share the same silhouette.
        var rim = ConvexPolygon2D.Create(outline.Select(p => new Vector2f(p.X * width, p.Y)));
        return [new($"{kind.Id}/rim", Layers.GuardRole, rim), new($"{kind.Id}/bash", Layers.AttackRole, rim, new(.28f, 0))];
    }

    public static void Register(GameResources resources)
    {
        foreach (var design in All)
            resources.Register(design.PartKey, () => new CharacterPart(design.PartKey, Build(design))
            {
                Colliders = design.Colliders,
            }, nameof(MetalShields));
    }

    private static Vector2f[] Circle(float radius, int sides = 32, Vector2f center = default) =>
        [.. Enumerable.Range(0, sides).Select(i => center + Radial(radius, i * MathF.Tau / sides))];

    private static Vector2f Radial(float radius, float angle) => new(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);

    private static readonly RenderMaterial2D Edge = Paint("#aabdd0", .018f, "#172534");
    private static readonly RenderMaterial2D Steel = Paint("#7990ab", .009f);
    private static readonly RenderMaterial2D Bright = Paint("#e4eff8", .008f);
    private static readonly RenderMaterial2D Dark = Paint("#3f526c", .01f);
    private static readonly RenderMaterial2D Brass = Paint("#e8b663", .009f, "#573822");
    private static readonly RenderMaterial2D Leather = Paint("#995532", .012f, "#351f1a");

    private static RenderGraphic Build(Design design)
    {
        var pieces = new List<RenderGraphic>();
        var buckler = design.Kind == WeaponId.Buckler;
        var tower = design.Kind == WeaponId.TowerShield;
        var heater = design.Kind == WeaponId.HeaterShield;
        var inset = buckler ? .84f : .9f;
        Vector2f[] Ring(float scale) => [.. design.Outline.Select(p => p * scale)];
        void Add(string name, RenderMaterial2D material, IndexedMesh3D mesh) =>
            pieces.Add(RenderGraphic.Solid(mesh, material, -.06f, name: $"{design.Kind.Id}/{name}"));
        void Plate(string name, RenderMaterial2D material, float z, float depth, params Vector2f[] outline) =>
            Add(name, material, MeshGenerators3D.Extrude([.. outline.Select(p => new Vector3f(p, z))], depth));
        void Bar(string name, RenderMaterial2D material, float z, float x, float y, float w, float h) =>
            Plate(name, material, z, .018f, new(x - w, y - h), new(x + w, y - h), new(x + w, y + h), new(x - w, y + h));
        void Rivet(Vector2f at, float z = -.058f) =>
            Plate("rivet", Brass, z, .018f, Circle(buckler ? .014f : .022f, 8, at));

        // Continuous edge, inlaid face, and a recessed-looking back with a leather grip between two lugs.
        Plate("rim", Edge, 0, .074f, design.Outline);
        Plate("back", Dark, .038f, .012f, Ring(inset));
        var handle = buckler ? .105f : .166f;
        Bar("grip", Leather, .065f, 0, 0, .035f, handle);
        foreach (var side in new[] { -1, 1 })
        {
            if (!buckler)
            {
                var span = tower ? .326f : heater ? .23f : .264f;
                Bar("strap", Steel, .049f, 0, side * handle, span, .026f);
                foreach (var x in new[] { -span + .03f, span - .03f }) Rivet(new(x, side * handle), .062f);
            }
            Bar("lug", Steel, .052f, 0, side * handle, .086f, .031f);
            Plate("pin", Brass, .068f, .02f, Circle(.018f, 8, new(.056f, side * handle)));
            Plate("pin", Brass, .068f, .02f, Circle(.018f, 8, new(-.056f, side * handle)));
        }
        Plate("face", tower || buckler ? Dark : Steel, -.042f, .018f, Ring(inset));

        if (heater)
        {
            // A two-tone field and a raised brass chevron following the point of the shield.
            Plate("half", Dark, -.054f, .009f, [.. Ring(inset).Take(8), new(0, .48f * inset)]);
            Plate("chevron", Brass, -.061f, .024f, new(-.346f, .13f), new(0, -.149f), new(.346f, .13f),
                new(.329f, .021f), new(0, -.254f), new(-.329f, .021f));
            Plate("crest", Bright, -.062f, .026f, new(0, .34f), new(-.087f, .194f), new(0, .048f), new(.087f, .194f));
            foreach (var i in new[] { 0, 3, 6, 7, 8, 9, 12 }) Rivet(design.Outline[i] * .80f);
        }
        else if (tower)
        {
            // Three vertical channels held by two broad steel bands.
            foreach (var side in new[] { -1, 1 })
            {
                Bar("flute", Steel, -.056f, side * .235f, 0, .133f, .57f);
                Bar("brace", Bright, -.071f, 0, side * .445f, .4f, .039f);
                foreach (var x in new[] { -.33f, -.135f, .135f, .33f }) Rivet(new(x, side * .445f), -.084f);
            }
            Plate("spine", Brass, -.073f, .048f, new(0, -.648f), new(.054f, -.55f), new(.054f, .55f),
                new(0, .648f), new(-.054f, .55f), new(-.054f, -.55f));
            Plate("boss-seat", Dark, -.098f, .017f, Circle(.15f, 8));
            Add("boss", Bright, Boss(.11f, -.106f, .078f));
        }
        else
        {
            if (!buckler)
            {
                Plate("band", Dark, -.055f, .015f, Circle(.322f));
                Plate("field", Steel, -.064f, .015f, Circle(.287f));
                for (var i = 0; i < 4; i++)
                {
                    var angle = i * MathF.PI / 2;
                    Plate("ray", Bright, -.076f, .014f, Radial(.11f, angle - .4f), Radial(.278f, angle),
                        Radial(.11f, angle + .4f));
                }
            }
            var count = buckler ? 6 : 12;
            for (var i = 0; i < count; i++) Rivet(Radial(buckler ? .162f : .356f, (i + .5f) * MathF.Tau / count), -.056f);
            Plate("boss-seat", buckler ? Steel : Brass, -.074f, .048f, Circle(buckler ? .126f : .145f, 16));
            Add("boss", Bright, Boss(buckler ? .102f : .116f, -.096f, .11f));
        }
        return RenderGraphic.Group([.. pieces]);
    }

    // A dished metal boss with a narrow bevel and a faceted crown. Winding faces out on both sides.
    private static IndexedMesh3D Boss(float radius, float z, float rise)
    {
        const int sides = 16;
        var points = new List<Vector3f>();
        foreach (var (width, height) in new[] { (1f, 0f), (.91f, .45f), (.58f, .82f) })
            points.AddRange(Circle(radius * width, sides).Select(p => new Vector3f(p, z - height * rise)));
        points.Add(new(0, 0, z - rise));
        var indices = new List<int>();
        for (var i = 0; i < sides; i++)
        {
            var j = (i + 1) % sides;
            for (var ring = 0; ring < 2; ring++)
            {
                int a = ring * sides + i, b = ring * sides + j;
                indices.AddRange([b, a, b + sides, a, a + sides, b + sides]);
            }
            indices.AddRange([2 * sides + j, 2 * sides + i, 3 * sides]);
            if (i > 0 && j != 0) indices.AddRange([0, i, j]);
        }
        return IndexedMesh3D.Create(points, indices);
    }
}
