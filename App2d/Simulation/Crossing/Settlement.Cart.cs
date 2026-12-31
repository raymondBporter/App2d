using App2d.Core.Library.Materials;

namespace App2d.Simulation.Crossing;

/// <summary>One shared cart. Only the driver's pack receives its payload allowance.</summary>
public sealed record Handcart
{
    [System.Text.Json.Serialization.JsonIgnore]
    public static MaterialProfile Profile => MaterialProfiles.Get(Material.Wood).Scaled(1.8f);
    public const int Payload = 32;
    public int Driver { get; set; } = -1;
    public int Origin { get; set; }
    public float X { get; set; } = 460;
    public float Y { get; set; }
    public float Vx { get; set; }
    public float Vy { get; set; }
    public float Spin { get; set; }
    public float Tilt { get; set; }
    public float Bounce { get; set; }
}

public sealed partial class Settlement
{
    public Func<float, float, float?>? Surface { get; set; }
    public float WaterLevel { get; set; }
    public bool Frozen { get; set; }
    public float Flow { get; set; }

    private static bool InWater(float x) => x is > 2816 and < 3328;
    private bool CartNear(Vector2f position) =>
        MathF.Abs(position.X - State.Cart.X) < 125 && MathF.Abs(position.Y - State.Cart.Y - 30) < 104;

    private bool Hitch(int id, Traveller player, Vector2f pos)
    {
        var cart = State.Cart;
        if (cart.Driver == id)
        {
            if (player.Weight > player.OnFootCapacity)
                return Tell(player, $"Drop {player.Weight - player.OnFootCapacity} kg before parking", false);
            cart.Driver = -1;
            player.Towing = false;
            return Tell(player, "Cart parked", true);
        }
        if (cart.Driver >= 0) return Tell(player, "Another traveller is towing the cart", false);
        if (!CartNear(pos)) return Tell(player, $"Cart at {(int)cart.X}   Get closer", false);
        cart.Driver = id;
        player.Towing = true;
        if (cart.X < 1000) cart.Origin = 0;
        if (cart.X > 6660) cart.Origin = 1;
        return Tell(player, "Cart hitched   +32 kg   +8g for distant deliveries", true);
    }

    private int Freight(int id, int side)
    {
        var cart = State.Cart;
        if (cart.Driver != id || cart.Origin == side) return 0;
        return (side == 1 ? cart.X > 6560 : cart.X < 940) ? 8 : 0;
    }

    private int PayFreight(int id, int side)
    {
        int pay = Freight(id, side);
        if (pay > 0)
        {
            State.Cart.Origin = side;
            Gain(id, "Trading", 2);
        }
        return pay;
    }

    private void RollCart(float dt)
    {
        var c = State.Cart;
        Traveller? driver = null;
        if (c.Driver >= 0)
        {
            State.Players.TryGetValue(c.Driver, out driver);
            if (driver is null || State.Clock - driver.SeenAt > 2.5f || MathF.Abs(driver.LastX - c.X) > 565)
            {
                // A disconnect or long teleport leaves excess goods at the cart. No items vanish.
                if (driver != null)
                {
                    driver.Towing = false;
                    for (int i = 0; i < Keys.Length && driver.Weight > driver.Capacity; ++i)
                    {
                        int excess = driver.Weight - driver.Capacity;
                        int dropped = Math.Min(driver.Bag[i], (excess + Mass[i] - 1) / Mass[i]);
                        if (dropped == 0) continue;
                        driver.Bag[i] -= dropped;
                        SpawnDrop(new(c.X, c.Y + 24), Keys[i], dropped);
                    }
                    Tell(driver, "Cart unhitched   Excess cargo left with it", false);
                }
                c.Driver = -1;
                driver = null;
            }
        }

        bool river = InWater(c.X);
        bool wet = river && !Frozen && c.Y < WaterLevel;
        float load = driver == null ? 0 : (float)driver.Weight / driver.Capacity;
        float factor = 1 + load;
        float acceleration = 0;
        if (driver != null)
        {
            // A slack rope allows a change of direction. A taut rope accelerates the axle.
            var dist = driver.LastX - c.X;
            float stretch = dist - Math.Clamp(dist, -83, 83);
            acceleration = 106 * stretch / factor;
            if (MathF.Abs(dist) > 215) acceleration *= 1.75f;
            acceleration -= c.Vx * (stretch == 0 ? 6 : 11) / factor;
        }
        else acceleration = -c.Vx * (river && Frozen ? .6f : 5.5f);
        if (wet) acceleration += (Flow - c.Vx) * 3.2f;
        c.Vx = Math.Clamp(c.Vx + acceleration * dt, -721, 721);
        if (MathF.Abs(c.Vx) < .05f) c.Vx = 0;
        c.X = Math.Clamp(c.X + c.Vx * dt, 79, 7600);
        c.Spin = (c.Spin - c.Vx * dt / 13) % MathF.Tau;
        c.Bounce = Math.Max(0, c.Bounce - dt * 6);
        float baseY = river ? Frozen ? WaterLevel + 3 : -96 : 0;
        float support = Math.Max(baseY, Surface?.Invoke(c.X, c.Y) ?? baseY);
        float force = -1210;
        if (wet)
        {
            float displacement = Math.Clamp((WaterLevel - c.Y) / 46, 0, 1);
            float buoyancy = Handcart.Profile.Buoyancy;
            force += 1210 * displacement * buoyancy / (1 + .55f * load) - 5 * c.Vy;
        }
        c.Vy += force * dt;
        c.Y += c.Vy * dt;
        if (c.Y <= support)
        {
            c.Y = support;
            if (c.Vy < -120) c.Bounce = .9f;
            c.Vy = 0;
        }
        float target = Math.Clamp(-acceleration * .000025f, -.12f, .12f);
        c.Tilt += (target - c.Tilt) * Math.Min(1, dt * 10);
    }
}
