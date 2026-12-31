using App2d.Simulation.Crossing;
using System.Text.Json;

namespace App2d.Tests.Game;

public sealed class SettlementTests
{
    private static Vector2f At(int x) => new(x, 34);

    private static void Advance(Settlement town, int seconds)
    {
        for (int tick = 0; tick < 60 * seconds; tick++) town.Step(1f / 60);
    }

    [Fact]
    public void GatherCraftAndDeliverRemovesScarcityForAllPlayers()
    {
        var town = new Settlement();
        Assert.False(town.Act(1, At(6950), VillageAct.Use));
        Assert.True(town.Act(0, At(600), VillageAct.Use));
        Assert.False(town.Act(1, At(600), VillageAct.Use));
        Assert.Equal(2, town.Pack(0).Count("leaf"));
        Assert.True(town.Act(0, At(600), VillageAct.Craft));
        Assert.Equal(1, town.Pack(0).Count("tonic"));
        Assert.Equal(0, town.Pack(0).Count("leaf"));
        Assert.True(town.Act(0, At(6950), VillageAct.Use));
        Assert.Equal(32, town.Pack(0).Gold);
        Assert.Equal(1, town.Pack(0).Deliveries);
        Assert.True(town.Pack(0).Skills["Alchemy"] > 0);
        Assert.Equal(0, town.Pack(0).Count("tonic"));
        Assert.Contains("7g", town.Prompt(1, At(6950)));
        Advance(town, 96);
        Assert.Contains("20g", town.Prompt(1, At(6950)));
        Assert.True(town.Act(1, At(600), VillageAct.Use));
    }

    [Fact]
    public void TradingRejectsRemoteCommandsAndHonorsMarketStock()
    {
        var town = new Settlement();
        Assert.False(town.Act(0, At(3000), VillageAct.Buy));
        Assert.False(town.Act(0, new(320, 450), VillageAct.Buy));
        Assert.False(town.Act(0, At(320), VillageAct.Sell));
        Assert.True(town.Act(0, At(320), VillageAct.Buy));
        Assert.True(town.Act(0, At(320), VillageAct.Buy));
        Assert.True(town.Act(0, At(320), VillageAct.Craft));
        Assert.Equal(8, town.Pack(0).Gold);
        Assert.False(town.Act(0, At(3000), VillageAct.Sell));
        Assert.True(town.Act(0, At(7290), VillageAct.Sell));
        Assert.Equal(0, town.Pack(0).Count("tonic"));
        Assert.True(town.Pack(0).Gold > 12);
        Assert.Equal(6, town.Capture().Stores[0][0]);
        Assert.Equal(1, town.Capture().Stores[1][4]);
    }

    [Fact]
    public void LooseItemsHaveWeightFloatOrSinkAndCannotBeClaimedTwice()
    {
        var town = new Settlement();
        town.SpawnDrop(At(3040), "wood", 2);
        town.SpawnDrop(At(3050), "ore", 5);
        Advance(town, 2);
        var items = town.Capture().Drops;
        Assert.True(items[0].Profile.Buoyancy > 1);
        Assert.True(items[1].Profile.Buoyancy < 1);
        Assert.True(items[0].Y > items[1].Y);
        var heavy = new Vector2f(items[1].X, items[1].Y);
        Assert.True(town.Act(0, heavy, VillageAct.Use));
        Assert.Equal(20, town.Pack(0).Weight);
        Assert.True(town.SpeedFactor(0) < 1);
        Assert.False(town.Act(0, heavy, VillageAct.Use));
        Assert.True(town.Act(1, heavy, VillageAct.Use));
        Assert.Equal(1, town.Pack(1).Count("ore"));
        Assert.Equal(4, town.Pack(0).Count("ore"));
        Assert.Single(town.Capture().Drops);
    }

