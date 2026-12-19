using App2d.Animation;
using App2d.Cast.Skeletons;
using App2d.Core.Collision;
using App2d.Core.Collision.BroadPhase;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Simulation.Enemies;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using System.Numerics;

namespace App2d.Tests.Game.Simulation;

/// <summary>The campaign's first level, played without drawing it.</summary>
public sealed class EmberCrossingTests
{
    private static World LoadWorld(SavedProgress? progress = null) => new(LevelFiles.CreateSetup(LevelFiles.Load("ember-crossing"), progress));

    private static Enemy FindCentaur(World world) => Assert.Single(world.Level.Enemies.All, enemy => enemy.Type == Roster.Centaur);

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void CentaurSpearCanHitAGroundedPlayerOnEitherSide(int side)
    {
        using var world = LoadWorld();
        var centaur = FindCentaur(world);
        world.Player.Reset(new(centaur.Position.X + side * 62f, 34f));
        var sawJab = false;
        for (var tick = 0; tick < 104; tick++)
        {
            world.Step(default);
            sawJab |= centaur.IsAttacking && centaur.ActionName == CharacterAnimator.Attack;
        }

        Assert.True(sawJab);
        Assert.Equal(world.Player.Health.Maximum - 4, world.Player.Health.Current);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void CentaurArcherDrawsThenHitsAGroundedPlayerOnEitherSide(int side)
    {
        using var world = LoadWorld();
        var archer = Assert.Single(world.Level.GoalGuardians, enemy => enemy.Type == Roster.CentaurArcher);
        world.Player.Reset(new(archer.Position.X + 140 * side, 34));
        var fired = false;
        for (var tick = 0; tick < 215 && world.Player.Health.Current == world.Player.Health.Maximum; tick++)
        {
            world.Step(default);
            fired |= archer.Shots.Any(arrow => arrow.Pointed && Math.Sign(arrow.Velocity.X) == side);
        }
        Assert.True(fired);
        Assert.Equal(world.Player.Health.Maximum - 3, world.Player.Health.Current);
    }

    [Fact]
    public void CentaurTelegraphsThenGallopsWithAnIndependentSpearAttack()
    {
        using var world = LoadWorld();
        var centaur = FindCentaur(world);
        var start = centaur.Position;
        world.Player.Reset(new(start.X - 208f, 34f));
        var allCues = new List<string>();
        var mountedSpear = Centaur.Graft.Guest[PersonSkeleton.RightGrip];
        var frontHoof = Centaur.Graft.Host[QuadrupedSkeleton.NearFrontFoot];
        var lowestHoof = float.PositiveInfinity;
        var highestHoof = float.NegativeInfinity;
        var sawSpearDuringGallop = false;
        var damageEvents = 0;
        for (var tick = 0; tick < 108; tick++)
        {
            if (tick == 15)
            {
                Assert.True(centaur.TakeDamage(2, new(800f, 0f)));
                Assert.Equal(centaur.Health.Maximum - 2, centaur.Health.Current);
            }

            world.Step(default);
            damageEvents += world.Events.Count(item => item is PlayerDamaged);
            allCues.AddRange(world.Events.OfType<EnemyCue>().Where(cue => cue.EnemyId == centaur.Id).Select(cue => cue.Cue));
            if (centaur.ActionName == CharacterAnimator.Charge && centaur.Body.LinearVelocity.X < -240f)
            {
                var pose = centaur.Pose;
                var footY = pose.World[(int)frontHoof].Translation.Y;
                lowestHoof = MathF.Min(lowestHoof, footY);
                highestHoof = MathF.Max(highestHoof, footY);
                // The spear is aimed down: its mount is spun within the plane by more than .7 radians.
                var aim = Vector3.Transform(Vector3.UnitX, pose.MountRotations[(int)mountedSpear]);
                sawSpearDuringGallop |= centaur.Colliders.Find("spear-tip")!.Enabled && MathF.Atan2(aim.Y, aim.X) < -.7f;
            }

            if (tick < (int)MathF.Round(0.5f / World.TickSeconds))
            {
                Assert.Equal(start.X, centaur.Position.X);
                Assert.Equal(world.Player.Health.Maximum, world.Player.Health.Current);
            }
        }

        Assert.True(highestHoof - lowestHoof > .06f);
        Assert.True(sawSpearDuringGallop);
        Assert.Contains("charge-scrape", allCues);
        Assert.True(allCues.IndexOf("charge-scrape") < allCues.IndexOf("charge-rush"));
        Assert.True(allCues.IndexOf("charge-rush") < allCues.IndexOf("charge-stop"));
        Assert.Equal(1, damageEvents);
        Assert.Equal(world.Player.Health.Maximum - 6, world.Player.Health.Current);
    }

    [Fact]
    public void StonewatchFerryCarriesAStationaryRiderAcrossTheGap()
    {
        using var world = LoadWorld();
        var ferry = Assert.Single(world.Level.Objects);
        var start = ferry.Position;
        world.Player.Reset(start + new Vector2f(-210f, 50f));
        for (var tick = 0; tick < 77; tick++)
        {
            world.Step(default);
        }

        var boarding = ferry.Position.X;
        Assert.InRange(boarding, 4096f, 4300f);
        world.Player.Reset(new(boarding, ferry.Body!.WorldBounds.Top + world.Setup.Traversal.PlayerColliderSize.Y * .5f + 2f));
        for (var tick = 0; tick < 55; tick++)
        {
            world.Step(default);
        }

        Assert.True(world.Player.IsGrounded);
        Assert.True(world.Player.Position.X > boarding + 65f);
        Assert.InRange(world.Player.Position.X - ferry.Position.X, -16f, 16f);
    }

    [Fact]
    public void SignalRequiresDefeatingTheCentaurAndTouchingTheFlag()
    {
        using var world = LoadWorld();
        var flag = world.Level.GoalThing!.Position;
        var centaur = FindCentaur(world);
        var atFlag = flag + new Vector2f(0f, world.Setup.Traversal.PlayerColliderSize.Y * .5f + 2f);

        world.Player.Reset(atFlag);
        world.Step(default);
        Assert.False(world.Level.IsGoalUnlocked);
        Assert.Equal(2, world.Level.GoalGuardians.Count);
        Assert.False(world.ReachedGoal);

        Assert.True(centaur.TakeDamage(centaur.Health.Maximum, Vector2f.Zero));
        world.Step(default);
        Assert.False(world.Level.IsGoalUnlocked);
        Assert.False(world.ReachedGoal);
        var archer = Assert.Single(world.Level.GoalGuardians, enemy => enemy.Type == Roster.CentaurArcher);
        Assert.True(archer.TakeDamage(archer.Health.Maximum, Vector2f.Zero));
        world.Player.Reset(atFlag + new Vector2f(0f, 250f));
        world.Step(default);
        Assert.True(world.Level.IsGoalUnlocked);
        Assert.False(world.ReachedGoal);

        world.Player.Reset(atFlag);
        world.Step(default);
        Assert.True(world.ReachedGoal);
        Assert.Single(world.Events.OfType<GoalReached>());
        world.Step(default);
        Assert.Empty(world.Events.OfType<GoalReached>());
    }

    [Fact]
    public void FirstLanternRestoresThePlayerAfterAFallAndOnReload()
    {
        using var world = LoadWorld();
        var checkpoints = new List<CheckpointActivated>();
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(default(PlayerCommand) with { MoveX = 1f });
            checkpoints.AddRange(world.Events.OfType<CheckpointActivated>());
        }

        var first = Assert.Single(checkpoints);
        var checkpoint = world.Level.FindSavePoint(first.CheckpointId)!;
        Assert.Equal("Trailhead lantern", checkpoint.Name);
        using var levelData = LevelFiles.Load("ember-crossing");
        Assert.Equal("Fernbank", Zone.FindAt(levelData.Zones.AsSpan(), checkpoint.Position)?.Name);

        world.Player.Reset(new(34.5f * world.Setup.Traversal.TileSize, -40f));
        var respawns = new List<PlayerRespawned>();
        for (var tick = 0; tick < 180; tick++)
        {
            world.Step(default);
            respawns.AddRange(world.Events.OfType<PlayerRespawned>());
        }

        Assert.Equal(checkpoint.Position, Assert.Single(respawns).Position);

        using var continued = LoadWorld(new(first.CheckpointId, first.HitPoints));
        Assert.Equal(first.CheckpointId, continued.Respawn.CheckpointId);
        Assert.Equal(checkpoint.Position, continued.Player.Position);
        Assert.True(Assert.Single(continued.Level.SavePoints, point => point.Spec.ThingId == first.CheckpointId).IsActive);
    }

