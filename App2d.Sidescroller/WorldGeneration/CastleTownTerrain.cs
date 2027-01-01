namespace App2d.WorldGeneration;

/// <summary>
/// Builds walkable multi-level castle towns and mega-cities (real stone ramparts, interior shop halls,
/// flanking towers, sky-bridges, battlements, and walkable stilt villages) with jagged winding
/// multi-level sewers carved underneath.
/// </summary>
internal static class CastleTownTerrain
{
    public static void Build(WorldPlan plan, int index, WorldCanvas canvas, int[] ground, byte tile)
    {
        var area = plan.Zones[index];
        var random = WorldSeeds.Stream(area.GroundSeed, "castle-town");
        int left = area.Left, end = left + area.Width, center = left + area.Width / 2;
        int height = area.Plateau!.Value;

        var isBigCity = area.Width >= 224;
        var isMediumTown = !isBigCity && area.Width >= 128;
        var prevRecipe = index > 0 ? plan.Zones[index - 1].Recipe : "";
        var nextRecipe = index + 1 < plan.Zones.Length ? plan.Zones[index + 1].Recipe : "";
        var isStiltVillage = !isBigCity && !isMediumTown && (prevRecipe == "swamp" || nextRecipe == "swamp");

        // Stay strictly inside the flat town plateau (never clobbering rising/falling approach ramps or Zone 0 spawn).
        var minX = index == 0 ? Math.Max(left + 10, left + ZoneLayout.EndWall + 7) : left + 10;
        var maxX = index == plan.Zones.Length - 1 ? Math.Min(end - 11, end - ZoneLayout.EndWall - 7) : end - 11;
        var cityL = center;
        while (cityL > minX && ground[cityL - 1 - left] == height) cityL--;
        var cityR = center;
        while (cityR < maxX && ground[cityR + 1 - left] == height) cityR++;

        var saveX = center - 8;

        if (isBigCity && cityR - cityL >= 110)
        {
            // TIER 3: BIG CAPITAL CITY -> Mega Castle Core (center) + Medium Townhouse Ring + Rural Suburbs (flanks)
            var coreL = Math.Max(cityL + 18, center - 47);
            var coreR = Math.Min(cityR - 18, center + 47);
            BuildMegaCastleCity(canvas, tile, coreL, coreR, center, height, saveX, random);
            BuildMediumOuterDistrict(canvas, tile, cityL, coreL, coreR, cityR, height);
            BuildWindingSewers(canvas, tile, coreL + 3, coreR - 3, center, height, levels: 5, saveX, random);
        }
        else if (isMediumTown && cityR - cityL >= 48)
        {
            // TIER 2: MEDIUM TOWN -> 2-level Fortified Stone Core (center) + Rural Suburb Outskirts (flanks)
            var coreL = Math.Max(cityL + 8, center - 24);
            var coreR = Math.Min(cityR - 8, center + 24);
            BuildMediumCoreTown(canvas, tile, coreL, coreR, center, height, saveX, random);
            BuildWindingSewers(canvas, tile, coreL + 2, coreR - 2, center, height, levels: 3, saveX, random);
        }
        else if (isStiltVillage && cityR - cityL >= 40)
        {
            // TIER 1 (Swamp): Walkable Timber Stilt Village
            BuildStiltVillage(canvas, tile, cityL, cityR, center, height, saveX);
            BuildWindingSewers(canvas, tile, cityL + 2, cityR - 2, center, height, levels: 3, saveX, random);
        }
        else if (cityR - cityL >= 36)
        {
            // TIER 1 (Rural): Pure Rural Village (mud huts + 1 elevated timber stilt barn/loft, no stone castle!)
            BuildRuralVillage(canvas, tile, cityL, cityR, center, height, saveX);
            BuildWindingSewers(canvas, tile, cityL + 2, cityR - 2, center, height, levels: 2, saveX, random);
        }
    }

