using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Wilds;

namespace App2d.Tests.Game.Simulation;

public sealed class StoneFieldTests
{
    private static World Arena(bool ledge = false, bool wall = false)
    {
        var map = TestLevels.Map();
        map.Fill((x, y) => y == 19 || wall && x == 22 ? TileKind2D.Solid :
            ledge && y == 23 ? TileKind2D.OneWay : TileKind2D.Empty);
        return new World(new(TestLevels.Body(), map, [new(1, ThingKind.PlayerSpawn, "Start", true, new(0, 28))]));
    }

    private static void Advance(StoneField field, int ticks, bool held = false, float aim = 0, float wind = 0)
    {
        for (var i = 0; i < ticks; i++) field.Step(World.TickSeconds, held, aim, wind);
    }

    [Fact]
    public void CatchesNearestAndKeepsAimWhenBothKeysAreReleased()
    {
        using var world = Arena();
        var field = new StoneField(world);
        field.Add(new(430, 20), 20);
        field.Add(new(-125, 20), 20);
        Advance(field, 55, held: true, aim: 1);
        var rock = field.Stones[1];
        Assert.Same(rock, field.Carrying);
        Assert.False(rock.CanHit);
        Assert.Equal(1f, field.Charge);
        Assert.InRange(rock.Center.X, 60, 75);
        Advance(field, 1);
        Assert.Null(field.Carrying);
        Assert.True(rock.Velocity.Y > 650);
        Assert.True(rock.CanHit);
        field.HitActor(rock, rock.Center + new Vector2f(20, 0));
        Assert.True(rock.Velocity.X < 0);
        Assert.False(rock.CanHit);
        Assert.True(rock.HitCooldown > 0);
    }

    [Fact]
    public void ChargedThrowBanksOffSolidWallAndCannotGrabThroughIt()
    {
        using var world = Arena(wall: true);
        var field = new StoneField(world);
        field.Add(new(310, 20), 20);
        Advance(field, 3, held: true);
        Assert.Null(field.Carrying);
        field.Add(new(90, 20), 20);
        Advance(field, 50, held: true);
        var strongest = 0f;
        field.Impact += (_, _, speed) => strongest = MathF.Max(strongest, speed);
        Advance(field, 7);
        Assert.True(strongest > 960);
        Assert.True(field.Stones[1].Velocity.X < -750);
    }

    [Fact]
    public void PredictedWindAndBankAgreeWithTheShotWithoutApplyingDamage()
    {
        using var world = Arena(wall: true);
        var field = new StoneField(world);
        field.Add(new(112, 19), 19);
        Advance(field, 52, held: true, wind: -.7f);
        var hits = 0;
        field.Impact += (_, _, _) => hits++;
        Span<Vector2f> path = stackalloc Vector2f[6];
        Assert.Equal(path.Length, field.Preview(path));
        Assert.Equal(0, hits);
        Assert.True(field.Stones[0].Held);
        // Six points with seven 180 Hz substeps each = 14 game ticks.
        Advance(field, 14, wind: -.7f);
        Assert.Equal(1, hits);
        Assert.InRange(Vector2f.Distance(path[^1], field.Stones[0].Center), 0, .01f);
    }

    [Fact]
    public void RisingStonePassesLedgeThenSettlesOnTop()
    {
        using var world = Arena(ledge: true);
        var field = new StoneField(world);
        field.Add(new(20, 22), 22);
        var s = field.Stones[0];
        field.Kick(s.Center, 5, new(0, 900));
        Advance(field, 25);
        Assert.True(s.Center.Y > 200);
        Advance(field, 130);
        Assert.InRange(s.Center.Y, 149.95f, 150.05f);
        Assert.InRange(s.Velocity.Length(), 0f, .01f);
    }

    [Fact]
    public void WindChangesTheLandingPointAndHeavyStoneTransfersMomentum()
    {
        using var world = Arena();
        var field = new StoneField(world);
        field.Add(new(0, 230), 24);
        field.Add(new(92, 230), 18);
        field.Kick(field.Stones[0].Center, 6, new(550, 0));
        Advance(field, 10);
        Assert.True(field.Stones[1].Velocity.X > field.Stones[0].Velocity.X);
        var gust = new StoneField(world);
        gust.Add(new(0, 230), 17);
        Advance(gust, 24, wind: -1);
        Assert.True(gust.Stones[0].Center.X < -15);
    }
}
