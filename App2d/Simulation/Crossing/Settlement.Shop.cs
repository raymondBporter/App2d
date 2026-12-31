namespace App2d.Simulation.Crossing;

public sealed partial class Settlement
{
    // Selling transfers a single unit to the cabin shelf immediately. There is no separate
    // listing count to duplicate via a simultaneous drop, craft or sell command.
    private static int ListPrice(Traveller seller) => Prices[seller.Listing] + 1;
    internal Traveller? FindSeller(int exclude)
    {
        Traveller? first = null;
        foreach (var (id, owner) in State.Players)
            if (id != exclude && owner.Listing >= 0 && (first == null || owner.ListedAt < first.ListedAt))
                first = owner;
        return first;
    }

    private bool ListGoods(int id, Traveller p, Vector2f pos)
    {
        if (p.House < 1) return Tell(p, "Build a cabin on the west plot first", false);
        if (!Near(pos.X, Home) || pos.Y > 109) return Tell(p, "Stand at your cabin to trade", false);
        if (p.Wanted > 0) return Tell(p, "Wanted   Evade the guards first", false);
        if (p.Listing >= 0)
        {
            int item = p.Listing;
            if (p.Weight + Mass[item] > p.Capacity) return Tell(p, "Too heavy to recover stock", false);
            ++p.Bag[item];
            p.Listing = -1;
            Spark(Home, item);
            return Tell(p, $"Reclaimed {Goods[item]}", true);
        }

        if (!TrySpend(id, p.Selected)) return Tell(p, "Select a carried item with N", false);
        p.Listing = p.Choice;
        p.ListedAt = State.Clock;
        Spark(Home, p.Listing);
        return Tell(p, $"Listed {Goods[p.Listing]} for {ListPrice(p)}g    F10 to reclaim", true);
    }

    private bool BuyListing(int id, Traveller buyer)
    {
        if (buyer.Wanted > 0) return Tell(buyer, "Wanted   Evade the guards first", false);
        var seller = FindSeller(id);
        if (seller == null) return Tell(buyer, "No other trader has listed goods", false);
        int item = seller.Listing;
        int price = ListPrice(seller);
        if (buyer.Gold < price) return Tell(buyer, "Short on gold", false);
        if (buyer.Weight + Mass[item] > buyer.Capacity) return Tell(buyer, "Pack full", false);
        buyer.Gold -= price;
        ++buyer.Bag[item];
        buyer.Choice = item;
        CloseSale(seller);
        Gain(id, "Trading");
        return Tell(buyer, $"Bought {Goods[item]}    -{price}g", true);
    }

    private void CloseSale(Traveller seller)
    {
        int item = seller.Listing, price = ListPrice(seller);
        seller.Gold += price;
        seller.Listing = -1;
        seller.Skills["Trading"] = Math.Min(100, seller.Skills.GetValueOrDefault("Trading") + 2);
        Spark(Home, item);
        Tell(seller, $"Cabin sold {Goods[item]}   +{price}g", true);
    }

    /// <summary>Travels between the west market and the cabin. One sale per visit in solo play.</summary>
    internal float CustomerX => 674 - 346 * MathF.Cos(State.Clock * MathF.Tau / 42);
    internal int CustomerDirection => State.Clock % 42 < 21 ? 1 : -1;

    private void VisitCabin()
    {
        if (CustomerX < Home - 40 || State.Clock - State.LastPurchase < 15) return;
        if (FindSeller(-1) is not { } seller || State.Clock - seller.ListedAt < 4) return;
        foreach (var visitor in State.Players.Values)
            if (visitor != seller && State.Clock - visitor.SeenAt < 3) return;
        State.LastPurchase = State.Clock;
        CloseSale(seller);
    }

    private Traveller? Fugitive(int id, Vector2f pos)
    {
        if (Pack(id).Wanted > 0) return null;
        foreach (var (other, suspect) in State.Players)
        {
            if (other == id || suspect.Wanted <= 0 || suspect.Gold < 1 || State.Clock - suspect.SeenAt > .25f) continue;
            float x = pos.X - suspect.LastX, y = pos.Y - suspect.LastY;
            if (x * x + y * y <= 94 * 94) return suspect;
        }
        return null;
    }

    private bool AssistPatrol(int id, Traveller hunter, Traveller suspect)
    {
        int fine = Math.Min(12, suspect.Gold);
        int reward = Math.Min(6, fine);
        suspect.Wanted = 0;
        suspect.Gold -= fine;
        hunter.Gold += reward;
        Gain(id, "Bounty hunting", 2);
        Tell(suspect, $"Arrested   -{fine}g", false);
        Spark(suspect.LastX, Snare);
        return Tell(hunter, $"Bounty collected   +{reward}g", true);
    }
}