    /// <summary>Medium-density walkable townhouses flanking the Big City castle walls before fading into rural suburbs.</summary>
    private static void BuildMediumOuterDistrict(
        WorldCanvas canvas, byte tile, int cityL, int coreL, int coreR, int cityR, int h)
    {
        // West Medium Townhouse (2 walkable floors) + small rural stilt granary further west
        var wHouseR = coreL - 4;
        var wHouseL = Math.Max(cityL + 10, wHouseR - 14);
        if (wHouseR - wHouseL >= 9)
        {
            BuildStoneRoom(canvas, tile, wHouseL, wHouseR, h, ceilingRow: h + 6, doorLeft: true, doorRight: true);
            canvas.Planks(wHouseL - 2, wHouseL + 1, h + 6, tile);
            canvas.Ladder(wHouseL - 1, h, h + 6, tile);
        }

        // East Medium Townhouse (2 walkable floors) + rural suburb flank further east
        var eHouseL = coreR + 4;
        var eHouseR = Math.Min(cityR - 10, eHouseL + 14);
        if (eHouseR - eHouseL >= 9)
        {
            BuildStoneRoom(canvas, tile, eHouseL, eHouseR, h, ceilingRow: h + 6, doorLeft: true, doorRight: true);
            canvas.Planks(eHouseR - 1, eHouseR + 2, h + 6, tile);
            canvas.Ladder(eHouseR + 1, h, h + 6, tile);
        }
    }

    /// <summary>Tier 2 Medium Town: compact 2-level stone keep &amp; shop core, leaving open outer flanks for rural huts.</summary>
    private static void BuildMediumCoreTown(
        WorldCanvas canvas, byte tile, int coreL, int coreR, int center, int h, int saveX, Random random)
    {
        BuildFortifiedCastleTown(canvas, tile, coreL, coreR, center, h, saveX, random);
    }

    /// <summary>Tier 1 Rural Village: open country street with mud huts and one walkable timber stilt watch-loft.</summary>
    private static void BuildRuralVillage(
        WorldCanvas canvas, byte tile, int cityL, int cityR, int center, int h, int saveX)
    {
        // Single cozy 2-tier walkable wooden stilt barn/loft on the right of the village green (keeps saveX open!)
        var loftL = Math.Max(saveX + 6, center + 1);
        var loftR = Math.Min(cityR - 4, loftL + 12);
        if (loftR - loftL >= 8)
        {
            BuildStiltDeck(canvas, tile, loftL, loftR, h + 5, ladderX: loftL + 2, h);
            BuildStiltDeck(canvas, tile, loftL + 2, loftR - 1, h + 10, ladderX: loftR - 2, h + 5);
        }
    }