    [Fact]
    public void SaveRoundTripPreservesOwnershipLooseCargoAndSkills()
    {
        var town = new Settlement();
        Assert.True(town.Act(2, At(1380), VillageAct.Use));
        Assert.True(town.Act(2, At(2200), VillageAct.Use));
        Assert.True(town.Act(2, At(1020), VillageAct.Use));
        Assert.True(town.Act(2, At(600), VillageAct.Use));
        Assert.True(town.Act(2, At(600), VillageAct.Drop));
        var snapshot = town.Capture();
        Assert.True(town.Act(0, At(600), VillageAct.Use));
        Assert.Empty(town.Capture().Drops);
        var copy = new Settlement();
        copy.Restore(JsonSerializer.Deserialize<SettlementState>(JsonSerializer.Serialize(snapshot))!);
        Assert.Equal(1, copy.Pack(2).House);
        Assert.Equal(0, copy.Pack(0).House);
        Assert.Equal(1, copy.Pack(2).Count("leaf"));
        Assert.Single(copy.Capture().Drops);
        Assert.Equal(3, copy.Pack(2).Skills["Engineering"]);
        Assert.True(copy.Pack(2).Capacity > copy.Pack(0).Capacity);
    }

    [Fact]
    public void AGuardCanCatchAThiefWhoStaysAtTheStall()
    {
        var town = new Settlement();
        Assert.True(town.Act(0, At(320), VillageAct.Steal));
        Assert.False(town.Act(0, At(320), VillageAct.Buy));
        Assert.True(town.Pack(0).Wanted > 0);
        for (int tick = 0; tick < 120; tick++)
        {
            town.Observe(0, At(320));
            town.Step(1f / 60);
        }
        Assert.Equal(0, town.Pack(0).Gold);
        Assert.Equal(0, town.Pack(0).Wanted);
        Assert.Equal(12, town.Pack(1).Gold);
    }

    [Fact]
    public void ATrapFirstReservesTheCatchForItsBuilder()
    {
        var town = new Settlement();
        Assert.True(town.Act(3, At(1380), VillageAct.Use));
        Assert.True(town.Act(3, At(2200), VillageAct.Use));
        Assert.True(town.Act(3, At(2200), VillageAct.Craft));
        Assert.True(town.Act(3, At(3600), VillageAct.Use));
        Assert.False(town.Act(3, At(3600), VillageAct.Use));
        Advance(town, 13);
        Assert.False(town.Act(2, At(3600), VillageAct.Use));
        Assert.True(town.Act(3, At(3600), VillageAct.Use));
        Assert.Equal(1, town.Pack(3).Count("hide"));
        Assert.Equal(2, town.Pack(3).Skills["Trapping"]);
    }

    [Fact]
    public void CartHasOneDriverAndCannotBeParkedOverCapacity()
    {
        var town = new Settlement();
        Assert.False(town.Act(0, At(850), VillageAct.Cart));
        Assert.True(town.Act(1, At(460), VillageAct.Cart));
        Assert.False(town.Act(0, At(460), VillageAct.Cart));
        float speed = town.SpeedFactor(1);
        town.SpawnDrop(At(460), "ore", 8);
        Assert.True(town.Act(1, At(460), VillageAct.Use));
        Assert.Equal(40, town.Pack(1).Weight);
        Assert.True(town.SpeedFactor(1) < speed);
        Assert.False(town.Act(1, At(460), VillageAct.Cart));
        Assert.True(town.Pack(1).Towing);
        for (int i = 0; i < 4; i++) Assert.True(town.Act(1, At(460), VillageAct.Drop));
        Assert.True(town.Act(1, At(460), VillageAct.Cart));
        Assert.False(town.Pack(1).Towing);
        Assert.True(town.Pack(1).Weight <= town.Pack(1).Capacity);
        Assert.True(town.Act(0, At(460), VillageAct.Cart));
    }

    [Fact]
    public void RestoredCartDropsExcessCargoWhenDriverDisconnects()
    {
        var town = new Settlement();
        town.Act(3, At(460), VillageAct.Cart);
        town.SpawnDrop(At(460), "wood", 12);
        town.Act(3, At(460), VillageAct.Use);
        var copy = new Settlement();
        copy.Restore(JsonSerializer.Deserialize<SettlementState>(JsonSerializer.Serialize(town.Capture()))!);
        Assert.Equal(3, copy.Capture().Cart.Driver);
        Assert.Equal(36, copy.Pack(3).Weight);
        Advance(copy, 3);
        Assert.Equal(-1, copy.Capture().Cart.Driver);
        var pack = copy.Pack(3);
        Assert.True(pack.Weight <= pack.Capacity);
        Assert.Equal(12, pack.Count("wood") + copy.Capture().Drops.Sum(d => d.Units));
    }

