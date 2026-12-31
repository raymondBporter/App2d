using App2d.Core.Library.Materials;
using System.Text.Json.Serialization;

namespace App2d.Simulation.Crossing;

public enum VillageAct { Use, Craft, Buy, Sell, Steal, Next, Drop, Cart, ListGoods }

/// <summary>Only value fields and ordinary collections cross the save and transport boundary.</summary>
public sealed class Traveller
{
    public int Gold { get; set; } = 12;
    public int Choice { get; set; }
    public int Deliveries { get; set; }
    public int House { get; set; }
    public int Listing { get; set; } = -1;
    public float ListedAt { get; set; }
    public float GardenReady { get; set; }
    public bool Towing { get; set; }
    public int Explored { get; set; }
    public List<int> Bag { get; init; } = [.. Enumerable.Repeat(0, Settlement.Keys.Length)];
    public Dictionary<string, int> Skills { get; set; } = [];
    public float Wanted { get; set; }
    public float SeenAt { get; set; } = -10;
    public float LastX { get; set; }
    public float LastY { get; set; }
    public float MessageUntil { get; set; }
    public string Message { get; set; } = "";
    public int Count(string key)
    {
        int i = Settlement.Index(key);
        return i < 0 ? 0 : Bag[i];
    }
    [JsonIgnore] public string Selected => Settlement.Keys[Choice];
    [JsonIgnore]
    public int Weight
    {
        get
        {
            int sum = 0;
            for (var i = 0; i < Bag.Count; i++) sum += Bag[i] * Settlement.Mass[i];
            return sum;
        }
    }
    [JsonIgnore] public int Capacity => OnFootCapacity + (Towing ? Handcart.Payload : 0);
    [JsonIgnore] public int OnFootCapacity => 22 + House * 6 + Math.Min(6, Skills.GetValueOrDefault("Trading") / 4);
}

public sealed class VillageDrop
{
    public int Item { get; set; }
    public int Units { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Vx { get; set; }
    public float Vy { get; set; }
    [JsonIgnore] public MaterialProfile Profile => Settlement.ItemProfile(Item);
}

public sealed class SettlementState
{
    public Handcart Cart { get; set; } = new();
    public float Clock { get; set; }
    public float LastPurchase { get; set; } = -100;
    public float ClinicUntil { get; set; }
    public float Restock { get; set; } = 50;
    public List<float> Ready { get; init; } = [.. Enumerable.Repeat(0f, Settlement.Sites.Length)];
    public Dictionary<int, Traveller> Players { get; set; } = [];
    public List<VillageDrop> Drops { get; set; } = [];
    public List<List<int>> Stores { get; init; } = [[8, 5, 4, 6, 1, 3, 1], [1, 6, 7, 3, 0, 2, 0]];
    public List<float> Guards { get; init; } = [675, 7230];
    public List<int> Chase { get; init; } = [-1, -1];
    public float FlashX { get; set; }
    public float FlashUntil { get; set; }
    public int FlashItem { get; set; }
    public float TrapAt { get; set; } = -1;
    public int Trapper { get; set; } = -1;
}

/// <summary>Single writer. Inputs carry intent only. Reach, inventory, value and ownership are resolved here.</summary>
public sealed partial class Settlement
{
    internal static readonly string[] Keys = ["leaf", "wood", "ore", "grain", "tonic", "hide", "snare"];
    internal static readonly string[] Goods = ["Herbs", "Timber", "Iron ore", "Grain", "Tonic", "Hide", "Snare"];
    internal static readonly int[] Mass = [1, 3, 5, 1, 2, 2, 3];
    private static readonly int[] Prices = [2, 4, 6, 2, 7, 5, 8];
    private const int Leaf = 0, Wood = 1, Ore = 2, Grain = 3, Tonic = 4, Hide = 5, Snare = 6;
    internal static readonly (float X, int Item, int Count, float Delay)[] Sites =
    [
        (600, Leaf, 2, 14), (1380, Wood, 2, 18), (2200, Ore, 1, 20), (2470, Leaf, 2, 18),
        (3600, Hide, 1, 15), (5340, Grain, 3, 21), (5520, Leaf, 2, 12), (6480, Wood, 2, 20)
    ];
    internal const float Market = 320, Home = 1020, Clinic = 6950, East = 7290;
    internal SettlementState State { get; private set; } = new();
    internal bool Recovered => State.ClinicUntil > State.Clock;
    private static readonly Material[] Kinds =
        [Material.Leaf, Material.Wood, Material.Iron, Material.Leaf, Material.Glass, Material.Hide, Material.Rope];
    internal static MaterialProfile ItemProfile(int index) => MaterialProfiles.Get(Kinds[index]) with { Mass = Mass[index] };
    internal static int Index(string key) => Array.IndexOf(Keys, key switch
    {
        "timber" or "plank" or "log" => "wood",
        "metal" or "iron" or "stone" or "rock" => "ore",
        "herb" or "herbs" => "leaf",
        "food" or "wheat" => "grain",
        "leather" or "pelt" => "hide",
        "medicine" => "tonic",
        _ => key
    });