    // =========================================================================
    // 1. MEGA CASTLE CITY (3-4 jagged walkable castle levels above + 5-level sewers!)
    // =========================================================================
    private static void BuildMegaCastleCity(
        WorldCanvas canvas, byte tile, int cityL, int cityR, int center, int h, int saveX, Random random)
    {
        // --- Outer Walkable Stone Gatehouses (arches on Level 0, battlements on Level 1) ---
        BuildGatehouse(canvas, tile, cityL, width: 9, h, heightAbove: 10, ladderOnRight: true);
        BuildGatehouse(canvas, tile, cityR - 8, width: 9, h, heightAbove: 11, ladderOnRight: false);

        // --- Ground-Level Market Street & Storefront Interiors (Level 0) ---
        // West Market Hall (walkable shop interior, ceiling forms Level 1 terrace at h+8)
        var westHallL = cityL + 12;
        var westHallR = saveX - 6;
        if (westHallR - westHallL >= 12)
        {
            BuildStoneRoom(canvas, tile, westHallL, westHallR, h, ceilingRow: h + 7, doorLeft: true, doorRight: true);
            BuildSteppedRamp(canvas, tile, westHallL - 3, h, rise: 3, up: true);
            canvas.Planks(westHallL - 2, westHallL, h + 6, tile);
            canvas.Planks(westHallR + 1, westHallR + 3, h + 6, tile);
            canvas.Ladder(westHallR + 2, h, h + 7, tile);
        }

        // Save Plaza around saveX (center - 8) stays open ground for Save Shrine & Horse!

        // East-Mid Guild Hall / Tavern (terrace at h+9)
        var eastHallL = center + 2;
        var eastHallR = center + 20;
        BuildStoneRoom(canvas, tile, eastHallL, eastHallR, h, ceilingRow: h + 8, doorLeft: true, doorRight: true);
        BuildSteppedRamp(canvas, tile, center - 3, h, rise: 3, up: true);
        canvas.Planks(center, eastHallL + 1, h + 6, tile);
        canvas.Planks(eastHallR + 1, eastHallR + 4, h + 7, tile);
        canvas.Ladder(eastHallR + 2, h, h + 8, tile);

        // East Bazaar Arcade (terrace at h+7)
        var bazaarL = center + 25;
        var bazaarR = cityR - 11;
        if (bazaarR - bazaarL >= 10)
        {
            BuildStoneRoom(canvas, tile, bazaarL, bazaarR, h, ceilingRow: h + 6, doorLeft: true, doorRight: true);
            canvas.Planks(bazaarR + 1, cityR - 9, h + 6, tile);
            canvas.Ladder(bazaarR + 1, h, h + 9, tile);
        }

        // --- Level 1 -> Level 2: Giant Stone Curtain Walls, Flanking Towers & Upper Shops ---
        // West Keep Tower (hollow walkable 3-story tower rising to h+24!)
        var westTowerL = westHallL + 4;
        BuildWalkableTower(canvas, tile, westTowerL, width: 10, baseRow: h + 8, topRow: h + 24, openLeft: true, openRight: true);

        // High Stone Sky-Bridge spanning over the Save Plaza (h+17) so you can cross above!
        BuildStoneArchBridge(canvas, tile, westTowerL + 10, eastHallL - 1, h + 17, h + 17);
        canvas.Planks(saveX - 3, saveX + 3, h + 12, tile);
        canvas.Ladder(saveX + 3, h, h + 17, tile);

        // East-Mid Upper Guardhouse & Royal Terrace (h+9 -> h+17)
        BuildStoneRoom(canvas, tile, eastHallL + 1, eastHallR - 1, h + 9, ceilingRow: h + 17, doorLeft: true, doorRight: true);

        // East Watch Tower (hollow walkable tower rising to h+23)
        var eastTowerL = bazaarL + 2;
        if (eastTowerL + 10 <= cityR - 10)
        {
            BuildWalkableTower(canvas, tile, eastTowerL, width: 10, baseRow: h + 7, topRow: h + 23, openLeft: true, openRight: true);
            BuildStoneArchBridge(canvas, tile, eastHallR, eastTowerL - 1, h + 17, h + 16);
            canvas.Planks(eastTowerL + 10, cityR - 9, h + 14, tile);
        }

        // --- Level 3: THE CROWNING CITADEL KEEP & SPIRE ROOFTOPS (h+18 up to h+34!) ---
        var keepL = center - 12;
        var keepR = center + 16;
        BuildStoneRoom(canvas, tile, keepL, keepR, h + 18, ceilingRow: h + 26, doorLeft: true, doorRight: true);
        // Interior grand hall balcony planks
        canvas.Planks(keepL + 3, keepL + 9, h + 22, tile);
        canvas.Planks(keepR - 9, keepR - 3, h + 22, tile);

        // Stepped Jagged Belfry / High Keep Crown (h+27 -> h+34) built BEFORE punching the vertical ladder hatch!
        var crownL = center - 5;
        var crownR = center + 9;
        BuildStoneRoom(canvas, tile, crownL, crownR, h + 27, ceilingRow: h + 33, doorLeft: true, doorRight: true);
        // Continuous climb hatch from Grand Hall (h+18) -> Belfry (h+27) -> Crown Roof (h+34)!
        canvas.Hollow(center + 1, h + 26, center + 1, h + 26, tile);
        canvas.Hollow(center + 1, h + 33, center + 1, h + 33, tile);
        canvas.Ladder(center + 1, h + 18, h + 33, tile);

        // High Sky-Catwalks tying the Citadel Roof (h+26..h+27) across to West Keep Tower & East Watch Tower!
        if (keepL - (westTowerL + 10) >= 2)
        {
            canvas.Planks(westTowerL + 10, keepL - 1, h + 24, tile);
        }
        if (eastTowerL - (keepR + 1) >= 2)
        {
            canvas.Planks(keepR + 1, eastTowerL - 1, h + 23, tile);
        }

        AddMerlonSteps(canvas, tile, crownL, crownR, h + 34, random);
    }

