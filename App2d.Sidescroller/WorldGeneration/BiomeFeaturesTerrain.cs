namespace App2d.WorldGeneration;

/// <summary>
/// Builds vertical terrain features for stretched natural biomes (e.g. Plains rolling background hills
/// holding up foreground trails) and compact Areas of Interest (Graveyard stone crypts, Brute Camp wooden tower).
/// </summary>
internal static class BiomeFeaturesTerrain
{
    public static bool TryBuild(WorldPlan plan, int index, WorldCanvas canvas, int[] ground, byte tile)
    {
        var area = plan.Zones[index];
        return area.Recipe switch
        {
            "plains" => BuildPlainsRollingHills(area, canvas, ground, tile),
            "graveyard" => BuildGraveyardCrypts(area, canvas, ground, tile),
            "brute-camp" => BuildBruteCampTower(area, canvas, ground, tile),
            _ => false
        };
    }

    // =========================================================================
    // 1. PLAINS: Gently rolling Background Grassy Hills holding up Foreground Trails!
    // =========================================================================
    private static bool BuildPlainsRollingHills(ZonePlan area, WorldCanvas canvas, int[] ground, byte tile)
    {
        var random = WorldSeeds.Stream(area.GroundSeed, "plains-hills");
        int left = area.Left, end = left + area.Width, center = left + area.Width / 2;
        int saveX = center - 8;

        // Place 2 to 3 gently rolling background hills across the stretched plains, avoiding the zone borders & save shrine.
        var hillCount = area.Width >= 192 ? 3 : 2;
        var usableL = left + 16;
        var usableR = end - 16;
        var slice = (usableR - usableL) / hillCount;

        for (var i = 0; i < hillCount; i++)
        {
            var slotL = usableL + i * slice;
            var slotR = slotL + slice - 4;
            var hillW = Math.Min(slotR - slotL, random.Next(30, 42));
            if (hillW < 24) continue;
            var hillL = slotL + Math.Max(0, (slotR - slotL - hillW) / 2);
            var hillR = hillL + hillW;
            var peakH = random.Next(9, 14);

            // 1) Paint a smooth, domed grassy BACKGROUND HILL (BackWall) behind the terrain!
            //    This visually "holds up" the elevated foreground ridges so nothing floats in thin air.
            for (var x = hillL; x <= hillR; x++)
            {
                var baseRow = ground[x - left];
                var u = (float)(x - hillL) / Math.Max(1, hillR - hillL); // 0..1
                var arch = MathF.Sin(u * MathF.PI); // smooth rolling bell hill
                var topY = baseRow + (int)MathF.Round(arch * peakH);
                if (topY > baseRow)
                {
                    canvas.Hollow(x, baseRow, x, topY, tile);
                }
            }

            // 2) Add walkable FOREGROUND elevated hillcrest & gentle sloped trails perched right on the background hill!
            //    Keep the save shrine column completely clear on ground level.
            var mid = (hillL + hillR) / 2;
            var baseMid = ground[mid - left];
            var ridgeRow = baseMid + Math.Clamp(peakH - 4, 5, 9);
            var crestHalf = Math.Min(6, hillW / 6);
            var crestL = mid - crestHalf;
            var crestR = mid + crestHalf;

            // Ensure the ridge doesn't drop directly onto the save shrine
            if (saveX >= crestL - 6 && saveX <= crestR + 6)
            {
                ridgeRow = baseMid + Math.Max(6, ridgeRow - baseMid);
            }

            // Walkable solid grassy hillcrest terrace backed by the background hill!
            canvas.Rock(crestL, ridgeRow - 1, crestR, ridgeRow - 1, tile);
            // Smooth stepped earthy ramp / terrace leading UP on the left side & DOWN on the right side
            var midStepRow = baseMid + Math.Max(3, (ridgeRow - baseMid) / 2);
            var leftLedgeL = Math.Max(hillL + 4, crestL - 8);
            var leftLedgeR = crestL - 2;
            if (leftLedgeR - leftLedgeL >= 3)
            {
                canvas.Planks(leftLedgeL, leftLedgeR, midStepRow - 1, tile);
            }

            var rightLedgeL = crestR + 2;
            var rightLedgeR = Math.Min(hillR - 4, crestR + 8);
            if (rightLedgeR - rightLedgeL >= 3)
            {
                canvas.Planks(rightLedgeL, rightLedgeR, midStepRow - 1, tile);
            }

            // Gentle sloped trail up onto the hillcrest from the left side when there's room
            if (ridgeRow - midStepRow <= 4 && leftLedgeR >= leftLedgeL)
            {
                var stepUp = ridgeRow - midStepRow;
                if (stepUp > 3)
                {
                    canvas.Planks(crestL - 4, crestL - 1, ridgeRow - 3, tile);
                }
            }
            // Guarantee an easy climb down/up even on tall hills (max single-jump rise is 4 tiles!)
            if (midStepRow - baseMid > 3)
            {
                var lowStep = baseMid + 3;
                canvas.Planks(Math.Max(hillL + 2, leftLedgeL - 4), leftLedgeL + 1, lowStep - 1, tile);
                canvas.Planks(rightLedgeR - 1, Math.Min(hillR - 2, rightLedgeR + 4), lowStep - 1, tile);
            }
        }

        return true;
    }

