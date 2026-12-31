using App2d.Animation;
using App2d.Core.Collision;
using App2d.Core.Collision.BroadPhase;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Library.Actors.Hybrids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Tiles;
using App2d.Simulation.Enemies;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using System.Numerics;

namespace App2d.Tests.Game.Simulation;

/// <summary>Centaurs, a lantern and a pit on level ground, played without drawing them.</summary>
public sealed class CentaurTests
{
    private const float Tile = 32f;
    private const int PitColumn = 34;
    private static readonly LevelThing Spawn = new(1, ThingKind.PlayerSpawn, "Trailhead", true, new(208f, 34f));
    private static readonly LevelThing Lantern = new(2, ThingKind.SavePoint, "Trailhead lantern", true, new(368f, 34f));

    private static World CreateWorld(LevelThing[] things, SavedProgress? progress = null)
    {
        // The feet of everything on the ground are at height 0.
        var map = new EditableTileMap2D(224, 48, Tile, 32, new(0f, -12f * Tile));
        map.Fill((x, y) => y < 12 && x is < PitColumn - 1 or > PitColumn + 1 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(LevelFiles.HeroTraversal(), map, [Spawn, .. things]) { PlayerMaximumHealth = Roster.HeroHealth, SavedProgress = progress });
    }

    private static LevelThing Place(long id, EnemyType enemy, float x, float y = 47f) => new(id, ThingKind.Enemy, null, true, new(x, y)) { Enemy = enemy };

    private static Enemy Find(World world, EnemyType type) => Assert.Single(world.Level.Enemies.All, enemy => enemy.Type == type);

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void CentaurSpearCanHitAGroundedPlayerOnEitherSide(int side)
    {
        using var world = CreateWorld([Place(3, Roster.Centaur, 4000f)]);
        var centaur = Find(world, Roster.Centaur);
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
        using var world = CreateWorld([Place(3, Roster.CentaurArcher, 4000f)]);
        var archer = Find(world, Roster.CentaurArcher);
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
        using var world = CreateWorld([Place(3, Roster.Centaur, 4000f)]);
        var centaur = Find(world, Roster.Centaur);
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
    public void ALanternRestoresThePlayerAfterAFallAndOnReload()
    {
        using var world = CreateWorld([Lantern]);
        var checkpoints = new List<CheckpointActivated>();
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(default(PlayerCommand) with { MoveX = 1f });
            checkpoints.AddRange(world.Events.OfType<CheckpointActivated>());
        }

        var first = Assert.Single(checkpoints);
        var checkpoint = world.Level.FindSavePoint(first.CheckpointId)!;
        Assert.Equal(Lantern, checkpoint);

        world.Player.Reset(new((PitColumn + .5f) * Tile, -40f));
        var respawns = new List<PlayerRespawned>();
        for (var tick = 0; tick < 180; tick++)
        {
            world.Step(default);
            respawns.AddRange(world.Events.OfType<PlayerRespawned>());
        }

        Assert.Equal(checkpoint.Position, Assert.Single(respawns).Position);

        using var continued = CreateWorld([Lantern], new(first.CheckpointId, first.HitPoints));
        Assert.Equal(first.CheckpointId, continued.Respawn.CheckpointId);
        Assert.Equal(checkpoint.Position, continued.Player.Position);
        Assert.True(Assert.Single(continued.Level.SavePoints, point => point.Spec.ThingId == first.CheckpointId).IsActive);
    }

    [Fact]
    public void ALevelPlaysOutTheSameWhicheverBroadPhasesHoldItsColliders()
    {
        static List<(Vector2f, int)> Play(Action<CollisionSystem2D> configure)
        {
            using var world = CreateWorld([Place(3, Roster.Centaur, 4000f), Place(4, Roster.CentaurArcher, 4450f), Place(5, Roster.SpearGuard, 3700f), Place(6, Roster.Swordsman, 4250f)]);
            configure(world.Physics.CollisionSystem);
            world.Player.Reset(new(Find(world, Roster.Centaur).Position.X - 150f, 34f));
            var trace = new List<(Vector2f, int)>();
            for (var tick = 0; tick < 600; tick++)
            {
                // Back and forth among the enemies.
                world.Step(new PlayerCommand(tick / 75 % 2 == 0 ? 1f : -1f, 0f, tick / 45 % 2 == 0, false, false, tick / 30 % 3 == 0));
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