    public SettlementState Capture()
    {
        // Do not let a network sender enumerate the live bags while the next command is applied.
        var a = State;
        var players = new Dictionary<int, Traveller>();
        foreach (var (id, p) in a.Players)
            players[id] = new()
            {
                Gold = p.Gold,
                Listing = p.Listing,
                ListedAt = p.ListedAt,
                Choice = p.Choice,
                Towing = p.Towing,
                GardenReady = p.GardenReady,
                Deliveries = p.Deliveries,
                House = p.House,
                Explored = p.Explored,
                Bag = [.. p.Bag],
                Skills = [with(p.Skills)],
                Wanted = p.Wanted,
                SeenAt = p.SeenAt,
                LastX = p.LastX,
                LastY = p.LastY,
                MessageUntil = p.MessageUntil,
                Message = p.Message
            };
        return new()
        {
            Players = players,
            Cart = a.Cart with { },
            Clock = a.Clock,
            LastPurchase = a.LastPurchase,
            Ready = [.. a.Ready],
            ClinicUntil = a.ClinicUntil,
            Restock = a.Restock,
            Guards = [.. a.Guards],
            Chase = [.. a.Chase],
            Stores = [[.. a.Stores[0]], [.. a.Stores[1]]],
            Drops = [.. a.Drops.Select(d => new VillageDrop
            {
                X = d.X, Y = d.Y, Vx = d.Vx, Vy = d.Vy, Units = d.Units, Item = d.Item
            })],
            FlashX = a.FlashX,
            FlashUntil = a.FlashUntil,
            FlashItem = a.FlashItem,
            TrapAt = a.TrapAt,
            Trapper = a.Trapper
        };
    }

    public void Restore(SettlementState state) => State = state;

    public Traveller Pack(int id)
    {
        if (!State.Players.TryGetValue(id, out var p)) State.Players[id] = p = new();
        return p;
    }

    public bool TrySpend(int id, string key, int count = 1)
    {
        int i = Index(key);
        if (count <= 0 || i < 0 || Pack(id).Bag[i] < count) return false;
        Pack(id).Bag[i] -= count;
        return true;
    }

    public void Gain(int id, string skill, int amount = 1)
    {
        if (amount <= 0 || string.IsNullOrWhiteSpace(skill)) return;
        var skills = Pack(id).Skills;
        skills[skill] = Math.Min(100, skills.GetValueOrDefault(skill) + Math.Min(amount, 100));
    }

    public string Notice(int id)
    {
        var p = Pack(id);
        return State.Clock < p.MessageUntil ? p.Message : "";
    }

    public string Status(int id)
    {
        var p = Pack(id);
        var task = p.Wanted > 0 ? $"Wanted  {Math.Ceiling(p.Wanted)}s" :
            p.Bag[Tonic] > 0 ? "Take tonic east" : p.Bag[Leaf] >= 2 ? "Brew tonic" :
            p.Deliveries == 0 ? "Gather 2 herbs" : p.House < 2 ? "Build west" : $"{p.Deliveries} deliveries";
        return $"{p.Gold}g   {p.Weight}/{p.Capacity} kg   {(p.Towing ? "Cart   " : "")}{task}";
    }

