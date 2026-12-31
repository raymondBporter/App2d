using App2d.Core.Input;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Simulation.Wilds;

namespace App2d.Tests.Game.Simulation;

/// <summary>World-level checks on the flat rescue trail, with no camera, save file or rendering.</summary>
public sealed class FrontierTests
{
    private static World FlatWorld()
    {
        var map = new EditableTileMap2D(120, 64, 32, 32, new(0, -512));
        map.Fill((x, y) => y < 16 || x is 0 or 119 ? TileKind2D.Solid : TileKind2D.Empty);
        return new World(new(LevelFiles.HeroTraversal(), map,
            [new(1, ThingKind.PlayerSpawn, "Start", true, new(320, 34))])
        {
            PlayerMaximumHealth = Roster.HeroHealth
        });
    }

    private static (World World, Frontier Trail) Trail(FrontierLayout? layout = null)
    {
        var world = FlatWorld();
        return (world, new Frontier(world, layout ?? RescueTrail.Layout));
    }

    [Theory]
    [InlineData(Keys.B)]
    [InlineData(Keys.H)]
    [InlineData(Keys.T)]
    public void WildsKeysOnlyTriggerTheirOwnActionInWildsMode(Keys key)
    {
        var input = new InputState();
        var wilds = new WildsInput(new GameControls(profile: WildsControls.Profile));
        input.SetKey(key, true);
        Assert.Equal(default(PlayerCommand), new PlayerInput().Capture(input));
        Assert.Equal(new WildsCommand
        {
            GravityHeld = key == Keys.B,
            RallyHeld = key == Keys.H,
            RockfallHeld = key == Keys.T
        }, wilds.Capture(input));
        input.EndFrame();
        input.SetKey(key, false);
        Assert.Equal(default(WildsCommand), wilds.Capture(input));
    }

    [Fact]
    public void HoldingThenReleasingLiftsAStoneAndFreesOneCalf()
    {
        var (world, trail) = Trail();
        var (idle, idleTrail) = Trail();
        using var _w = world;
        using var _t = trail;
        using var _iw = idle;
        using var _it = idleTrail;
        var count = trail.Herd.Animals.Count;
        var controls = new GameControls(profile: WildsControls.Profile);
        var playerInput = new PlayerInput(controls);
        var wildsInput = new WildsInput(controls);
        var input = new InputState();
        input.SetKey(Keys.B, true);
        for (int i = 0; i < 55; i++)
        {
            trail.Input = wildsInput.Capture(input);
            world.Step(playerInput.Capture(input));
            input.EndFrame();
        }
        input.SetKey(Keys.B, false);
        Assert.NotNull(trail.Field.Carrying);
        Assert.Equal(1f, trail.Field.Charge);
        Assert.False(trail.Gates[0].Open);
        int throws = 0, freed = 0;
        for (int i = 0; i < 30; i++)
        {
            trail.Input = wildsInput.Capture(input);
            world.Step(playerInput.Capture(input));
            input.EndFrame();
            foreach (var e in world.Events)
            {
                if (e is WildImpact { Kind: WildCue.Throw }) throws++;
                if (e is WildImpact { Kind: WildCue.Free }) freed++;
            }
        }
        for (int i = 0; i < 85; i++) idle.Step(default);
        Assert.Equal(0, idleTrail.Rescued);
        Assert.False(idleTrail.Gates[0].Open);
        Assert.Null(trail.Field.Carrying);
        Assert.Equal(1, throws);
        Assert.Equal(1, freed);
        Assert.True(trail.Gates[0].Open);
        Assert.Equal(1, trail.Rescued);
        Assert.Equal(count + 1, trail.Herd.Animals.Count);
        var freedCalf = trail.Herd.Animals[^1];
        Assert.True(freedCalf.IsCalf);
        Assert.Same(trail.Herd.Animals[0], freedCalf.Parent);
        Assert.True(freedCalf.Position.X > trail.Gates[0].Center.X);
        Assert.Null(trail.FinishTime);
    }