    [Fact]
    public void TheLevelPlaysOutTheSameWhicheverBroadPhasesHoldItsColliders()
    {
        static List<(Vector2f, int)> Play(Action<CollisionSystem2D> configure)
        {
            using var world = LoadWorld();
            configure(world.Physics.CollisionSystem);
            world.Player.Reset(new(FindCentaur(world).Position.X - 150f, 34f));
            var trace = new List<(Vector2f, int)>();
            for (var tick = 0; tick < 600; tick++)
            {
                world.Step(new PlayerCommand(1f, 0f, tick / 45 % 2 == 0, false, false, tick / 30 % 3 == 0));
                trace.Add((world.Player.Position, world.Player.Health.Current));
                trace.AddRange(world.Level.Enemies.All.Select(enemy => (enemy.Position, enemy.Health.Current)));
            }

            Assert.Contains(world.Level.Enemies.All, enemy => enemy.Health.Current < enemy.Health.Maximum);
            return trace;
        }

        var expected = Play(_ => { });

        Assert.Equal(expected, Play(collision => collision.DynamicBroadPhase = new SweepAndPruneBroadPhase2D<Collider2D>()));
        Assert.Equal(expected, Play(collision =>
        {
            collision.StaticBroadPhase = new SweepAndPruneBroadPhase2D<Collider2D>();
            collision.DynamicBroadPhase = new BruteForceBroadPhase2D<Collider2D>();
        }));
    }
}
