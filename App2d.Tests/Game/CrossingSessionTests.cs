using App2d.Simulation.Crossing;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Simulation.Wilds;

namespace App2d.Tests.Game;

/// <summary>Exercise the same terrain, fixed-tick simulation, commands and persistence as the launchers.</summary>
public sealed class CrossingSessionTests
{
    private const int Use = 11, Craft = 12, Buy = 13;

    private static (World World, Frontier Wilds) NewWorld()
    {
        var world = new World(new(LevelFiles.HeroTraversal(), RiverRoad.Terrain(),
            [new(1, ThingKind.PlayerSpawn, "start", true, new(320, 34))])
        { PlayerMaximumHealth = 30 });
        return (world, new Frontier(world, RiverRoad.Layout));
    }

    private static void Idle(CrossingSession session, int count = 15)
    {
        for (var i = 0; i < count; ++i) session.Step(default);
    }

    [Fact]
    public void RiverRoadPreservesSpawnOrderForSavesAndReplicas()
    {
        var (world, wilds) = NewWorld();
        using var _w = world;
        using var _f = wilds;
        var herd = wilds.Herd;
        var field = wilds.Field;
        Assert.Empty(wilds.Gates);
        Assert.Equal([1130f, 1002, 912, 2310, 2438, 2528, 4880, 4752, 4662, 5960, 6088, 6178, 3890, 6540],
            herd.Animals.Select(a => a.Position.X));
        Assert.Equal([(3890f, 1), (6540f, -1)],
            herd.Animals.Where(a => a.IsPredator).Select(a => (a.Position.X, a.Facing)));
        Assert.Equal([684f, 1360, 1710, 2180, 2590, 3440, 3930, 4530, 5040, 6190, 6570],
            field.Stones.Select(s => s.Center.X));
        Assert.All(field.Stones, (s, i) =>
        {
            Assert.Equal(27f, s.Center.Y);
            Assert.Equal(17f + i % 3 * 4, s.Radius);
        });

        world.Travel(new(4700, 34));
        world.Step(default);
        Assert.Same(herd, wilds.Herd);
        Assert.Same(field, wilds.Field);
    }