    public float SpeedFactor(int id)
    {
        var p = Pack(id);
        var load = Math.Clamp((float)p.Weight / p.Capacity, 0, 1);
        if (!p.Towing) return 1f - .31f * load * load;
        float drag = InWater(State.Cart.X) && !Frozen && State.Cart.Y < WaterLevel ? .18f : 0;
        return .91f - .34f * load * load - drag;
    }

    public void Observe(int id, Vector2f pos)
    {
        var p = Pack(id);
        p.LastX = pos.X;
        p.LastY = pos.Y;
        p.SeenAt = State.Clock;
        int region = 1 << Math.Clamp((int)(pos.X / 960), 0, 7);
        if ((p.Explored & region) != 0) return;
        p.Explored |= region;
        Gain(id, "Cartography");
        if (p.Explored == 255)
        {
            p.Gold += 18;
            Tell(p, "Road chart complete   +18 gold", true);
        }
    }

    public void SpawnDrop(Vector2f pos, string key, int count)
    {
        int i = Index(key);
        if (i < 0 || count < 1 || !float.IsFinite(pos.X) || !float.IsFinite(pos.Y)) return;
        var drops = State.Drops;
        foreach (var drop in drops)
            if (drop.Item == i && MathF.Abs(drop.X - pos.X) < 34 && MathF.Abs(drop.Y - pos.Y) < 85)
            {
                drop.Units = Math.Min(999, drop.Units + Math.Min(999, count));
                return;
            }
        if (drops.Count >= 96) drops.RemoveAt(0);
        drops.Add(new()
        {
            X = Math.Clamp(pos.X, 45, 7635),
            Y = MathF.Max(24, pos.Y),
            Item = i,
            Units = Math.Min(999, count),
            Vx = (drops.Count % 2 == 0 ? 1 : -1) * 64,
            Vy = 152
        });
    }

    public void Step(float dt)
    {
        if (dt <= 0) return;
        State.Clock += dt;
        RollCart(dt);
        VisitCabin();
        if (State.Clock >= State.Restock)
        {
            State.Restock = State.Clock + 50;
            foreach (var market in State.Stores)
                for (int i = 0; i < market.Count; ++i) market[i] += market[i] < 4 ? 1 : market[i] > 12 ? -1 : 0;
        }
        foreach (var d in State.Drops)
        {
            bool river = InWater(d.X);
            var profile = d.Profile;
            float floor = !river ? 10 : Frozen ? WaterLevel + 13 : profile.Buoyancy < 1 ? -86 : WaterLevel - 4;
            if (river && !Frozen && d.Y <= WaterLevel) d.Vx += (Flow - d.Vx) * Math.Min(1, dt * 4);
            if (Surface?.Invoke(d.X, d.Y - 10) is { } support && support + 10 > floor && d.Vy <= 0) floor = support + 10;
            d.Vy -= 990 * dt;
            d.X = Math.Clamp(d.X + d.Vx * dt, 45, 7635);
            d.Y += d.Vy * dt;
            if (d.Y >= floor) continue;
            d.Y = floor;
            d.Vy = d.Vy < -64 ? -d.Vy * (.48f - profile.Mass * .06f) : 0;
            d.Vx *= river ? Frozen ? .994f : .95f : 1 - profile.Friction * .72f;
        }

        foreach (var player in State.Players.Values) player.Wanted = Math.Max(0, player.Wanted - dt);
        for (int side = 0; side < 2; ++side)
        {
            float market = side == 0 ? Market : East;
            float x = State.Guards[side];
            float target = market + 125 + 183 * MathF.Sin(.28f * State.Clock + side * 4);
            int chase = -1;
            foreach (var (id, p) in State.Players)
            {
                if (p.Wanted <= 0 || State.Clock - p.SeenAt > .25f || MathF.Abs(p.LastX - market) > 1260) continue;
                if (chase != -1 && MathF.Abs(p.LastX - x) >= MathF.Abs(target - x)) continue;
                chase = id;
                target = p.LastX;
            }
            State.Chase[side] = chase;
            var limit = (chase >= 0 ? 337 : 72) * dt;
            State.Guards[side] += Math.Clamp(target - x, -limit, limit);
            if (chase < 0 || MathF.Abs(x - target) > 34) continue;
            var caught = Pack(chase);
            if (caught.LastY > 93) continue;
            int fine = Math.Min(caught.Gold, 12);
            caught.Gold -= fine;
            caught.Wanted = 0;
            Tell(caught, $"Guard caught you   -{fine} gold", false);
        }
    }