    // =========================================================================
    // 2. FORTIFIED CASTLE TOWN (48-tile flat plateau: 3 jagged levels above + 4-level sewer!)
    // =========================================================================
    private static void BuildFortifiedCastleTown(
        WorldCanvas canvas, byte tile, int cityL, int cityR, int center, int h, int saveX, Random random)
    {
        // Compact left & right stone gatehouses (walkable arches + roof ladders)
        BuildGatehouse(canvas, tile, cityL, width: 7, h, heightAbove: 9, ladderOnRight: true);
        BuildGatehouse(canvas, tile, cityR - 6, width: 7, h, heightAbove: 10, ladderOnRight: false);

        // Ground-floor Shop / Tavern on the right half (keeps saveX at center - 8 open plaza!)
        var shopL = center;
        var shopR = cityR - 9;
        if (shopR - shopL >= 10)
        {
            BuildStoneRoom(canvas, tile, shopL, shopR, h, ceilingRow: h + 7, doorLeft: true, doorRight: true);
            BuildSteppedRamp(canvas, tile, center - 4, h, rise: 3, up: true);
            canvas.Planks(center - 1, shopL, h + 6, tile);
            canvas.Planks(shopR + 1, cityR - 7, h + 7, tile);
            canvas.Ladder(shopR + 1, h, h + 8, tile);
        }

        // Level 2: Central Walkable Stone Keep & High Bridge (h+8 -> h+15)
        var keepL = center - 3;
        var keepR = Math.Min(cityR - 8, center + 14);
        BuildStoneRoom(canvas, tile, keepL, keepR, h + 8, ceilingRow: h + 15, doorLeft: true, doorRight: true);

        // Stone Sky-Bridge linking Left Gatehouse roof across over the Save Plaza to the Keep!
        BuildStoneArchBridge(canvas, tile, cityL + 7, keepL - 1, h + 9, h + 9);
        canvas.Ladder(saveX + 3, h, h + 9, tile);

        // Level 3: Crowning Watchtower Spire (h+16 -> h+22) built BEFORE punching the vertical ladder hatch!
        var topL = center + 1;
        var topR = Math.Min(keepR - 1, center + 10);
        if (topR - topL >= 6)
        {
            BuildStoneRoom(canvas, tile, topL, topR, h + 16, ceilingRow: h + 21, doorLeft: true, doorRight: true);
            var shaftX = topL + 4;
            canvas.Hollow(shaftX, h + 15, shaftX, h + 15, tile);
            canvas.Hollow(shaftX, h + 21, shaftX, h + 21, tile);
            canvas.Ladder(shaftX, h + 8, h + 21, tile);
            AddMerlonSteps(canvas, tile, topL, topR, h + 22, random);
        }
        else
        {
            canvas.Hollow(center + 5, h + 15, center + 5, h + 15, tile);
            canvas.Ladder(center + 5, h + 8, h + 15, tile);
        }
    }

