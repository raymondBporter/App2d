namespace App2d.WorldGeneration.Places;

/// <summary>A hill of flat ledges: up in a few steps, then down again.</summary>
internal sealed class Terraces : Place
{
    private const int NarrowestLedge = 3;

    public override string Id => "terraces";
    public override PlaceLevel Level => PlaceLevel.Ground;
    public override Interval<int> Width => Interval<int>.Create(24, 60);

    public override void Build(PlaceSite site)
    {
        // A stretch of level ground at each side, and as many ledges between them as there is room for.
        var stretches = (site.Width / NarrowestLedge) - 1;
        var ups = Math.Min(site.Between(3, 6), stretches / 2);
        var rises = Enumerable.Range(0, ups).Select(_ => site.Between(1, 3)).ToArray();
        var height = rises.Sum();
        var downs = Math.Min(stretches - ups, site.Between((height + 2) / 3, Math.Max((height + 2) / 3, ups)));
        var rows = new List<int> { 0 };
        foreach (var rise in rises)
        {
            rows.Add(rows[^1] + rise);
        }

        for (var i = 1; i <= downs; i++)
        {
            rows.Add(height - (height * i / downs));
        }

        if (site.Chance(0.5f))
        {
            rows.Reverse();
        }

        // The columns left over go to the ledges at random, and most of all to the top, which is a place to stand and look.
        var widths = rows.Select(_ => NarrowestLedge).ToArray();
        for (var spare = site.Width - (rows.Count * NarrowestLedge); spare > 0; spare--)
        {
            widths[site.Chance(0.3f) ? rows.IndexOf(height) : site.Random.Next(rows.Count)]++;
        }

        var x = site.Left;
        foreach (var (row, width) in rows.Zip(widths))
        {
            for (var end = x + width; x < end; x++)
            {
                site.SetGround(x, site.GroundAt(x) + row);
            }
        }
    }
}

/// <summary>A bridge of rock that the ground route walks under, with steps up one side of it to a lookout.</summary>
internal sealed class RockArch : Place
{
    private const int StepsWidth = 5;
    /// <summary>The feet of the arch stand behind the route up to this height.</summary>
    private const int Passage = 5;

    public override string Id => "rock-arch";
    public override int? WallsWithin => StepsWidth;
    public override PlaceLevel Level => PlaceLevel.Ground;
    public override Interval<int> Width => Interval<int>.Create(16, 30);
    public override bool KeepsGround => true;

    public override void Build(PlaceSite site)
    {
        var (canvas, tiles, ground) = (site.Canvas, site.Tiles, site.GroundAt(site.Left));
        var stepsAtLeft = site.Chance(0.5f);
        var (left, right) = stepsAtLeft ? (site.Left + StepsWidth, site.Right) : (site.Left, site.Right - StepsWidth);
        var top = site.Between(8, Math.Min(13, 6 + ((right - left) / 2)));
        var opening = top - site.Between(3, 4);
        var bumps = WorldSeeds.Waves(site.Random, right - left + 1, 5f);
        for (var x = left; x <= right; x++)
        {
            var across = ((2f * (x - left)) / (right - left)) - 1f;
            var under = (int)MathF.Round(opening * MathF.Sqrt(1f - (across * across)));
            var over = top - (int)MathF.Round(2.4f * MathF.Pow(MathF.Abs(across), 6f)) + (MathF.Abs(across) < 0.8f && bumps[x - left] > 0.45f ? 1 : 0);
            canvas.Rock(x, ground + Math.Max(under, Passage), x, ground + over - 1, tiles.Wall);
            if (under < Passage)
            {
                canvas.Hollow(x, ground + under, x, ground + Passage - 1, tiles.Back);
            }
        }

        var steps = stepsAtLeft ? site.Left : right + 1;
        RouteBuilder.WallSteps(canvas, steps, steps + StepsWidth - 1, ground, ground + top, tiles.Ground, wallAtLeft: !stepsAtLeft);
    }
}

/// <summary>A gap in the ground with spikes at its bottom. Whoever falls in finds a step at either side.</summary>
internal sealed class SpikePit : Place
{
    public const int Depth = 3;
    private const int Margin = 3;

    public override string Id => "spike-pit";
    public override PlaceLevel Level => PlaceLevel.Ground;
    public override Interval<int> Width => Interval<int>.Create(10, 16);

