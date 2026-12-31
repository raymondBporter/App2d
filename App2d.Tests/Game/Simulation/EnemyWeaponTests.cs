using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Actors.Hybrids;
using App2d.Core.Physics;
using App2d.Simulation.Enemies;

namespace App2d.Tests.Game.Simulation;

/// <summary>Enemies that fight with a weapon from the catalog, which decides their attack.</summary>
public sealed class EnemyWeaponTests
{
    private const float Tick = 1 / 60f;

    private static Enemy Spawn(EnemyType type)
    {
        var enemy = new Enemy(new(1), type, new PhysicsWorld2D(), default, default);
        enemy.SetSimulationEnabled(true);
        return enemy;
    }

    private static void Step(Enemy enemy, Vector2f target)
    {
        enemy.Update(Tick, target);
        enemy.SyncAfterPhysics();
        enemy.AdvanceShots();
    }

    [Fact]
    public void EnemyLaunchAnchorsMatchTheirScaledHandMounts()
    {
        foreach (var type in new[] { Roster.CinderArcher, Roster.RockThrower, Roster.WingedThrower, Roster.CentaurArcher, Roster.WingedCentaur })
        {
            var anchor = type.Character.Action("attack")!.LaunchAnchor;
            Assert.True(anchor.HasValue);
            var held = Assert.Single(type.Character.Worn, item => item.LaunchPoint.HasValue);
            Assert.Equal(held.Mount, anchor.Value.Mount);
            Assert.Equal(held.LaunchPoint, anchor.Value.Offset);
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void ArrowsHaveASmallForwardMinimumOnlyAtCloseRange(int facing)
    {
        var type = Roster.CinderArcher;
        var flight = type.Character.Action("attack")!.Projectile!.FlightSeconds;
        foreach (var distance in new[] { 10, 60, 170 })
        {
            var enemy = Spawn(type);
            var target = new Vector2f(facing * distance, 0);
            for (var tick = 0; tick < 180 && enemy.Shots.Count == 0; tick++) Step(enemy, target);
            var arrow = Assert.Single(enemy.Shots);
            Assert.Equal(ProjectileId.Arrow, arrow.ProjectileId);
            var expected = distance == 170 ? (target.X - arrow.Origin.X) / flight : facing * 120f;
            Assert.Equal(expected, arrow.Velocity.X, .01f);
            Assert.Equal((target.Y - arrow.Origin.Y) / flight + arrow.Gravity * (flight / 2 - Tick), arrow.Velocity.Y, .01f);
        }
    }

    [Fact]
    public void TheSwordsmanChainsThePlayersThreeSwingsThenWaits()
    {
        var type = Roster.Swordsman;
        var enemy = Spawn(type);
        var target = new Vector2f(40, 0);
        var swings = new List<(string Name, int Start, int End)>();
        string? current = null;
        for (var tick = 0; tick < 400; tick++)
        {
            Step(enemy, target);
            var name = type.Character.Action(enemy.ActionName) is null ? null : enemy.ActionName;
            if (name == current) continue;
            if (current is not null) swings[^1] = swings[^1] with { End = tick };
            if (name is not null) swings.Add((name, tick, -1));
            current = name;
        }

        Assert.Equal(["attack", "follow-up", "forehand", "attack"], swings.Take(4).Select(swing => swing.Name));
        // Each swing runs straight into the next, and lasts as long as the enemy's slowed clip.
        var (Name, Start, End) = swings[0];
        var expected = type.Character.Action("attack")!.Clip.Duration / Tick;
        Assert.InRange(End - Start, expected - 2, expected + 2);
        Assert.InRange(swings[1].Start - End, 0, 2);
        Assert.InRange(swings[2].Start - swings[1].End, 0, 2);
        // Only the last is followed by the wait.
        Assert.InRange(swings[3].Start - swings[2].End, type.Control.Cooldown / Tick - 2, type.Control.Cooldown / Tick + 3);
    }

    [Fact]
    public void ASwordsmanWhoseTargetGetsAwayStartsTheComboAgain()
    {
        var enemy = Spawn(Roster.Swordsman);
        var near = new Vector2f(40, 0);
        var names = new List<string>();
        string? current = null;
        for (var tick = 0; tick < 500; tick++)
        {
            // Out of reach overhead from the end of the first swing for two seconds.
            var away = tick is > 20 and < 140;
            Step(enemy, away ? new(40, 400) : near);
            var name = Roster.Swordsman.Character.Action(enemy.ActionName) is null ? null : enemy.ActionName;
            if (name is not null && name != current) names.Add(name);
            current = name;
        }

        Assert.Equal(["attack", "attack", "follow-up"], names.Take(3));
    }

    [Fact]
    public void TheWingedThrowerHoldsItsPlaceInTheAirAndThrowsItsWeaponsJavelinAtItsTarget()
    {
        var type = Roster.WingedThrower;
        var enemy = Spawn(type);
        var start = enemy.Position;
        // Where it would choose to hover for this target is where it already is.
        var target = start + new Vector2f(type.Control.Range * 40 * .75f, -type.Control.Flight!.HoverHeight * 40);
        var nearest = float.PositiveInfinity;
        var thrown = false;
        for (var tick = 0; tick < 240; tick++)
        {
            Step(enemy, target);
            Assert.Equal(start, enemy.Position);
            foreach (var shot in enemy.Shots)
            {
                thrown = true;
                Assert.True(shot.Pointed);
                nearest = MathF.Min(nearest, Vector2f.Distance(shot.Position, target));
            }
        }

        Assert.True(thrown);
        Assert.Equal(ProjectileId.Javelin, type.Character.Action("attack")!.Projectile!.Id);
        Assert.InRange(nearest, 0, 16);
    }

    [Fact]
    public void WingsKeepTheirHostsNumberingSoItsClipsAndArtAreUsedAsTheyAre()
    {
        foreach (var (host, wings) in new[] { (PersonSkeleton.Skeleton, Wings.OnPerson), (Centaur.Skeleton, Wings.OnCentaur) })
        {
            Assert.True(wings.Skeleton.Count > host.Count);
            Assert.Equal(host.Joints.ToArray(), wings.Skeleton.Joints.ToArray()[..host.Count]);
            Assert.Equal([.. host.Limbs], wings.Skeleton.Limbs.ToArray()[..host.Limbs.Length]);
            Assert.Equal(host.Mounts.ToArray(), wings.Skeleton.Mounts.ToArray()[..host.Mounts.Length]);
        }
    }

    [Fact]
    public void TheWingedCentaurShootsItsBowFromTheAirAtItsTarget()
    {
        var type = Roster.WingedCentaur;
        var enemy = Spawn(type);
        var start = enemy.Position;
        var target = start + new Vector2f(type.Control.Range * 40 * .75f, -type.Control.Flight!.HoverHeight * 40);
        var nearest = float.PositiveInfinity;
        for (var tick = 0; tick < 240; tick++)
        {
            Step(enemy, target);
            Assert.Equal(start, enemy.Position);
            foreach (var shot in enemy.Shots)
            {
                Assert.True(shot.Pointed);
                nearest = MathF.Min(nearest, Vector2f.Distance(shot.Position, target));
            }
        }

        Assert.InRange(nearest, 0, 16);
    }

    [Fact]
    public void CentaursAndMinotaursMixArmorAndFightWithWeaponsAndCharges()
    {
        EnemyType[] minotaurs =
        [
            Roster.MinotaurSword, Roster.MinotaurFalchion, Roster.MinotaurHammer,
            Roster.MinotaurClub, Roster.MinotaurAxe, Roster.MinotaurSpear,
        ];
        EnemyType[] armoredCentaurs =
        [
            Roster.CentaurSword, Roster.CentaurFalchion, Roster.CentaurAxe,
            Roster.CentaurSpear, Roster.CentaurJavelin, Roster.CentaurHammer,
        ];

        // Every new raider wears a cuirass and random upper pieces, never leg armor, and minotaurs never wear helmets.
        foreach (var type in minotaurs.Concat(armoredCentaurs))
        {
            var names = type.Character.Body.Select(piece => piece.Name).ToHashSet();
            Assert.Contains("armor/plate-cuirass", names);
            Assert.DoesNotContain(names, name => name is "armor/plate-boot" or "armor/plate-greave" or "armor/plate-cuisse");
        }
        foreach (var charger in minotaurs)
        {
            var names = charger.Character.Body.Select(piece => piece.Name).ToHashSet();
            Assert.DoesNotContain("armor/plate-helmet", names);
            Assert.Contains("horns", charger.Character.AllColliders.Select(c => c.Group));
        }

        // A minotaur lowers its grafted bull horns to charge from afar, and chains sword swings up close.
        var flatGround = new PhysicsWorld2D();
        var floor = flatGround.AddBody(App2d.Core.Geometry.Shapes.AxisAlignedRectangle2D.FromSize(4000, 40),
            App2d.Core.Mathematics.Transforms.Similarity2D.FromTranslation(new(0, -20)), BodyMotionType2D.Static);
        floor.CollisionLayer = App2d.Simulation.Layers.World;

        var hornCharger = new Enemy(new(10), Roster.MinotaurSword, flatGround, new(0, 36), App2d.Simulation.Layers.World);
        hornCharger.SetSimulationEnabled(true);
        var sawHornCharge = false;
        for (var tick = 0; tick < 140; tick++)
        {
            flatGround.Step(Tick);
            Step(hornCharger, new(-170, 36));
            sawHornCharge |= hornCharger.ActionName == App2d.Animation.CharacterAnimator.Charge
                && hornCharger.Colliders.Find("near-horn")!.Enabled
                && hornCharger.Body.LinearVelocity.X < -200;
        }
        Assert.True(sawHornCharge);

        // A centaur javelineer hurls short-spear projectiles from its horse body.
        var javelineer = new Enemy(new(11), Roster.CentaurJavelin, flatGround, new(400, 36), App2d.Simulation.Layers.World);
        javelineer.SetSimulationEnabled(true);
        var javelinTarget = new Vector2f(220, 36);
        var threwJavelin = false;
        for (var tick = 0; tick < 180; tick++)
        {
            flatGround.Step(Tick);
            Step(javelineer, javelinTarget);
            threwJavelin |= javelineer.Shots.Any(shot => shot.Pointed);
        }
        Assert.True(threwJavelin);
    }
}