    // =========================================================================
    // 3. WALKABLE STILT VILLAGE (Reedhaven — 3 elevated timber stilt tiers!)
    // =========================================================================
    private static void BuildStiltVillage(
        WorldCanvas canvas, byte tile, int cityL, int cityR, int center, int h, int saveX)
    {
        // Tier 1 timber stilt boardwalks (h+6..h+7)
        BuildStiltDeck(canvas, tile, cityL + 2, saveX - 3, h + 6, ladderX: cityL + 4, h);
        BuildStiltDeck(canvas, tile, center, cityR - 2, h + 7, ladderX: center + 3, h);
        canvas.Planks(saveX - 2, center - 1, h + 6, tile);

        // Tier 2 elevated stilt huts & bridges (h+12..h+13)
        BuildStiltDeck(canvas, tile, cityL + 6, center - 2, h + 12, ladderX: cityL + 9, h + 6);
        BuildStiltDeck(canvas, tile, center + 3, cityR - 5, h + 13, ladderX: center + 12, h + 7);
        canvas.Planks(center - 1, center + 2, h + 12, tile);

        // Tier 3 central high lookout platform & cabin (h+18..h+24)
        var topL = center - 8;
        var topR = center + 10;
        BuildStiltDeck(canvas, tile, topL, topR, h + 18, ladderX: center + 1, h + 12);
        canvas.Hollow(topL + 3, h + 19, topR - 3, h + 23, tile);
        canvas.Rock(topL + 2, h + 24, topR - 2, h + 24, tile);
        canvas.Planks(topL - 1, topL + 1, h + 21, tile);
        canvas.Planks(topL, topL + 2, h + 24, tile);
    }

    // =========================================================================
    // 4. WINDING, JAGGED MULTI-LEVEL SEWERS (3 to 5 approximate levels deep!)
    // =========================================================================
    private static void BuildWindingSewers(
        WorldCanvas canvas, byte tile, int sewerL, int sewerR, int center, int h, int levels, int saveX, Random random)
    {
        var span = sewerR - sewerL;
        if (span < 28) return;

        var levelSpans = new (int Left, int Right, int[] Floors)[levels];
        // Thick solid foundation (19 tiles) keeps the sewer completely hidden below the castle streets!
        var depth = 19;
        var levelStep = levels >= 5 ? 12 : 12;

        for (var lvl = 0; lvl < levels; lvl++)
        {
            var baseFloor = Math.Max(10, h - depth);
            // Alternate & shift horizontal extent per level so the sewer snakes left-right instead of stacking rectangles!
            var insetL = lvl == 0 ? 1 : random.Next(1, Math.Max(3, span / 6));
            var insetR = lvl == 0 ? 1 : random.Next(1, Math.Max(3, span / 6));
            if (lvl % 2 == 1) insetL += Math.Min(8, span / 8);
            else if (lvl > 0) insetR += Math.Min(8, span / 8);

            var l = Math.Clamp(sewerL + insetL, sewerL, center - 8);
            var r = Math.Clamp(sewerR - insetR, center + 8, sewerR);
            if (r - l < 22)
            {
                l = Math.Max(sewerL, center - 12);
                r = Math.Min(sewerR, center + 12);
            }

            var floors = CarveJaggedTunnel(canvas, tile, l, r, baseFloor, lvl, levels, random);
            levelSpans[lvl] = (l, r, floors);
            depth += levelStep;
        }

        // Carve the grand vaulted Undercroft Cistern chamber on the deepest level FIRST so shafts & ladders stay intact!
        var deepest = levelSpans[^1];
        var vaultMid = (deepest.Left + deepest.Right) / 2;
        var vaultHalf = Math.Min(12, (deepest.Right - deepest.Left) / 2 - 3);
        if (vaultHalf >= 6)
        {
            var vFloor = int.MaxValue;
            for (var vx = vaultMid - vaultHalf; vx <= vaultMid + vaultHalf; vx++)
                vFloor = Math.Min(vFloor, deepest.Floors[vx - deepest.Left]);
            canvas.Hollow(vaultMid - vaultHalf, vFloor, vaultMid + vaultHalf, vFloor + 5, tile);
            canvas.Hollow(vaultMid - vaultHalf + 3, vFloor + 6, vaultMid + vaultHalf - 3, vFloor + 7, tile);
            canvas.Hollow(vaultMid - vaultHalf + 6, vFloor + 8, vaultMid + vaultHalf - 6, vFloor + 8, tile);
            for (var vx = vaultMid - vaultHalf; vx <= vaultMid + vaultHalf; vx++)
                deepest.Floors[vx - deepest.Left] = vFloor;
            canvas.Planks(vaultMid - vaultHalf + 2, vaultMid - 3, vFloor + 3, tile);
            canvas.Planks(vaultMid + 3, vaultMid + vaultHalf - 2, vFloor + 3, tile);
            canvas.Planks(vaultMid - 4, vaultMid + 4, vFloor + 6, tile);
        }

        // --- ONE SINGLE HIDDEN BASEMENT ENTRANCE ---
        // A tiny tucked-away 1-tile ladder drops from inside a ground room into a quiet cellar (h - 8),
        // and a second hidden ladder in the far corner of that cellar descends deep into Sewer Level 1 (h - 19)!
        var l0 = levelSpans[0];
        var hatchX = Math.Clamp(center + (levels >= 5 ? 16 : 8), l0.Left + 8, l0.Right - 4);
        var cellarFloor = h - 8;
        var cellarLeft = Math.Max(l0.Left + 2, hatchX - 7);
        var cellarRight = Math.Min(l0.Right - 1, hatchX + 1);
        var deepLadderX = cellarLeft + 1;
        canvas.Hollow(cellarLeft, cellarFloor, cellarRight, cellarFloor + 4, tile);
        CarveManholeShaft(canvas, tile, hatchX, cellarFloor, h);
        CarveManholeShaft(canvas, tile, deepLadderX, l0.Floors[deepLadderX - l0.Left], cellarFloor);

        // --- Winding Zig-Zag Vertical Connectors between Sewer Levels ---
        for (var lvl = 0; lvl < levels - 1; lvl++)
        {
            var upper = levelSpans[lvl];
            var lower = levelSpans[lvl + 1];
            var overlapL = Math.Max(upper.Left + 3, lower.Left + 3);
            var overlapR = Math.Min(upper.Right - 3, lower.Right - 3);
            if (overlapR - overlapL < 6) continue;

            // Primary winding shaft alternates left / right each level so you wind back and forth going down!
            var primaryX = (lvl % 2 == 0)
                ? overlapL + random.Next(2, Math.Max(3, (overlapR - overlapL) / 3))
                : overlapR - random.Next(2, Math.Max(3, (overlapR - overlapL) / 3));
            CarveSewerDropShaft(canvas, tile, primaryX, lower, upper, wideCistern: lvl == 1 || lvl == 3);

            // Secondary loop shaft on the opposite side (for big multi-route exploration & fast return!)
            if (overlapR - overlapL >= 20)
            {
                var altX = (lvl % 2 == 0)
                    ? overlapR - random.Next(2, Math.Max(3, (overlapR - overlapL) / 4))
                    : overlapL + random.Next(2, Math.Max(3, (overlapR - overlapL) / 4));
                if (Math.Abs(altX - primaryX) >= 10)
                {
                    CarveSewerDropShaft(canvas, tile, altX, lower, upper, wideCistern: false);
                }
            }
        }
    }

