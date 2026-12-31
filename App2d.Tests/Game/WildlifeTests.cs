using App2d.Simulation.Wilds;

namespace App2d.Tests.Game;

public sealed class WildlifeTests
{
    private static void Advance(WildlifePack pack, int ticks, float x = 60)
    {
        for (int i = 0; i < ticks; i++)
            pack.Step(World.TickSeconds, new(x, 34), false);
    }

    [Fact]
    public void ThreatScattersCalvesBeforeTheAdultCanCharge()
    {
        var pack = new WildlifePack(0, 3800, 0);
        var guard = pack.AddFamily(1100, 1);
        var calf = pack.Animals[1];
        var start = calf.Position;
        int strikes = 0;
        pack.Strike += (_, _, _, _) => strikes++;
        pack.Startle(new(1180, 43), 400);
        Advance(pack, 10);
        Assert.Equal(0, strikes);
        Assert.True(calf.Position.X < start.X && calf.Position.Y > start.Y);
        Advance(pack, 32);
        Assert.True(guard.Attacking);
        Assert.True(strikes > 0);
        Assert.True(guard.Position.X > 1100);
    }

    [Fact]
    public void BiteHasAReadableTellAndAnImpactCanInterruptIt()
    {
        var pack = new WildlifePack(0, 3800, 0);
        var stalker = pack.AddRaptor(200, -1);
        int bites = 0;
        pack.Strike += (_, _, _, _) => bites++;
        Advance(pack, 20, 100);
        Assert.Equal(0, bites);
        Assert.True(pack.Hit(stalker, new(450, 75), 6));
        Assert.False(pack.Hit(stalker, new(450, 75), 6));
        Advance(pack, 40, 100);
        Assert.Equal(0, bites);
        Assert.True(stalker.Position.X > 230);
        Assert.True(pack.Hit(stalker, new(320, 92), 4));
        Assert.False(stalker.Alive);
        Advance(pack, 100, 100);
        Assert.Equal(0, bites);
    }

    [Fact]
    public void AFreeCalfCanJoinDuringAnImpact()
    {
        var pack = new WildlifePack(0, 3800, 0);
        pack.AddRaptor(200, -1);
        WildAnimal? calf = null;
        pack.Strike += (_, _, _, _) => calf ??= pack.AddCalf(560, 1);
        Advance(pack, 42, 100);
        Assert.NotNull(calf);
        Assert.True(calf.IsCalf);
        Assert.True(calf.Position.X > 560);
    }

    [Fact]
    public void RaptorProvokesTheHerdWithoutPlayerInput()
    {
        var pack = new WildlifePack(0, 3800, 0);
        var guard = pack.AddFamily(890, 1);
        var stalker = pack.AddRaptor(1180, -1);
        Advance(pack, 70);
        Assert.True(guard.Position.X > 950);
        Assert.True(stalker.Health < stalker.MaximumHealth);
    }
}
