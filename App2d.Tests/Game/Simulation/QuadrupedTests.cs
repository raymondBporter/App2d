using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Library.Actors.Hybrids;
using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Tiles;
using App2d.Simulation.Level;

namespace App2d.Tests.Game.Simulation;

public sealed class QuadrupedTests
{
    [Fact]
    public void OnlyMinotaursWearTheNoseRing()
    {
        Assert.DoesNotContain(Roster.Bull.Character.Body, piece => piece.Name == "nose-ring");
        var minotaurs = Roster.Enemies.Where(type => type.Character.Skeleton == Minotaur.Skeleton).ToArray();
        Assert.NotEmpty(minotaurs);
        Assert.All(minotaurs, type =>
        {
            var ring = Assert.Single(type.Character.Body, piece => piece.Name == "nose-ring");
            Assert.Equal(Minotaur.BullHeadMount, ring.Mount);
        });
    }

    [Theory]
    [InlineData(-42)]
    [InlineData(42)]
    [InlineData(-160)]
    [InlineData(160)]
    public void WolfBitesOnceWithItsMovingJaw(int offset)
    {
        foreach (var type in new[] { Roster.Wolf, Roster.DireWolf, Roster.TimberWolf, Roster.WhiteWolf })
            CheckWolfBite(type, offset);
    }

    private static void CheckWolfBite(EnemyType type, int offset)
    {
        using var world = Arena(type, 20, offset);
        var wolf = Assert.Single(world.Level.Enemies.All);
        var jaw = wolf.Colliders.Find("jaw", Layers.AttackRole)!;
        var lunges = Math.Abs(offset) > 100;
        var opened = false;
        var struck = false;
        var jumped = false;
        Assert.False(jaw.Enabled);
        for (var tick = 0; tick < 65; tick++)
        {
            world.Step(default);
            opened |= wolf.Pose.Local[(int)QuadrupedSkeleton.Jaw].Rotation < -.55f;
            jumped |= wolf.Position.Y > 30;
            if (!jaw.Enabled) continue;
            Assert.Equal(lunges ? CharacterAnimator.Pounce : CharacterAnimator.Attack, wolf.ActionName);
            struck = true;
        }
        Assert.True(opened);
        Assert.True(struck);
        Assert.Equal(lunges, jumped);
        Assert.False(jaw.Enabled);
        Assert.Equal(world.Player.Health.Maximum - 2, world.Player.Health.Current);
    }