    private static int[] CarveJaggedTunnel(
        WorldCanvas canvas, byte tile, int left, int right, int baseFloor, int levelIndex, int totalLevels, Random random)
    {
        var floors = new int[right - left + 1];
        Array.Fill(floors, baseFloor);
        var curFloor = baseFloor;
        var x = left;
        var segIndex = 0;

        while (x <= right)
        {
            var segLen = Math.Min(right - x + 1, random.Next(7, 14));
            var segEnd = x + segLen - 1;

            // Jagged organic height shifts (+/- 1 tile) with smooth sloped stone drains (never colliding with adjacent levels!)
            var targetDelta = segIndex == 0 ? 0 : random.Next(-1, 2);
            var nextFloor = Math.Clamp(baseFloor + targetDelta, baseFloor - 1, baseFloor + 1);
            var diff = nextFloor - curFloor;

            if (diff != 0 && segLen >= 4)
            {
                var stepDir = Math.Sign(diff);
                var steps = Math.Abs(diff);
                for (var s = 0; s < steps && x + 1 <= segEnd; s++)
                {
                    var prev = curFloor;
                    curFloor += stepDir;
                    var rampRow = Math.Min(prev, curFloor);
                    var ceiling = Math.Max(prev, curFloor) + random.Next(5, 7);
                    canvas.Hollow(x, rampRow, x + 1, ceiling, tile);
                    canvas.Ramp(x, x + 1, rampRow, up: stepDir > 0, tile);
                    floors[x - left] = curFloor;
                    floors[x + 1 - left] = curFloor;
                    x += 2;
                }
            }

            if (x > segEnd)
            {
                segIndex++;
                continue;
            }

            var isCistern = (segIndex + levelIndex) % 3 == 1 && (segEnd - x) >= 8;
            var ceilH = isCistern ? 7 : random.Next(5, 7);
            canvas.Hollow(x, curFloor, segEnd, curFloor + ceilH - 1, tile);
            for (var cx = x; cx <= segEnd; cx++) floors[cx - left] = curFloor;

            if (segEnd - x >= 6)
            {
                canvas.Hollow(x + 2, curFloor + ceilH, segEnd - 2, curFloor + ceilH, tile);
            }

            if (isCistern && levelIndex < totalLevels - 1)
            {
                canvas.Planks(x + 2, segEnd - 2, curFloor + 3, tile);
            }

            x = segEnd + 1;
            segIndex++;
        }

        return floors;
    }

