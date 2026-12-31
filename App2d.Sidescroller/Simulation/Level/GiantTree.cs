using App2d.Core.Geometry.Primitives;
using App2d.Core.Library.Materials;
using App2d.Core.Validation;
using System.Collections.Immutable;

namespace App2d.Simulation.Level;

/// <summary>Dimensions in world units. Branch lengths are measured beyond the trunk's edge.</summary>
public sealed record GiantTreeSettings
{
    public float Height { get; init; } = 1_600f;
    public float TrunkWidth { get; init; } = 192f;
    public Interval<float> BranchLength { get; init; } = Interval<float>.Create(128f, 384f);
    public Interval<float> BranchGap { get; init; } = Interval<float>.Create(64f, 96f);
    public float BranchThickness { get; init; } = 24f;
    public Interval<float> FoliageRadius { get; init; } = Interval<float>.Create(56f, 112f);

    public void Validate()
    {
        Ensure.Positive(Height);
        Ensure.Positive(TrunkWidth);
        Ensure.Positive(BranchThickness);
        ValidateRange(BranchLength, nameof(BranchLength));
        ValidateRange(BranchGap, nameof(BranchGap));
        ValidateRange(FoliageRadius, nameof(FoliageRadius));
        Ensure.LessThan(BranchThickness, BranchGap.Min);
        Ensure.GreaterThan(Height * 0.9, BranchGap.Max);
        Ensure.LessThanOrEqual((double)Height / BranchGap.Min, 256);
    }

    private static void ValidateRange(Interval<float> range, string name)
    {
        Ensure.Positive(range.Min, name);
        Ensure.GreaterThanOrEqual(range.Max, range.Min, name);
        Ensure.Finite(range.Length, name);
    }
}

/// <summary>A horizontal, flat-topped limb. Side is -1 for left or +1 for right.</summary>
public readonly record struct GiantTreeBranch(Rect2f Bounds, int Side);

/// <summary>
/// Immutable seeded level geometry, with branch tops on tile lines. Simulation and rendering share these exact tops;
/// decorative randomness never changes the platforms. The trunk is background scenery.
/// </summary>
public sealed class GiantTree
{
    public static MaterialProfile Profile => MaterialProfiles.Get(Material.Wood).Scaled(22);
    private const float TileSize = 32f;

    /// <summary>The tree that stands at a place. Its sizes and limbs follow from the position alone, so a tree can be saved as just that.</summary>
    public static GiantTree At(Vector2f root)
    {
        // Scattered, because Random's first values step evenly with evenly spaced seeds.
        var place = (ulong)BitConverter.SingleToUInt32Bits(root.X) << 32 | BitConverter.SingleToUInt32Bits(root.Y);
        var random = new Random((int)(unchecked(place * 0x9E3779B97F4A7C15) >> 32));
        var settings = new GiantTreeSettings { Height = random.Next(44, 63) * TileSize, TrunkWidth = random.Next(5, 9) * TileSize };
        return new(root, settings, random.Next());
    }

    public GiantTree(Vector2f root, GiantTreeSettings settings, int seed)
    {
        Ensure.Finite(root);
        Ensure.NotNull(settings);
        settings.Validate();
        Root = root;
        Settings = settings;
        Seed = seed;
        TrunkBounds = Rect2f.Create(root - new Vector2f(settings.TrunkWidth * 0.75f, 0),
            root + new Vector2f(settings.TrunkWidth * 0.75f, settings.Height));
        var crownRadius = Math.Max(settings.TrunkWidth, settings.FoliageRadius.Max * 1.7f);
        var reach = Math.Max(settings.TrunkWidth * 0.5f + settings.BranchLength.Max + settings.FoliageRadius.Max * 1.2f,
            crownRadius * 1.8f) + 12f;
        Bounds = Rect2f.Create(root - new Vector2f(reach, settings.FoliageRadius.Max * 0.6f + 12f),
            root + new Vector2f(reach, settings.Height + crownRadius * 1.1f + 12f));
        Ensure.Finite(Bounds.Min);
        Ensure.Finite(Bounds.Max);
        Ensure.Finite(TrunkBounds.Min);
        Ensure.Finite(TrunkBounds.Max);

        var random = new Random(seed);
        var branches = ImmutableArray.CreateBuilder<GiantTreeBranch>();
        var side = random.Next(2) == 0 ? -1 : 1;
        var height = Sample(settings.BranchGap, random);
        while (height < settings.Height * 0.9f)
        {
            AddBranch(side, height);
            if (random.NextSingle() < 0.3f)
            {
                AddBranch(-side, height);
            }

            if (random.NextSingle() < 0.65f)
            {
                side = -side;
            }

            height += Sample(settings.BranchGap, random);
        }
        Branches = branches.ToImmutable();

        void AddBranch(int direction, float y)
        {
            var startX = root.X + direction * settings.TrunkWidth * 0.15f;
            var endX = root.X + direction * (settings.TrunkWidth * 0.5f + Sample(settings.BranchLength, random));
            var top = MathF.Floor((root.Y + y) / TileSize + 0.5f) * TileSize;
            branches.Add(new(Rect2f.Create(new(Math.Min(startX, endX), top - settings.BranchThickness),
                new(Math.Max(startX, endX), top)), direction));
        }
    }

    public Vector2f Root { get; }
    public int Seed { get; }
    public GiantTreeSettings Settings { get; }
    public Rect2f TrunkBounds { get; }
    /// <summary>Includes the canopy and a margin for leaf motion, even when the root is off-screen.</summary>
    public Rect2f Bounds { get; }
    public ImmutableArray<GiantTreeBranch> Branches { get; }

    private static float Sample(Interval<float> range, Random random) => random.NextFloat(range.Min, range.Max);
}