    [Fact]
    public void FreedCalvesJoinTheNearestLivingFamilyInSeparatePositions()
    {
        var herd = new WildlifePack(0, 3800, 0);
        var fallen = herd.AddFamily(600, 1);
        var adult = herd.AddFamily(1480, 1);
        herd.AddFamily(3100, -1);
        herd.Hit(fallen, default, fallen.Health);
        var first = herd.AddCalf(620, 1);
        var second = herd.AddCalf(620, 1);
        Assert.Same(adult, first.Parent);
        Assert.Same(adult, second.Parent);
        for (int i = 0; i < 300; ++i) herd.Step(World.TickSeconds, new(320, 34), false);
        Assert.True(first.Position.X < adult.Position.X);
        Assert.True(second.Position.X < first.Position.X - 30);
        Assert.InRange(adult.Position.X - second.Position.X, 200f, 400f);
    }

    [Fact]
    public void CallingTheHerdSendsOneChargeThroughTheFirstGate()
    {
        var (world, trail) = Trail();
        using var _w = world;
        using var _t = trail;
        var adult = trail.Herd.Animals[0];
        trail.Input = new(RallyHeld: true);
        world.Step(default);
        Assert.Contains(world.Events, e => e is WildImpact { Kind: WildCue.Call });
        Assert.Equal(world.Player.Position.X, trail.CallOrigin.X);
        Assert.True(trail.CallDelay > 0);
        Assert.False(adult.Attacking);
        bool charged = false;
        for (int i = 0; i < 260; i++)
        {
            world.Step(default);
            Assert.DoesNotContain(world.Events, e => e is WildImpact { Kind: WildCue.Call });
            charged |= adult.Attacking && adult.Velocity.X < 0;
        }
        Assert.True(charged);
        Assert.True(trail.Gates[0].Open);
        Assert.Equal(0f, trail.CallDelay);
    }

    [Fact]
    public void RockfallRequiresAFreshPressAfterCooldownAndKeepsOnlyTwoWaves()
    {
        var (world, trail) = Trail();
        using var _w = world;
        using var _t = trail;
        var rocks = trail.Field.Stones;
        int initial = rocks.Count;
        trail.Input = new(RockfallHeld: true);
        world.Step(default);
        Assert.Contains(world.Events, e => e is WildImpact { Kind: WildCue.Thunder });
        Assert.True(trail.RainDelay > 0);
        Assert.Equal(initial + 5, rocks.Count);
        var firstWave = rocks.Skip(initial).ToArray();
        Assert.All(firstWave, rock =>
        {
            Assert.True(rock.Center.X > world.Player.Position.X);
            Assert.True(rock.Center.Y > world.Player.Position.Y && rock.Velocity.Y < 0);
        });
        trail.Input = default;
        world.Step(default);
        trail.Input = new(RockfallHeld: true);
        for (int i = 0; i < 190; i++) world.Step(default);
        Assert.Equal(0f, trail.RainDelay);
        Assert.Equal(initial + 5, rocks.Count);
        trail.Input = default;
        world.Step(default);
        trail.Input = new(RockfallHeld: true);
        world.Step(default);
        Assert.Equal(initial + 10, rocks.Count);
        trail.Input = default;
        for (int i = 0; i < 190; i++) world.Step(default);
        trail.Input = new(RockfallHeld: true);
        world.Step(default);
        Assert.Equal(initial + 10, rocks.Count);
        Assert.All(firstWave, rock => Assert.DoesNotContain(rock, rocks));
    }

    [Fact]
    public void OrdinaryLevelsStayUnchangedAndWildCampaignHasNoRescueObjectives()
    {
        using var ordinary = FlatWorld();
        var (campaign, wild) = Trail(FrontierLayout.Roaming);
        using var _cw = campaign;
        using var _cf = wild;
        ordinary.Step(default);
        campaign.Step(default);
        Assert.Empty(wild.Gates);
        Assert.NotEmpty(wild.Herd.Animals);
        Assert.NotEmpty(wild.Field.Stones);
    }