    private static void CarveManholeShaft(WorldCanvas canvas, byte tile, int x, int bottomFloor, int streetRow)
    {
        canvas.Hollow(x, bottomFloor, x, streetRow - 1, tile);
        canvas.Ladder(x, bottomFloor, streetRow - 1, tile);
    }

    private static void CarveSewerDropShaft(
        WorldCanvas canvas,
        byte tile,
        int x,
        (int Left, int Right, int[] Floors) lower,
        (int Left, int Right, int[] Floors) upper,
        bool wideCistern)
    {
        var halfW = wideCistern ? 1 : 0;
        var lowerFloor = int.MaxValue;
        var upperFloor = int.MinValue;
        for (var sx = x - halfW; sx <= x + halfW; sx++)
        {
            lowerFloor = Math.Min(lowerFloor, lower.Floors[sx - lower.Left]);
            upperFloor = Math.Max(upperFloor, upper.Floors[sx - upper.Left]);
        }
        if (lowerFloor >= upperFloor - 2) return;

        if (wideCistern)
        {
            // 3-tile-wide cistern shaft: ladder hugs left wall from exact bottom to upper floor, staggered planks on right!
            canvas.Hollow(x - 1, lowerFloor, x + 1, upperFloor + 3, tile);
            canvas.Planks(x, x + 1, upperFloor - 1, tile);
            var mid = (lowerFloor + upperFloor) / 2;
            canvas.Planks(x, x + 1, mid, tile);
            canvas.Ladder(x - 1, lowerFloor, upperFloor - 1, tile);
        }
        else
        {
            // Clean 1-tile stone maintenance shaft with continuous ladder from lower floor up to upper floor!
            canvas.Hollow(x, lowerFloor, x, upperFloor + 3, tile);
            canvas.Ladder(x, lowerFloor, upperFloor - 1, tile);
        }
    }

    // =========================================================================
    // REUSABLE ARCHITECTURAL BUILDING BLOCKS
    // =========================================================================

    private static void BuildGatehouse(WorldCanvas canvas, byte tile, int xLeft, int width, int groundRow, int heightAbove, bool ladderOnRight)
    {
        var xRight = xLeft + width - 1;
        var roofRow = groundRow + heightAbove;
        canvas.Hollow(xLeft, groundRow, xRight, groundRow + 5, tile);
        canvas.Rock(xLeft, groundRow + 6, xRight, roofRow - 1, tile);
        if (heightAbove >= 11 && width >= 9)
        {
            // Open upper gatehouse battlement gallery so you can run through it on Level 1!
            canvas.Hollow(xLeft, groundRow + 7, xRight, roofRow - 2, tile);
        }
        var ladX = ladderOnRight ? xRight + 1 : xLeft - 1;
        canvas.Ladder(ladX, groundRow, roofRow - 1, tile);
    }