    // =========================================================================
    // 2. GRAVEYARD (Area of Interest ~1.5 screens): 2-3 Walkable Stone Crypts/Mausoleums!
    // =========================================================================
    private static bool BuildGraveyardCrypts(ZonePlan area, WorldCanvas canvas, int[] ground, byte tile)
    {
        int left = area.Left, end = left + area.Width, center = left + area.Width / 2;
        int h = area.Plateau!.Value;
        int saveX = center - 8;

        // Measure flat graveyard plateau so structures never clip border slopes.
        var flatL = center;
        while (flatL > left + 8 && ground[flatL - 1 - left] == h) flatL--;
        var flatR = center;
        while (flatR < end - 9 && ground[flatR + 1 - left] == h) flatR++;
        if (flatR - flatL < 26) return true;

        // Structure 1 (West Stone Crypt): compact walkable mausoleum (roof at h+6)
        var westL = flatL + 2;
        var westR = Math.Min(saveX - 4, westL + 9);
        if (westR - westL >= 6)
        {
            BuildMausoleum(canvas, tile, westL, westR, h, roofRow: h + 6, ladderOnRight: true);
        }

        // Structure 2 (East Tall Gothic Mausoleum — 2 walkable stone levels rising to h+13!)
        // Leaves center (offset 0) open for the Catacombs dungeon arch & saveX (center - 8) open for Save Shrine.
        var eastL = center + 6;
        var eastR = Math.Min(flatR - 2, eastL + 14);
        if (eastR - eastL >= 9)
        {
            BuildMausoleum(canvas, tile, eastL, eastR, h, roofRow: h + 7, ladderOnRight: false);
            // Second-story gothic crypt sanctuary on top!
            var upperL = eastL + 2;
            var upperR = eastR - 2;
            BuildMausoleum(canvas, tile, upperL, upperR, h + 7, roofRow: h + 13, ladderOnRight: false);
            // Punch interior ladder shaft through the upper mausoleum floor so both levels connect cleanly
            var ladX = (upperL + upperR) / 2;
            canvas.Hollow(ladX, h + 6, ladX, h + 6, tile);
            canvas.Hollow(ladX, h + 12, ladX, h + 12, tile);
            canvas.Ladder(ladX, h, h + 12, tile);

            // Compact hidden Catacomb Crypt underneath the East Mausoleum!
            var cryptFloor = h - 10;
            canvas.Hollow(eastL - 3, cryptFloor, eastR + 1, cryptFloor + 5, tile);
            canvas.Hollow(eastL, cryptFloor + 6, eastR - 2, cryptFloor + 6, tile);
            canvas.Hollow(eastR - 1, cryptFloor, eastR - 1, h - 1, tile);
            canvas.Ladder(eastR - 1, cryptFloor, h - 1, tile);
        }

        // Optional Structure 3 (Far-West Small Stone Shrine/Bell-Arch if graveyard is >= 3 chunks wide)
        if (flatR - flatL >= 44 && westR + 2 < saveX - 3)
        {
            var archX = westR + 2;
            canvas.Planks(archX, Math.Min(saveX - 3, archX + 4), h + 3, tile);
        }

        return true;
    }