    private bool Tell(Traveller p, string text, bool success)
    {
        p.Message = text;
        p.MessageUntil = State.Clock + 2.3f;
        return success;
    }

    private void Spark(float x, int item)
    {
        State.FlashX = x;
        State.FlashItem = item;
        State.FlashUntil = State.Clock + .72f;
    }

    internal static int Shop(float x) => MathF.Abs(x - Market) < 140 ? 0 : MathF.Abs(x - East) < 140 ? 1 : -1;
    private static bool Near(float x, float target) => MathF.Abs(x - target) < 90;
    private VillageDrop? Pickup(Vector2f pos) => State.Drops
        .Where(d => MathF.Abs(pos.X - d.X) < 81 && MathF.Abs(pos.Y - d.Y) < 96)
        .MinBy(d => MathF.Abs(pos.X - d.X));

    private static int SiteAt(float x)
    {
        int nearest = -1;
        float dist = 90;
        for (int i = 0; i < Sites.Length; i++)
        {
            float gap = MathF.Abs(Sites[i].X - x);
            if (gap < dist) { nearest = i; dist = gap; }
        }
        return nearest;
    }

    internal int Price(int side, int item, bool buying, Traveller p)
    {
        int market = (side == 1 && item is Leaf or Hide or Tonic) || (side == 0 && item is Grain or Ore) ? 3 : 0;
        int scarcity = State.Stores[side][item] switch { <= 1 => 2, < 4 => 1, > 8 => -1, _ => 0 };
        return Math.Max(1, Prices[item] + market + scarcity - (buying ? 0 : p.Skills.GetValueOrDefault("Trading") >= 8 ? 1 : 2));
    }

    public string Prompt(int id, Vector2f pos)
    {
        var p = Pack(id);
        if (Fugitive(id, pos) is { } target) return $"{{Use}}  Make an arrest   +{Math.Min(target.Gold, 6)}g bounty";
        if (Pickup(pos) is { } d) return $"{{Use}}  Take {Goods[d.Item]} x{d.Units}";
        if (pos.Y > 109) return "Drop down to interact";
        int side = Shop(pos.X);
        if (side >= 0)
        {
            int i = p.Choice;
            return $"{Goods[i]}   {{Buy}}  Buy {Price(side, i, true, p)}g    {{Sell}}  Sell {Price(side, i, false, p)}g    {{NextItem}}  Next";
        }
        if (Near(pos.X, Clinic)) return $"{{Use}}  Deliver tonic  +{(Recovered ? 7 : 20) + Freight(id, 1)}g";
        if (State.Cart.Driver < 0 && CartNear(pos)) return "{Cart}  Hitch cart   +32 kg";
        if (Near(pos.X, Home) && FindSeller(id) is { } seller)
            return $"{{Buy}}  Buy {Goods[seller.Listing]}  {ListPrice(seller)}g     {{Use}}  Use plot";
        if (Near(pos.X, Home) && p.Listing >= 0)
            return $"Selling {Goods[p.Listing]}   {ListPrice(p)}g     {{ListGoods}}  Reclaim";
        if (Near(pos.X, Home)) return p.House switch
        {
            0 => "{Use}  Build cabin   2 timber + 1 iron",
            1 => "{Use}  Expand  2 timber + 1 hide    {ListGoods}  List item",
            _ => "{Use}  Collect herbs    {ListGoods}  List item"
        };
        int site = SiteAt(pos.X);
        if (site == 4) return State.TrapAt < 0 ? "{Use}  Set snare    {Craft}  Craft from timber + iron" :
            State.TrapAt > State.Clock ? $"Trap set   {Math.Ceiling(State.TrapAt - State.Clock)}s" : "{Use}  Collect hide";
        if (site >= 0) return State.Clock >= State.Ready[site]
            ? $"{{Use}}  Gather {Goods[Sites[site].Item]} x{Sites[site].Count}"
            : $"Regrowing  {Math.Ceiling(State.Ready[site] - State.Clock)}s";
        if (p.Towing) return "{Cart}  Park cart    Cross town for +8g";
        return p.Bag[Leaf] >= 2 ? "{Craft}  Brew tonic" : p.Bag[Tonic] > 0 ? "Clinic east   >" : "{Pack}  Pack and field guide";
    }