    private static void BuildStoneRoom(
        WorldCanvas canvas, byte tile, int left, int right, int floorRow, int ceilingRow, bool doorLeft, bool doorRight)
    {
        canvas.Rock(left, floorRow - 1, right, floorRow - 1, tile);
        canvas.Rock(left, ceilingRow, right, ceilingRow, tile);
        canvas.Hollow(left, floorRow, right, ceilingRow - 1, tile);
        var lintelBottom = Math.Min(ceilingRow - 1, floorRow + 4);
        if (lintelBottom < ceilingRow)
        {
            canvas.Rock(left, doorLeft ? lintelBottom : floorRow, left, ceilingRow - 1, tile);
            canvas.Rock(right, doorRight ? lintelBottom : floorRow, right, ceilingRow - 1, tile);
        }
    }

    private static void BuildWalkableTower(
        WorldCanvas canvas, byte tile, int left, int width, int baseRow, int topRow, bool openLeft, bool openRight)
    {
        var right = left + width - 1;
        canvas.Rock(left, baseRow - 1, right, topRow - 1, tile);
        canvas.Hollow(left + 1, baseRow, right - 1, topRow - 2, tile);
        var hatchX = left + width / 2;
        canvas.Hollow(hatchX, topRow - 1, hatchX + 1, topRow - 1, tile);

        for (var r = baseRow + 4; r <= topRow - 4; r += 4)
        {
            canvas.Planks(left + 1, right - 1, r, tile);
        }
        canvas.Ladder(hatchX, baseRow, topRow - 1, tile);

        for (var story = baseRow; story <= topRow - 6; story += 8)
        {
            if (openLeft) canvas.Hollow(left, story, left, Math.Min(topRow - 3, story + 3), tile);
            if (openRight) canvas.Hollow(right, story, right, Math.Min(topRow - 3, story + 3), tile);
        }
    }

    private static void BuildStoneArchBridge(WorldCanvas canvas, byte tile, int left, int right, int leftRow, int rightRow)
    {
        if (right < left) return;
        var span = right - left + 1;
        var deckRow = Math.Min(leftRow, rightRow);
        canvas.Rock(left, deckRow - 1, right, deckRow - 1, tile);
        if (span >= 8)
        {
            canvas.Rock(left, deckRow - 2, left + 2, deckRow - 2, tile);
            canvas.Rock(right - 2, deckRow - 2, right, deckRow - 2, tile);
            canvas.Post(left + 1, deckRow - 2, tile);
            canvas.Post(right - 1, deckRow - 2, tile);
        }
        if (leftRow != rightRow && span >= 3)
        {
            var rise = Math.Abs(rightRow - leftRow);
            if (rise <= 2)
            {
                var rampX = rightRow > leftRow ? right - 2 : left;
                canvas.Ramp(rampX, rampX + 2, deckRow, up: rightRow > leftRow, tile);
            }
        }
    }

    private static void BuildSteppedRamp(WorldCanvas canvas, byte tile, int startX, int startRow, int rise, bool up)
    {
        for (var i = 0; i < rise; i++)
        {
            var x = up ? startX + i * 2 : startX - i * 2 - 1;
            var row = startRow + i;
            if (row > startRow)
            {
                canvas.Rock(x, startRow, x + 1, row - 1, tile);
            }
            canvas.Ramp(x, x + 1, row, up, tile);
        }
    }

    private static void BuildStiltDeck(WorldCanvas canvas, byte tile, int left, int right, int deckRow, int ladderX, int lowerRow)
    {
        canvas.Planks(left, right, deckRow, tile);
        canvas.Post(left + 1, deckRow, tile);
        canvas.Post(right - 1, deckRow, tile);
        if (right - left >= 12)
        {
            canvas.Post((left + right) / 2, deckRow, tile);
        }
        canvas.Ladder(ladderX, lowerRow, deckRow, tile);
    }

    private static void AddMerlonSteps(WorldCanvas canvas, byte tile, int left, int right, int row, Random random)
    {
        if (right - left < 6) return;
        if (random.Next(2) == 0) canvas.Rock(left, row, left, row, tile);
        if (random.Next(2) == 0) canvas.Rock(right, row, right, row, tile);
    }
}