    [Fact]
    public void MarketHerbsBecomeMedicineAndWorldChangesPersistAcrossSessions()
    {
        var folder = Directory.CreateTempSubdirectory("crossing-save-");
        try
        {
            var path = Path.Combine(folder.FullName, "save.json");
            int gold, stock;
            var (world, wilds) = NewWorld();
            using (world)
            using (wilds)
            using (var session = new CrossingSession(world, wilds, null, path))
            {
                Idle(session);
                var before = session.Village.Pack(0).Gold;
                session.Step(default, Buy);
                Idle(session);
                session.Step(default, Buy);
                Idle(session);
                Assert.Equal(2, session.Village.Pack(0).Count("leaf"));
                session.Step(default, Craft);
                var owner = session.Village.Pack(0);
                Assert.Equal(0, owner.Count("leaf"));
                Assert.Equal(1, owner.Count("tonic"));
                gold = owner.Gold;
                Assert.True(gold < before);
                stock = session.Village.State.Stores[0][0];
                session.Village.SpawnDrop(new(900, 40), "ore", 2);
                session.Matter.Cast(MatterPower.Ice, new(3000, 34), 1);
                Idle(session, 3);
                Assert.True(session.Matter.Freeze > 0);
            }
            Assert.True(File.Exists(path));
            var (reopened, reopenedWilds) = NewWorld();
            using var _rw = reopened;
            using var _rf = reopenedWilds;
            using var restored = new CrossingSession(reopened, reopenedWilds, null, path);
            var pack = restored.Village.Pack(0);
            Assert.Equal(gold, pack.Gold);
            Assert.Equal(1, pack.Count("tonic"));
            Assert.Equal(0, pack.Count("leaf"));
            Assert.True(pack.Skills.GetValueOrDefault("Alchemy") > 0);
            Assert.Equal(stock, restored.Village.State.Stores[0][0]);
            Assert.Contains(restored.Village.State.Drops, d => d.Item == Settlement.Index("ore") && d.Units == 2);
            Assert.True(restored.Matter.Freeze > 0);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    [Fact]
    public void WalkToDroppedItemsAndPickThemUpOnce()
    {
        var (world, wilds) = NewWorld();
        using var _w = world;
        using var _f = wilds;
        using var session = new CrossingSession(world, wilds);
        Idle(session);
        var x = world.Player.Position.X;
        for (int i = 0; i < 26; ++i) session.Step(new PlayerCommand { MoveX = 1 });
        Idle(session);
        Assert.True(world.Player.Position.X > x + 45);
        var start = session.Village.Pack(0).Count("ore");
        session.Village.SpawnDrop(world.Player.Position, "ore", 2);
        session.Step(default, Use);
        Idle(session);
        session.Step(default, Use);
        Assert.Equal(start + 2, session.Village.Pack(0).Count("ore"));
        Assert.DoesNotContain(session.Village.State.Drops, d => d.Item == Settlement.Index("ore"));
    }

    [Fact]
    public async Task TwoWorldsShareAuthoritativeTradeMovementAndRiverStateOverTcp()
    {
        using var host = CrossingLink.Host(0);
        using var guest = CrossingLink.Join($"127.0.0.1:{host.Port}");
        long deadline = Environment.TickCount64 + 6000;
        while (!guest.Connected || host.GuestIds.Length != 1)
        {
            Assert.True(Environment.TickCount64 < deadline, guest.Status);
            await Task.Delay(5);
        }
        int id = guest.LocalId;
        var (hostWorld, hostWilds) = NewWorld();
        var (guestWorld, guestWilds) = NewWorld();
        using var _hw = hostWorld;
        using var _hf = hostWilds;
        using var _gw = guestWorld;
        using var _gf = guestWilds;
        using var authority = new CrossingSession(hostWorld, hostWilds, host);
        using var replica = new CrossingSession(guestWorld, guestWilds, guest);

        async Task PumpUntil(Func<bool> ready, string phase, PlayerCommand intent = default)
        {
            // Let both socket workers run, without tying the assertion to a particular network latency.
            long end = Environment.TickCount64 + 6000;
            for (int ticks = 0; ; ticks++)
            {
                replica.Step(intent);
                authority.Step(default);
                if (ticks >= 6 && ready()) return;
                Assert.True(guest.Connected && Environment.TickCount64 < end, $"{phase} ({guest.Status})");
                await Task.Delay(3);
            }
        }

        await PumpUntil(() => authority.Village.Pack(id).LastX > 0 && replica.Village.Pack(id).LastX > 0, "initial state");
        int startingGold = authority.Village.Pack(id).Gold;
        int hostGold = authority.Village.Pack(0).Gold;
        int originalStock = authority.Village.State.Stores[0][0];

        replica.Step(default, Buy);
        await PumpUntil(() => replica.Village.Pack(id).Count("leaf") == 1, "guest purchase");
        Assert.Equal(1, authority.Village.Pack(id).Count("leaf"));
        Assert.Equal(originalStock - 1, replica.Village.State.Stores[0][0]);
        Assert.Equal(originalStock - 1, authority.Village.State.Stores[0][0]);
        Assert.True(replica.Village.Pack(id).Gold < startingGold);
        Assert.Equal(authority.Village.Pack(id).Gold, replica.Village.Pack(id).Gold);
        Assert.Equal(hostGold, authority.Village.Pack(0).Gold);

        authority.Matter.Cast(MatterPower.Ice, new(3000, 34), 1);
        await PumpUntil(() => replica.Matter.Freeze > 0, "frozen river");
        float x = authority.Village.Pack(id).LastX;
        await PumpUntil(() => replica.Village.Pack(id).LastX > x + 35 && authority.Village.Pack(id).LastX > x + 35,
            "guest movement", new PlayerCommand { MoveX = 1 });
        Assert.InRange(hostWorld.Player.Position.X, 300, 340);
        authority.Wilds.Time = 17;
        await PumpUntil(() => replica.Wilds.Storm > .95f && replica.Wilds.Wind > .2f, "storm and wind");
    }
}