    public bool Act(int id, Vector2f pos, VillageAct act)
    {
        var p = Pack(id);
        Observe(id, pos);
        bool Fail(string text) => Tell(p, text, false);
        bool Done(string text, int item)
        {
            Spark(pos.X, item);
            return Tell(p, text, true);
        }
        bool Fits(int item, int count) => p.Weight + Mass[item] * count <= p.Capacity;
        int i = p.Choice;
        switch (act)
        {
            case VillageAct.Cart: return Hitch(id, p, pos);
            case VillageAct.ListGoods: return ListGoods(id, p, pos);
            case VillageAct.Buy when Near(pos.X, Home) && pos.Y <= 109:
                return BuyListing(id, p);
            case VillageAct.Next:
                p.Choice = (p.Choice + 1) % Goods.Length;
                return Tell(p, $"{Goods[p.Choice]}   x{p.Bag[p.Choice]}", true);
            case VillageAct.Drop:
                if (!TrySpend(id, Keys[i])) return Fail("Select a carried item");
                SpawnDrop(pos, Keys[i], 1);
                return Tell(p, $"Dropped {Goods[i]}", true);
            case VillageAct.Craft:
                if (p.Bag[Leaf] >= 2 && (i != Snare || p.Bag[Wood] < 1 || p.Bag[Ore] < 1))
                {
                    p.Bag[Leaf] -= 2;
                    ++p.Bag[Tonic];
                    p.Choice = Tonic;
                    Gain(id, "Alchemy", 2);
                    return Done("Brewed tonic   Deliver it to the east clinic", Tonic);
                }
                if (p.Bag[Wood] > 0 && p.Bag[Ore] > 0)
                {
                    --p.Bag[Wood]; --p.Bag[Ore]; ++p.Bag[Snare];
                    p.Choice = Snare;
                    Gain(id, "Engineering");
                    return Done("Snare ready   Set it beyond the river", Snare);
                }
                return Fail("Need 2 herbs or 1 timber + 1 ore");
            case VillageAct.Buy:
            case VillageAct.Sell:
            case VillageAct.Steal:
                int side = Shop(pos.X);
                if (side < 0 || pos.Y > 109) return Fail("Stand by a striped market stall");
                var stock = State.Stores[side];
                int price = Price(side, i, act == VillageAct.Buy, p);
                if (p.Wanted > 0) return Fail("Wanted   Lose the patrol first");
                if (act == VillageAct.Sell)
                {
                    if (p.Bag[i] <= 0) return Fail("You have none to sell");
                    if (stock[i] >= 60) return Fail("The stall is full");
                    int freight = PayFreight(id, side);
                    ++stock[i]; --p.Bag[i]; p.Gold += price + freight;
                    Gain(id, "Trading");
                    return Done($"Sold {Goods[i]}   +{price}g" + (freight > 0 ? "   +8g freight" : ""), i);
                }
                if (stock[i] == 0) return Fail("Sold out   Caravan due soon");
                if (!Fits(i, 1)) return Fail("Too heavy   Drop an item first");
                if (act == VillageAct.Buy && p.Gold < price) return Fail("Short on gold   Gather nearby");
                --stock[i]; ++p.Bag[i];
                if (act == VillageAct.Steal)
                {
                    p.Wanted = Math.Max(9, 26 - p.Skills.GetValueOrDefault("Thieving"));
                    Gain(id, "Thieving");
                    return Done($"Stole {Goods[i]}   Run from the guard", i);
                }
                p.Gold -= price;
                Gain(id, "Trading");
                return Done($"Bought {Goods[i]}   -{price}g", i);
            case VillageAct.Use: break;
            default: return false;
        }

        if (Fugitive(id, pos) is { } wanted) return AssistPatrol(id, p, wanted);
        if (Pickup(pos) is { } drop)
        {
            int amount = Math.Min(drop.Units, (p.Capacity - p.Weight) / Mass[drop.Item]);
            if (amount <= 0) return Fail("Too heavy   Sell or drop something");
            p.Bag[drop.Item] += amount;
            p.Choice = drop.Item;
            drop.Units -= amount;
            if (drop.Units == 0) State.Drops.Remove(drop);
            return Done($"+{amount}  {Goods[drop.Item]}", drop.Item);
        }
        if (pos.Y > 109) return Fail("Get closer to the ground");
        if (Near(pos.X, Clinic))
        {
            if (!TrySpend(id, "tonic")) return Fail("Bring tonic   Brew two herbs");
            int reward = Recovered ? 7 : 20;
            int bonus = PayFreight(id, 1);
            p.Gold += reward + bonus;
            ++p.Deliveries;
            Gain(id, "Trading", 3);
            State.ClinicUntil = State.Clock + 95 + Math.Min(30, p.Skills.GetValueOrDefault("Alchemy") / 4);
            State.Stores[1][Tonic] = Math.Min(60, State.Stores[1][Tonic] + 1);
            return Done($"Clinic open   +{reward}g" + (bonus > 0 ? "    +8g freight" : "    East market supplied"), Tonic);
        }
        if (Near(pos.X, Home))
        {
            if (p.House >= 2)
            {
                if (p.GardenReady > State.Clock) return Fail("Garden regrowing");
                if (!Fits(Leaf, 2)) return Fail("Pack full");
                p.GardenReady = State.Clock + 20;
                p.Bag[Leaf] += 2;
                return Done("Garden harvest   +2 herbs", Leaf);
            }
            int extra = p.House == 0 ? Ore : Hide;
            if (p.Bag[Wood] < 2 || p.Bag[extra] < 1) return Fail($"Need 2 timber + 1 {Goods[extra]}");
            p.Bag[Wood] -= 2;
            --p.Bag[extra];
            ++p.House;
            Gain(id, "Engineering", 3);
            return Done(p.House == 1 ? "Cabin built   +6 kg capacity" : "Garden built   +6 kg capacity", Wood);
        }
        int index = SiteAt(pos.X);
        if (index < 0) return Fail("Find a stall, crop or loose item");
        if (index == 4)
        {
            if (State.TrapAt < 0)
            {
                if (!TrySpend(id, "snare")) return Fail("Craft a snare from timber and ore");
                State.TrapAt = State.Clock + 12 - Math.Min(7, p.Skills.GetValueOrDefault("Trapping") / 2);
                State.Trapper = id;
                return Done("Snare set   Come back in 12s", Snare);
            }
            if (State.TrapAt > State.Clock) return Fail("Snare waiting");
            if (State.Trapper != id && State.Clock - State.TrapAt < 40) return Fail("Another hunter set this trap");
            if (!Fits(Hide, 1)) return Fail("Pack full");
            ++p.Bag[Hide];
            Gain(id, "Trapping", 2);
            State.TrapAt = -1;
            return Done("Hide recovered   Expand your cabin", Hide);
        }

        var (_, Item, Count, Delay) = Sites[index];
        if (State.Ready[index] > State.Clock) return Fail("Give it time to recover");
        if (!Fits(Item, Count)) return Fail("Pack full   Drop an item first");
        p.Bag[Item] += Count;
        p.Choice = Item;
        var skill = Item switch { Ore => "Mining", Wood => "Forestry", Grain => "Farming", _ => "Foraging" };
        // More experienced workers leave a site in better condition for everyone.
        float recovery = 1f - Math.Min(35, p.Skills.GetValueOrDefault(skill)) * .01f;
        State.Ready[index] = State.Clock + Delay * recovery;
        Gain(id, skill);
        return Done($"+{Count}  {Goods[Item]}", Item);
    }
}