    public override void Build(PlaceSite site)
    {
        var gap = site.Between(4, Math.Min(6, site.Width - (2 * Margin)));
        var left = site.Between(site.Left + Margin, site.Right + 1 - Margin - gap);
        var right = left + gap - 1;
        for (var x = left; x <= right; x++)
        {
            site.SetGround(x, site.GroundAt(x) - (x == left || x == right ? Depth - 1 : Depth));
        }

        site.Canvas.Spikes(left + 1, right - 1, site.GroundAt(left + 1), site.Tiles.Ground);
    }
}

/// <summary>
/// What is left of a house. The ground route goes in at one door and out at the other. Inside is one floor of planks, and a beam
/// at the hole in the roof leads out onto it. In the second shape one end of the house has come down.
/// </summary>
internal sealed class SmallRuin : Place
{
    private const int Door = 4, UpperFloor = 4, WallWidth = 2, BeamLength = 3;

    public override string Id => "small-ruin";
    public override int? WallsWithin => 0;
    public override PlaceLevel Level => PlaceLevel.Ground;
    public override Interval<int> Width => Interval<int>.Create(14, 24);
    public override int Shapes => 2;
    public override bool KeepsGround => true;

    public override void Build(PlaceSite site)
    {
        var (canvas, tiles, ground) = (site.Canvas, site.Tiles, site.GroundAt(site.Left));
        var (left, right, roof) = (site.Left, site.Right, ground + site.Between(9, 10));
        var (insideLeft, insideRight) = (left + WallWidth, right - WallWidth);
        canvas.Rock(left, ground + Door, right, roof, tiles.Wall);
        canvas.Hollow(left, ground, right, ground + Door - 1, tiles.Back);
        canvas.Hollow(insideLeft, ground, insideRight, roof - 1, tiles.Back);
        foreach (var wall in new[] { left, insideRight + 1 })
        {
            if (site.Chance(0.7f))
            {
                canvas.Hollow(wall, ground + UpperFloor + 1, wall + WallWidth - 1, ground + UpperFloor + 2, tiles.Back);
            }
        }

        if (site.Shape == 0)
        {
            var hole = site.Between(4, 5);
            var from = site.Between(insideLeft + 1, insideRight - hole);
            OpenRoof(site, from, hole, roof, _ => 0f);
            canvas.Planks(insideLeft, insideRight, ground + UpperFloor - 1, tiles.Ground);
            canvas.Planks(from, from + BeamLength - 1, roof - 3, tiles.Ground);
            foreach (var corner in new[] { left, right })
            {
                canvas.Rock(corner, roof + 1, corner, roof + 1, tiles.Wall);
            }

            return;
        }

        // The end that fell lies as a heap where its door was. The roof and the upper floor stick out over the gap.
        var fallen = site.Between(site.Width / 3, site.Width / 2);
        var fellLeft = site.Chance(0.5f);
        OpenRoof(site, fellLeft ? left : right - fallen + 1, fallen, roof, i => 5f * (fellLeft ? fallen - 1 - i : i) / fallen);
        var (end, heap) = fellLeft ? (left + fallen - BeamLength, left) : (right - fallen + 1, insideRight + 1);
        canvas.Planks(fellLeft ? end - 1 : insideLeft, fellLeft ? insideRight : end + BeamLength, ground + UpperFloor - 1, tiles.Ground);
        canvas.Planks(end, end + BeamLength - 1, roof - 3, tiles.Ground);
        canvas.Hollow(heap, ground + Door, heap + WallWidth - 1, roof, null);
        for (var x = heap; x < heap + WallWidth; x++)
        {
            site.SetGround(x, ground + 1);
        }
    }

    /// <summary>Takes off some columns of the roof. The back wall below them ends in a ragged edge, lower where more has fallen.</summary>
    private static void OpenRoof(PlaceSite site, int left, int count, int roof, Func<int, float> fallen)
    {
        var rags = WorldSeeds.Waves(site.Random, count, 2f);
        for (var i = 0; i < count; i++)
        {
            site.Canvas.Hollow(left + i, roof - 1 - (int)MathF.Round(fallen(i) - rags[i]), left + i, roof, null);
        }
    }
}
