using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Library.Actors.Dragons;
using App2d.Core.Tiles;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class DragonTests
{
    private static World Arena(EnemyType type, float distance, float height, int seed)
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            new(seed, ThingKind.Enemy, null, true, new(distance, height)) { Enemy = type },
        ]) { PlayerMaximumHealth = Roster.HeroHealth });
    }

    [Theory]
    [InlineData("fire-dragon", "dragon-fire")]
    [InlineData("ice-dragon", "dragon-ice")]
    [InlineData("bone-dragon", "dragon-bone")]
    public void EachDragonShootsItsOwnBreathProjectileAndDamagesThePlayer(string enemyKey, string expectedProjectile)
    {
        var type = Roster.Enemies.Single(e => e.Key == enemyKey);
        // Force pure breath so the test deterministically checks the breath shot and damage.
        var breathOnly = type with { Control = type.Control with { Flight = type.Control.Flight! with { SwoopChance = 0 } } };
        using var world = Arena(breathOnly, distance: 260, height: 150, seed: 7);
        var dragon = Assert.Single(world.Level.Enemies.All);

        var sawShot = false;
        for (var tick = 0; tick < 300 && world.Player.Health.Current == Roster.HeroHealth; tick++)
        {
            world.Step(default);
            if (!sawShot && dragon.Shots.Count > 0)
            {
                var shot = dragon.Shots[0];
                Assert.Equal(expectedProjectile, shot.ProjectileId.Name);
                Assert.True(shot.Pointed);
                Assert.True(shot.Velocity.Y < 0, "Hovering dragon should aim breath downward toward the player.");
                sawShot = true;
            }
        }

        Assert.True(sawShot, $"Expected {enemyKey} to fire {expectedProjectile}.");
        Assert.Equal(Roster.HeroHealth - 3, world.Player.Health.Current);
    }

    [Fact]
    public void DragonSwoopsDownAndStrikesWithJawsOrClawsThenClimbsBackUp()
    {
        var swoopOnly = Roster.FireDragon with
        {
            Control = Roster.FireDragon.Control with { Flight = Roster.FireDragon.Control.Flight! with { SwoopChance = 1f } }
        };
        using var world = Arena(swoopOnly, distance: 220, height: 150, seed: 11);
        var dragon = Assert.Single(world.Level.Enemies.All);

        var startedSwoop = false;
        var lowestY = dragon.Position.Y;
        var climbedBack = false;
        for (var tick = 0; tick < 420; tick++)
        {
            world.Step(default);
            if (dragon.ActionName == CharacterAnimator.CloseAttack) startedSwoop = true;
            if (startedSwoop)
            {
                lowestY = MathF.Min(lowestY, dragon.Position.Y);
                if (lowestY < 90 && dragon.Position.Y > 125) climbedBack = true;
            }
        }

        Assert.True(startedSwoop, "Expected dragon to start its swoop action.");
        Assert.True(lowestY < 90, $"Expected dragon to swoop low toward the player, lowest Y was {lowestY}.");
        Assert.True(world.Player.Health.Current < Roster.HeroHealth, "Expected swoop to damage the standing player.");
        Assert.True(climbedBack, "Expected dragon to climb back up after swooping.");
    }

    [Fact]
    public void DragonMostlyBreathesAndOccasionallySwoopsAcrossSeeds()
    {
        var breaths = 0;
        var swoops = 0;
        for (var seed = 1; seed <= 30; seed++)
        {
            using var world = Arena(Roster.FireDragon, distance: 220, height: 150, seed: seed);
            var dragon = Assert.Single(world.Level.Enemies.All);
            for (var tick = 0; tick < 240; tick++)
            {
                world.Step(default);
                if (dragon.ActionName == CharacterAnimator.Attack) { breaths++; break; }
                if (dragon.ActionName == CharacterAnimator.CloseAttack) { swoops++; break; }
            }
        }

        Assert.True(breaths > swoops, $"Expected mostly breath attacks, got {breaths} breaths vs {swoops} swoops.");
        Assert.True(swoops > 0, "Expected at least some swoops across 30 seeds.");
    }

    [Fact]
    public void DoubleFoldedWingsArticulateBothElbowAndWrist()
    {
        var rig = DragonSkeleton.Skeleton;
        Assert.Equal(DragonSkeleton.NearWingShoulder, rig.Joints[(int)DragonSkeleton.NearWingElbow].Parent);
        Assert.Equal(DragonSkeleton.NearWingElbow, rig.Joints[(int)DragonSkeleton.NearWingWrist].Parent);
        Assert.Equal(DragonSkeleton.NearWingWrist, rig.Joints[(int)DragonSkeleton.NearWingTip].Parent);
        Assert.Equal(DragonSkeleton.FarWingShoulder, rig.Joints[(int)DragonSkeleton.FarWingElbow].Parent);
        Assert.Equal(DragonSkeleton.FarWingElbow, rig.Joints[(int)DragonSkeleton.FarWingWrist].Parent);
        Assert.Equal(DragonSkeleton.FarWingWrist, rig.Joints[(int)DragonSkeleton.FarWingTip].Parent);

        var up = CharacterPose.Sample(rig, DragonClips.Hover, 0.32f);
        var down = CharacterPose.Sample(rig, DragonClips.Hover, 0.72f);
        Assert.True(MathF.Abs(up.Local[(int)DragonSkeleton.NearWingElbow].Rotation - down.Local[(int)DragonSkeleton.NearWingElbow].Rotation) > 0.5f);
        Assert.True(MathF.Abs(up.Local[(int)DragonSkeleton.NearWingWrist].Rotation - down.Local[(int)DragonSkeleton.NearWingWrist].Rotation) > 0.5f);
    }

    [Fact]
    public void DrakeHasNoBreathWeaponAndSwoopsToStrike()
    {
        var drakeType = Roster.Drake;
        Assert.True(drakeType.Health < Roster.FireDragon.Health);
        Assert.Null(drakeType.Character.Action(CharacterAnimator.Attack)!.Projectile);
        Assert.Null(drakeType.Character.Action(CharacterAnimator.CloseAttack));

        using var world = Arena(drakeType, distance: 200, height: 145, seed: 5);
        var drake = Assert.Single(world.Level.Enemies.All);

        var lowestY = drake.Position.Y;
        var climbedBack = false;
        for (var tick = 0; tick < 420; tick++)
        {
            world.Step(default);
            Assert.Empty(drake.Shots);
            lowestY = MathF.Min(lowestY, drake.Position.Y);
            if (lowestY < 90 && drake.Position.Y > 120) climbedBack = true;
        }

        Assert.True(lowestY < 90, $"Expected drake to swoop low, lowest Y was {lowestY}.");
        Assert.True(world.Player.Health.Current < Roster.HeroHealth, "Expected drake swoop to hit the player.");
        Assert.True(climbedBack, "Expected drake to climb back up after swooping.");
    }

    [Fact]
    public void WorldOnePlacesFireIceAndBoneDragonsNearTheStart()
    {
        var path = Path.Combine(LevelFiles.Root, "world-1", "level.db");
        using var db = LevelDatabase.OpenRead(path);
        var placed = db.LoadPositionThings();
        foreach (var key in new[] { "fire-dragon", "ice-dragon", "bone-dragon", "drake" })
        {
            var dragon = Assert.Single(placed, thing => thing.TypeKey == key && !thing.Generated);
            Assert.True(dragon.Enabled);
            Assert.InRange(dragon.X, 800f, 3000f);
        }
    }
}