    // =========================================================================
    // 3. BRUTE CAMP (Area of Interest ~1 screen): Multi-Level Wooden Watchtower!
    // =========================================================================
    private static bool BuildBruteCampTower(ZonePlan area, WorldCanvas canvas, int[] ground, byte tile)
    {
        int left = area.Left, end = left + area.Width, center = left + area.Width / 2;
        int h = area.Plateau!.Value;

        var flatL = center;
        while (flatL > left + 6 && ground[flatL - 1 - left] == h) flatL--;
        var flatR = center;
        while (flatR < end - 7 && ground[flatR + 1 - left] == h) flatR++;
        if (flatR - flatL < 22) return true;

        // Central 3-Level Walkable Wooden Watchtower (rising 16 tiles above the camp!)
        var towerL = center - 5;
        var towerR = center + 5;

        // Timber watchtower decks (Level 1: +5, Level 2: +10, Level 3 Lookout Roof: +15)
        canvas.Planks(towerL, towerR, h + 5, tile);
        canvas.Planks(towerL + 1, towerR - 1, h + 10, tile);
        canvas.Planks(towerL, towerR, h + 15, tile);

        // Sturdy timber corner posts anchoring the entire tower to the ground!
        canvas.Post(towerL + 1, h + 15, tile);
        canvas.Post(towerR - 1, h + 15, tile);

        // Guard cabin enclosure on Level 2 -> Level 3 (back wall between +11..+14)
        canvas.Hollow(towerL + 2, h + 11, towerR - 2, h + 14, tile);

        // Continuous central timber ladder climbing all 3 stories!
        canvas.Ladder(center, h, h + 15, tile);

        // Flanking elevated wooden palisade archer walkways (+4..+5) on Left & Right of the tower!
        var leftPalL = Math.Max(flatL + 1, towerL - 9);
        var leftPalR = towerL - 2;
        if (leftPalR - leftPalL >= 4)
        {
            canvas.Planks(leftPalL, leftPalR, h + 4, tile);
            canvas.Post(leftPalL + 1, h + 4, tile);
            canvas.Post(leftPalR - 1, h + 4, tile);
            canvas.Ladder(leftPalL, h, h + 4, tile);
        }

        var rightPalL = towerR + 2;
        var rightPalR = Math.Min(flatR - 1, towerR + 9);
        if (rightPalR - rightPalL >= 4)
        {
            canvas.Planks(rightPalL, rightPalR, h + 4, tile);
            canvas.Post(rightPalL + 1, h + 4, tile);
            canvas.Post(rightPalR - 1, h + 4, tile);
            canvas.Ladder(rightPalR, h, h + 4, tile);
        }

        return true;
    }

    private static void BuildMausoleum(WorldCanvas canvas, byte tile, int left, int right, int floorRow, int roofRow, bool ladderOnRight)
    {
        // Floor + vaulted stone ceiling slab + back-walled crypt interior with open doorways
        canvas.Rock(left, floorRow - 1, right, floorRow - 1, tile);
        canvas.Rock(left, roofRow - 1, right, roofRow - 1, tile);
        canvas.Hollow(left, floorRow, right, roofRow - 2, tile);
        var lintel = Math.Min(roofRow - 2, floorRow + 4);
        if (lintel < roofRow - 1)
        {
            canvas.Rock(left, lintel, left, roofRow - 2, tile);
            canvas.Rock(right, lintel, right, roofRow - 2, tile);
        }
        // Exterior climb onto the stone crypt roof
        var ladX = ladderOnRight ? right + 1 : left - 1;
        canvas.Ladder(ladX, floorRow, roofRow - 1, tile);
    }
}