    [Fact]
    public void ACartCrossingEarnsOneFreightBonusPerJourney()
    {
        var town = new Settlement { Frozen = true, WaterLevel = -26 };
        town.SpawnDrop(At(460), "tonic", 2);
        town.Act(0, At(460), VillageAct.Use);
        town.Act(0, At(460), VillageAct.Cart);
        for (int tick = 1; tick <= 1298; tick++)
        {
            town.Observe(0, At(460 + 5 * tick));
            town.Step(1f / 60);
            if (tick == 560)
            {
                var cart = town.Capture().Cart;
                Assert.InRange(cart.X, 3000, 3250);
                Assert.InRange(cart.Y, -24, -22);
            }
        }
        Assert.True(town.Act(0, At(6950), VillageAct.Use));
        // 12 starting + 18 charting the road + 20 medicine + 8 freight.
        Assert.Equal(58, town.Pack(0).Gold);
        Assert.True(town.Act(0, At(6950), VillageAct.Use));
        Assert.Equal(65, town.Pack(0).Gold);
        Assert.Equal(1, town.Capture().Cart.Origin);
    }

    [Fact]
    public void CartFloatsThenRestsOnTheBridgeWhenTheSpanReturns()
    {
        var town = new Settlement { WaterLevel = -40 };
        town.Restore(new() { Cart = new() { X = 3000 } });
        Advance(town, 3);
        Assert.InRange(town.Capture().Cart.Y, -70, -59);
        town.Surface = (_, _) => 5;
        Advance(town, 1);
        Assert.Equal(5, town.Capture().Cart.Y);
    }

    private static Settlement Seller()
    {
        var town = new Settlement();
        town.Act(1, At(1380), VillageAct.Use);
        town.Act(1, At(2200), VillageAct.Use);
        Assert.True(town.Act(1, At(1020), VillageAct.Use));
        town.Act(1, At(600), VillageAct.Use);
        Assert.True(town.Act(1, At(1020), VillageAct.ListGoods));
        return town;
    }

    [Fact]
    public void CabinTradeExchangesGoldAndOneReservedItemExactlyOnce()
    {
        var town = Seller();
        Assert.Equal(1, town.Pack(1).Count("leaf"));
        Assert.False(town.Act(1, At(1020), VillageAct.Buy));
        Assert.False(town.Act(0, At(1720), VillageAct.Buy));
        var buyer = town.Pack(0);
        var seller = town.Pack(1);
        int total = buyer.Gold + seller.Gold;
        Assert.True(town.Act(0, At(1020), VillageAct.Buy));
        Assert.Equal(1, buyer.Count("leaf"));
        Assert.True(seller.Gold > 12);
        Assert.Equal(total, seller.Gold + buyer.Gold);
        Assert.False(town.Act(2, At(1020), VillageAct.Buy));
        Assert.Equal(-1, seller.Listing);
    }

    [Fact]
    public void UnsoldCabinListingSurvivesSavingAndHasOneSoloCustomer()
    {
        var town = Seller();
        var restored = new Settlement();
        restored.Restore(JsonSerializer.Deserialize<SettlementState>(JsonSerializer.Serialize(town.Capture()))!);
        Assert.True(town.Act(1, At(1020), VillageAct.ListGoods));
        Assert.Equal(2, town.Pack(1).Count("leaf"));
        Assert.True(restored.Pack(1).Listing >= 0);
        Advance(restored, 22);
        Assert.Equal(-1, restored.Pack(1).Listing);
        Assert.Equal(15, restored.Pack(1).Gold);
        Advance(restored, 42);
        Assert.Equal(15, restored.Pack(1).Gold);
    }

    [Fact]
    public void BountiesRequireReachAndCannotBeClaimedTwice()
    {
        var town = new Settlement();
        Assert.True(town.Act(2, At(320), VillageAct.Steal));
        Assert.False(town.Act(1, At(1540), VillageAct.Use));
        Assert.Contains("arrest", town.Prompt(1, At(300)));
        Assert.True(town.Act(1, At(305), VillageAct.Use));
        Assert.Equal(18, town.Pack(1).Gold);
        Assert.Equal(0, town.Pack(2).Gold);
        Assert.Equal(0, town.Pack(2).Wanted);
        Assert.False(town.Act(0, At(305), VillageAct.Use));
        Assert.Equal(12, town.Pack(0).Gold);
    }
}