    [Fact]
    public void OnlyRoamingWildlifeRepopulatesAfterLongDistanceTravel()
    {
        var (campaign, wild) = Trail(FrontierLayout.Roaming);
        var (rescue, trail) = Trail();
        using var _cw = campaign;
        using var _cf = wild;
        using var _rw = rescue;
        using var _rf = trail;
        var roamingHerd = wild.Herd;
        var roamingField = wild.Field;
        var fixedHerd = trail.Herd;
        var fixedField = trail.Field;

        campaign.Travel(new(2400, 34));
        rescue.Travel(new(2400, 34));
        campaign.Step(default);
        rescue.Step(default);

        Assert.NotSame(roamingHerd, wild.Herd);
        Assert.NotSame(roamingField, wild.Field);
        Assert.Same(fixedHerd, trail.Herd);
        Assert.Same(fixedField, trail.Field);
    }

    [Fact]
    public void RescueTrailCreatesIndependentPensAndHerdsForEachWorld()
    {
        var (first, a) = Trail();
        var (second, b) = Trail();
        using var _w1 = first;
        using var _f1 = a;
        using var _w2 = second;
        using var _f2 = b;
        Assert.NotSame(a.Herd.Animals[0], b.Herd.Animals[0]);
        Assert.NotSame(a.Field.Stones[0], b.Field.Stones[0]);
        Assert.NotSame(a.Gates[0], b.Gates[0]);
        Assert.Equal([(620f, 1, 1), (1910f, 2, 1), (3320f, 3, -1)],
            a.Gates.Select(g => (g.Center.X, g.Boards, g.ReleaseDirection)));
    }

    [Fact]
    public void WeatherBuildsAndClearsWhileAnimalsActWithoutPlayerInput()
    {
        var (world, trail) = Trail();
        using var _w = world;
        using var _t = trail;
        var adult = trail.Herd.Animals[0];
        float start = adult.Position.X;
        bool thunder = false, moved = false;
        Assert.Equal(0f, trail.Storm);
        for (int i = 0; i < 60 * 17; ++i)
        {
            world.Step(default);
            thunder |= world.Events.Any(e => e is WildImpact { Kind: WildCue.Thunder });
            moved |= Math.Abs(adult.Position.X - start) > 70;
        }
        Assert.True(thunder);
        Assert.True(moved);
        Assert.Equal(1f, trail.Storm);
        Assert.True(trail.Wind > .24f);
        for (int i = 0; i < 60 * 17; ++i) world.Step(default);
        Assert.Equal(0f, trail.Storm);
        Assert.InRange(trail.Wind, -.16f, .16f);
    }

    [Fact]
    public void RescuingEveryCalfLocksTheFinishTimeOnlyOnce()
    {
        var (world, trail) = Trail();
        using var _w = world;
        using var _t = trail;
        // Run up to each gate and attack. Herd or flying stone assists count, exactly as in play.
        foreach (var gate in trail.Gates)
        {
            for (int i = 0; !gate.Open && i < 600; ++i)
            {
                float dx = gate.Center.X - world.Player.Position.X;
                world.Step(new PlayerCommand
                {
                    MoveX = Math.Abs(dx) > 76 ? Math.Sign(dx) : 0,
                    LeftWeaponHeld = Math.Abs(dx) < 110 && i % 19 == 0
                });
            }
            Assert.True(gate.Open);
        }
        Assert.Equal(3, trail.Rescued);
        var finished = trail.FinishTime;
        Assert.NotNull(finished);
        for (int i = 0; i < 90; ++i) world.Step(default);
        Assert.Equal(finished, trail.FinishTime);
        Assert.Equal(3, trail.Rescued);
    }
}
