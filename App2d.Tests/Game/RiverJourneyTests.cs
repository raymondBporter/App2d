using App2d.Simulation.Crossing;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Simulation.Wilds;

namespace App2d.Tests.Game;

public sealed class RiverJourneyTests
{
    private static (World World, Frontier Wilds) Map()
    {
        var world = new World(new(LevelFiles.HeroTraversal(), RiverRoad.Terrain(),
            [new(1, ThingKind.PlayerSpawn, "start", true, new(320, 34))])
        { PlayerMaximumHealth = 30 });
        return (world, new Frontier(world, RiverRoad.Layout));
    }

    private static void Walk(CrossingSession s, float target)
    {
        for (int i = 0; i < 2350 && MathF.Abs(s.Player.Position.X - target) > 12; ++i)
            s.Step(new PlayerCommand { MoveX = MathF.Sign(target - s.Player.Position.X) });
        for (int i = 0; i < 10; ++i) s.Step(default);
        Assert.InRange(s.Player.Position.X, target - 50, target + 50);
    }

    [Fact]
    public void BrewsTowsCutsFreezesAndRestocksWithoutTravelShortcuts()
    {
        var (w, f) = Map();
        using var _w = w;
        using var _f = f;
        using var s = new CrossingSession(w, f);
        var bag = s.Village.Pack(0);
        s.Step(default, 13);
        s.Step(default, 13);
        s.Step(default, 12);
        Assert.Equal(1, bag.Count("tonic"));
        Walk(s, 417);
        s.Step(default, 21);
        Assert.True(bag.Towing);
        Walk(s, 2758);
        s.Step(default, 1);
        Assert.False(s.Matter.BridgeIntact);
        for (int i = 0; i < 24; ++i) s.Step(default);
        s.Step(default, 3);
        Assert.True(s.Matter.Freeze > 0);
        Walk(s, 3450);
        Assert.True(s.Matter.Freeze > 0);
        Walk(s, 6940);
        s.Step(default, 11);
        Assert.Equal(1, bag.Deliveries);
        Assert.Equal(0, bag.Count("tonic"));
        Assert.True(s.Village.Recovered);
        Assert.True(bag.Towing);
        Assert.True(bag.Gold >= 36);
    }

    [Fact]
    public void TimberBuildsWorkingLiftOnceAndRiderTravels()
    {
        var (w, f) = Map();
        using var _w = w;
        using var _f = f;
        using var s = new CrossingSession(w, f);
        var p = s.Village.Pack(0);
        s.Step(default, 23);
        Assert.False(s.Matter.HasLift);
        p.Bag[Settlement.Index("wood")] = 4;
        s.Step(default, 23);
        s.Step(default, 23);
        Assert.True(s.Matter.HasLift);
        Assert.Equal(2, p.Count("wood"));
        for (int i = 0; i < 190; ++i) s.Step(default);
        Assert.InRange(s.Player.Feet.Y, 210, 243);
    }

    [Fact]
    public void CompanionNeedsTwoFeedingsAndCanWait()
    {
        var (w, f) = Map();
        using var _w = w;
        using var _f = f;
        using var s = new CrossingSession(w, f);
        s.Step(default, 13);
        s.Step(default, 13);
        Walk(s, 916);
        s.Step(default, 19);
        s.Step(default, 19);
        var pet = Assert.Single(s.Wilds.Herd.Animals, a => a.Owner == 0);
        Assert.Equal(2, pet.Trust);
        s.Step(default, 20);
        Assert.True(pet.Stay);
    }

    [Fact]
    public void RepeatedReloadAndRockfallAreBounded()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            for (int i = 0; i < 3; ++i)
            {
                var (w, f) = Map();
                using var _w = w;
                using var _f = f;
                using var s = new CrossingSession(w, f, null, Path.Combine(folder.FullName, "river.json"));
                for (int j = 0; j < 4; ++j)
                {
                    s.Step(default, new WildsCommand(RockfallHeld: true));
                    for (int k = 0; k < 183; ++k) s.Step(default);
                }
                Assert.Equal(21, s.Wilds.Field.Stones.Count);
                Assert.True(s.Wilds.Time > (i + 1) * 12);
            }
        }
        finally { folder.Delete(true); }
    }
}