    private static float AlligatorHalfHeight =>
        WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(Roster.Alligator.Character.Movement).Size.Y) / 2;

    [Theory]
    [InlineData(-86)]
    [InlineData(-100)]
    public void StandingSwordReachesTheAlligatorsSnoutBeforeTheBite(int offset)
    {
        using var world = Arena(Roster.Alligator, AlligatorHalfHeight, offset);
        var gator = Assert.Single(world.Level.Enemies.All);
        world.Step(new() { LeftWeaponHeld = true });
        for (var tick = 0; tick < 20; tick++) world.Step(default);
        Assert.True(gator.Health.Current < gator.Health.Maximum);
        Assert.Equal(world.Player.Health.Maximum, world.Player.Health.Current);
    }

    [Theory]
    [InlineData(-86)]
    [InlineData(86)]
    [InlineData(150)]
    public void AlligatorOpensWideThenHitsOnceAsTheJawCloses(int offset)
    {
        using var world = Arena(Roster.Alligator, AlligatorHalfHeight, offset);
        var gator = Assert.Single(world.Level.Enemies.All);
        var jaw = gator.Colliders.Find("jaw", Layers.AttackRole)!;
        var opened = false;
        var struck = false;
        for (var tick = 0; tick < 180; tick++)
        {
            world.Step(default);
            if (jaw.Enabled)
            {
                Assert.True(opened);
                struck = true;
            }
            else if (struck) break;
            else opened |= gator.Pose.Local[(int)QuadrupedSkeleton.Jaw].Rotation < -.65f;
        }
        Assert.True(struck);
        Assert.False(jaw.Enabled);
        Assert.Equal(world.Player.Health.Maximum - 2, world.Player.Health.Current);
    }

    [Fact]
    public void WorldOnePlacesAlligatorsOnTheGroundInSwamps()
    {
        using var db = LevelDatabase.OpenRead(Path.Combine(LevelFiles.Root, "world-1", "level.db"));
        var map = db.Load();
        var gators = db.LoadPositionThings().Where(p => p.TypeKey == Roster.Alligator.Key && p.Enabled).ToArray();
        Assert.True(gators.Length >= 3);
        foreach (var gator in gators)
        {
            var row = (int)((gator.Y - AlligatorHalfHeight) / map.TileSize);
            var col = (int)(gator.X / map.TileSize);
            Assert.Equal(row * map.TileSize, gator.Y - AlligatorHalfHeight);
            Assert.Equal("area-swamp", map.TilesetIds[map.GetTilesetIndex(col, row - 1)]);
            Assert.True(map.IsSolid(col, row - 1));
            Assert.False(map.IsSolid(col, row));
        }
    }

    [Fact]
    public void HoovesFoldBehindTheStifleAndPawsKeepTheHigherPivot()
    {
        foreach (var rig in new[] { QuadrupedSkeleton.Skeleton, QuadrupedSkeleton.Bull })
        {
            var pose = CharacterPose.Sample(rig, QuadrupedClips.Idle, 0);
            var knee = pose.World[(int)QuadrupedSkeleton.NearHindRoot].Translation;
            var hock = pose.World[(int)QuadrupedSkeleton.NearHindJoint].Translation;
            var hoof = pose.World[(int)QuadrupedSkeleton.NearHindFoot].Translation;
            Assert.True(hock.X < hoof.X && hoof.X < knee.X);
            Assert.True(knee.Y > hock.Y && hock.Y > hoof.Y);
            Assert.Equal(.093f * rig.TravelScale, hoof.Y, 3);
        }
        var hip = (int)QuadrupedSkeleton.NearHindRoot;
        Assert.True(QuadrupedSkeleton.Bear.Joints[hip].Rest.Translation.Y > QuadrupedSkeleton.Skeleton.Joints[hip].Rest.Translation.Y);
    }

    [Theory]
    [InlineData(-1, 42, 3)]
    [InlineData(1, 42, 3)]
    [InlineData(-1, 140, 4)]
    [InlineData(1, 140, 4)]
    public void BearSwipesUpCloseAndPouncesFromFurtherAway(int side, int distance, int damage)
    {
        foreach (var type in new[] { Roster.Bear, Roster.BlackBear, Roster.GrizzlyBear, Roster.PolarBear })
            CheckBearAttack(type, side, distance, damage);
    }

    private static void CheckBearAttack(EnemyType type, int side, int distance, int damage)
    {
        using var world = Arena(type, 30, side * distance);
        var bear = Assert.Single(world.Level.Enemies.All);
        var start = bear.Position;
        var leaps = distance > 100;
        var peak = 0f;
        var attacked = false;
        for (var tick = 0; tick < 78; tick++)
        {
            world.Step(default);
            peak = Math.Max(peak, bear.Position.Y - start.Y);
            attacked |= bear.ActionName == (leaps ? CharacterAnimator.Pounce : CharacterAnimator.Attack);
            Assert.NotEqual(CharacterAnimator.Charge, bear.ActionName);
        }
        Assert.True(attacked);
        Assert.Equal(leaps, peak > 15);
        Assert.Equal(leaps, (bear.Position.X - start.X) * side > 75);
        Assert.InRange(Math.Abs(bear.Position.Y - start.Y), 0, 1);
        Assert.Equal(world.Player.Health.Maximum - damage, world.Player.Health.Current);
    }

    [Fact]
    public void GiantToadShortensAHopToKeepBothFeetOnTheLedge()
    {
        using var world = Arena(Roster.GiantToad, 32, 360, gap: true);
        var toad = Assert.Single(world.Level.Enemies.All);
        for (var tick = 0; tick < 72; tick++) world.Step(default);
        Assert.InRange(toad.Position.X, 1304, 1316);
        Assert.True(toad.Body.WorldBounds.Max.X <= 43 * 32);
        Assert.InRange(toad.Position.Y, 31, 33);
        Assert.Equal(world.Player.Health.Maximum, world.Player.Health.Current);
    }

    [Fact]
    public void GiantToadWaitsWhenThereIsNoRoomToJump()
    {
        using var world = Arena(Roster.GiantToad, 32, 140, tunnel: true);
        var toad = Assert.Single(world.Level.Enemies.All);
        for (var tick = 0; tick < 100; tick++)
        {
            world.Step(default);
            Assert.Equal(CharacterAnimator.Idle, toad.ActionName);
            Assert.Equal(1200, toad.Position.X);
        }
    }

    [Theory]
    [InlineData(-48, 1)]
    [InlineData(160, 1)]
    [InlineData(-310, 2)]
    [InlineData(430, 3)]
    public void GiantToadClosesInByHoppingAndSlamsOnceOnDescent(int offset, int hops)
    {
        using var world = Arena(Roster.GiantToad, 32, offset);
        var toad = Assert.Single(world.Level.Enemies.All);
        var jumps = 0;
        var idleTicks = 0;
        var airborne = false;
        for (var tick = 0; tick < (hops - 1) * 84 + 65; tick++)
        {
            world.Step(default);
            Assert.NotEqual(CharacterAnimator.Walk, toad.ActionName);
            if (toad.ActionName == CharacterAnimator.Idle)
            {
                Assert.Equal(0, toad.Body.LinearVelocity.X);
                idleTicks++;
            }
            if (toad.Position.Y > 52 && !airborne)
            {
                airborne = true;
                jumps++;
            }
            if (toad.Position.Y <= 33) airborne = false;
            if (toad.Colliders.Find("trunk", Layers.AttackRole)!.Enabled)
                Assert.True(toad.Body.LinearVelocity.Y <= 1);
        }
        Assert.Equal(hops, jumps);
        Assert.True(idleTicks >= (hops - 1) * 20);
        Assert.InRange(toad.Position.Y, 31, 33);
        Assert.InRange((toad.Position.X - 1200) * Math.Sign(offset), Math.Abs(offset) - 40, Math.Abs(offset) - 28);
        Assert.Equal(world.Player.Health.Maximum - 2, world.Player.Health.Current);
    }

    [Fact]
    public void BearWalksUnderALowCeilingInsteadOfPouncing()
    {
        using var world = Arena(Roster.Bear, 30, 140, tunnel: true);
        var bear = Assert.Single(world.Level.Enemies.All);
        var start = bear.Position;
        for (var tick = 0; tick < 60; tick++)
        {
            world.Step(default);
            Assert.NotEqual(CharacterAnimator.Pounce, bear.ActionName);
        }
        Assert.True(bear.Position.X > start.X + 30);
    }

    [Fact]
    public void BullScrapesThenChargesWithItsHorns()
    {
        using var world = Arena(Roster.Bull, 26, 150);
        var bull = Assert.Single(world.Level.Enemies.All);
        var start = bull.Position;
        var attacked = false;
        for (var tick = 0; tick < 130; tick++)
        {
            world.Step(default);
            if (tick < 57) Assert.Equal(start.X, bull.Position.X);
            attacked |= bull.Colliders.Find("near-horn")!.Enabled && bull.Body.LinearVelocity.X > 150;
        }
        Assert.True(attacked);
        Assert.Equal(world.Player.Health.Maximum - 3, world.Player.Health.Current);
    }

    private static World Arena(EnemyType type, float height, int offset, bool tunnel = false, bool gap = false)
    {
        var map = new EditableTileMap2D(128, 48, 32, 32, new(0, -384));
        map.Fill((x, y) => (y < 12 && !(gap && x is >= 43 and <= 46)) || (tunnel && y == 14 && x < 40)
            ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(LevelFiles.HeroTraversal(), map,
        [
            new(1, ThingKind.PlayerSpawn, "Hero", true, new(1200 + offset, 34)),
            new(2, ThingKind.Enemy, type.Name, true, new(1200, height)) { Enemy = type },
        ]));
    }
}
