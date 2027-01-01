using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Mounts;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class MountTests
{
    private const float Tile = 32f;
    private const int RampStart = 6;

    [Theory]
    [InlineData(.15f, 3, 4)]
    [InlineData(1f, 6, 8)]
    public void HorseHoofLiftsStayAtARideableCadence(float input, int minimum, int maximum)
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(TestLevels.Body(), map,
        [
            new(1, ThingKind.PlayerSpawn, "Rider", true, new(0, 28)),
            new(2, ThingKind.Mount, "Horse", true, new(0, 26)) { Mount = Roster.Horse },
        ]));
        for (var i = 0; i < 8; i++) world.Step(default);
        world.Step(new PlayerCommand { MountHeld = true });
        var horse = world.Player.Mount!;
        float HoofHeight() => horse.Pose.World[(int)QuadrupedSkeleton.NearFrontFoot].Translation.Y;
        var threshold = HoofHeight() + .06f;
        var ride = new PlayerCommand { MoveX = input };
        for (var i = 0; i < 30; i++) world.Step(ride);

        var raised = HoofHeight() > threshold;
        var lifts = 0;
        for (var i = 0; i < 120; i++)
        {
            world.Step(ride);
            var nowRaised = HoofHeight() > threshold;
            if (nowRaised && !raised) lifts++;
            raised = nowRaised;
        }
        Assert.InRange(lifts, minimum, maximum);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void HorseStaysParkedWhenDismountedOnASlope(int slopeWidth)
    {
        using var world = SlopeCourse(slopeWidth, steps: 3);
        var horse = MountHorse(world);

        // Ride well onto the middle of the multi-tile slope.
        var midSlopeX = (RampStart + slopeWidth * 1.5f) * Tile;
        for (var tick = 0; tick < 240 && world.Player.Position.X < midSlopeX; tick++)
        {
            world.Step(new PlayerCommand { MoveX = 0.6f });
        }
        Assert.True(world.Player.Position.X >= midSlopeX - 4f, "Should reach the slope.");

        // Come to a stop and dismount.
        for (var tick = 0; tick < 30; tick++) world.Step(default);
        world.Step(new PlayerCommand { MountHeld = true });
        Assert.Null(world.Player.Mount);
        Assert.Null(horse.Rider);

        var parkedAt = horse.Body.Position;
        var expectedPitch = MathF.Atan2(1f, slopeWidth);
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(default);
        }

        Assert.InRange(MathF.Abs(horse.Body.Position.X - parkedAt.X), 0f, 0.25f);
        Assert.InRange(MathF.Abs(horse.Body.Position.Y - parkedAt.Y), 0f, 0.5f);
        Assert.InRange(horse.Pitch, expectedPitch - 0.1f, expectedPitch + 0.1f);
        AssertAllHoovesContactSlope(horse, slopeWidth);
    }

    [Fact]
    public void HorseDroppedInMidairAboveASlopeLandsAndStaysParkedWithoutSliding()
    {
        const int slopeWidth = 2;
        var map = SlopeMap(slopeWidth, steps: 3);
        var dropX = (RampStart + slopeWidth * 1.5f) * Tile;
        var surfaceY = SlopeSurfaceY(dropX, slopeWidth);
        using var world = new World(new(LevelFiles.HeroTraversal(), map,
        [
            new(1, ThingKind.PlayerSpawn, "Rider", true, new((RampStart - 2) * Tile, 2 * Tile + 36)),
            new(2, ThingKind.Mount, "Horse", true, new(dropX, surfaceY + 120f)) { Mount = Roster.Horse },
        ]));

        var horse = Assert.Single(world.Level.Mounts);
        for (var tick = 0; tick < 180; tick++) world.Step(default);

        var landed = horse.Body.Position;
        Assert.InRange(MathF.Abs(landed.X - dropX), 0f, 0.5f);
        Assert.InRange(MathF.Abs(horse.Feet.Y - surfaceY), 0f, 2f);

        for (var tick = 0; tick < 120; tick++) world.Step(default);
        Assert.InRange(MathF.Abs(horse.Body.Position.X - landed.X), 0f, 0.25f);
        Assert.InRange(MathF.Abs(horse.Body.Position.Y - landed.Y), 0f, 0.25f);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void HorsePitchesToTheSlopeAndKeepsHoovesOnTheGround(int slopeWidth)
    {
        using var world = SlopeCourse(slopeWidth, steps: 4);
        var horse = MountHorse(world);
        var expectedPitch = MathF.Atan2(1f, slopeWidth);

        // Ride onto the middle of the slope and stop to check standing hoof contact.
        var midSlopeX = (RampStart + slopeWidth * 2f) * Tile;
        for (var tick = 0; tick < 260 && world.Player.Position.X < midSlopeX; tick++)
        {
            world.Step(new PlayerCommand { MoveX = 0.5f });
        }
        for (var tick = 0; tick < 35; tick++) world.Step(default);

        Assert.InRange(horse.Pitch, expectedPitch - 0.08f, expectedPitch + 0.08f);
        AssertAllHoovesContactSlope(horse, slopeWidth);

        // Walk further uphill (including across the crest onto the flat top) and verify no hoof sinks or detaches.
        for (var tick = 0; tick < 55; tick++)
        {
            world.Step(new PlayerCommand { MoveX = 0.35f });
            foreach (var foot in HoofJoints)
            {
                var sole = HoofSoleWorld(horse, foot);
                var groundY = SlopeSurfaceY(sole.X, slopeWidth, steps: 4);
                var clearance = sole.Y - groundY;
                Assert.InRange(clearance, -2.5f, 18f);
            }
        }
    }

    [Fact]
    public void HorsePostureAndWalkDifferBetweenUphillFlatAndDownhill()
    {
        const int slopeWidth = 2;
        using var world = SlopeCourse(slopeWidth, steps: 4);
        var horse = MountHorse(world);

        // Flat ground baseline.
        for (var tick = 0; tick < 20; tick++) world.Step(default);
        var flatHeadRotation = horse.Pose.Local[(int)QuadrupedSkeleton.Head].Rotation;
        var flatBodyX = horse.Pose.Local[(int)QuadrupedSkeleton.Body].Translation.X;

        // Ride uphill near the top of the slope so there is plenty of ramp to walk back down.
        var upperSlopeX = (RampStart + slopeWidth * 3.1f) * Tile;
        var peakUphillLift = 0f;
        for (var tick = 0; tick < 260 && world.Player.Position.X < upperSlopeX; tick++)
        {
            world.Step(new PlayerCommand { MoveX = 0.35f });
            if (world.Player.Position.X > (RampStart + slopeWidth) * Tile)
            {
                peakUphillLift = MathF.Max(peakUphillLift,
                    horse.Pose.World[(int)QuadrupedSkeleton.NearFrontFoot].Translation.Y);
            }
        }
        for (var tick = 0; tick < 30; tick++) world.Step(default);
        var uphillHeadRotation = horse.Pose.Local[(int)QuadrupedSkeleton.Head].Rotation;
        var uphillBodyX = horse.Pose.Local[(int)QuadrupedSkeleton.Body].Translation.X;

        // Turn around and walk downhill while staying on the middle of the slope.
        var peakDownhillLift = 0f;
        for (var tick = 0; tick < 40; tick++)
        {
            world.Step(new PlayerCommand { MoveX = -0.35f });
            if (tick >= 15)
            {
                peakDownhillLift = MathF.Max(peakDownhillLift,
                    horse.Pose.World[(int)QuadrupedSkeleton.NearFrontFoot].Translation.Y);
            }
        }
        for (var tick = 0; tick < 30; tick++) world.Step(default);
        var downhillHeadRotation = horse.Pose.Local[(int)QuadrupedSkeleton.Head].Rotation;
        var downhillBodyX = horse.Pose.Local[(int)QuadrupedSkeleton.Body].Translation.X;

        // Uphill: head counter-rotates downward, body shifts forward.
        Assert.True(uphillHeadRotation < flatHeadRotation - 0.15f,
            $"Expected uphill head ({uphillHeadRotation:F3}) lower than flat ({flatHeadRotation:F3}).");
        Assert.True(uphillBodyX > flatBodyX + 0.01f,
            $"Expected uphill body X ({uphillBodyX:F3}) forward of flat ({flatBodyX:F3}).");

        // Downhill: head counter-rotates upward, body sits back on haunches.
        Assert.True(downhillHeadRotation > flatHeadRotation + 0.15f,
            $"Expected downhill head ({downhillHeadRotation:F3}) higher than flat ({flatHeadRotation:F3}).");
        Assert.True(downhillBodyX < flatBodyX - 0.01f,
            $"Expected downhill body X ({downhillBodyX:F3}) behind flat ({flatBodyX:F3}).");

        // Uphill front knee lifts higher during climbing swing than cautious downhill braking steps.
        Assert.True(peakUphillLift > peakDownhillLift + 0.04f,
            $"Expected uphill front hoof lift ({peakUphillLift:F3}) greater than downhill ({peakDownhillLift:F3}).");
    }

    [Fact]
    public void PlayerCanRemountHorseParkedOnASlope()
    {
        const int slopeWidth = 2;
        using var world = SlopeCourse(slopeWidth, steps: 3);
        var horse = MountHorse(world);

        var midSlopeX = (RampStart + slopeWidth * 1.5f) * Tile;
        for (var tick = 0; tick < 240 && world.Player.Position.X < midSlopeX; tick++)
        {
            world.Step(new PlayerCommand { MoveX = 0.5f });
        }
        for (var tick = 0; tick < 20; tick++) world.Step(default);

        // Dismount, wait to land, step slightly downhill, then remount.
        world.Step(new PlayerCommand { MountHeld = true });
        for (var tick = 0; tick < 60; tick++) world.Step(default);
        for (var tick = 0; tick < 8; tick++) world.Step(new PlayerCommand { MoveX = -0.5f });
        for (var tick = 0; tick < 15; tick++) world.Step(default);
        Assert.True(world.Player.IsGrounded);

        world.Step(new PlayerCommand { MountHeld = true });
        Assert.Same(horse, world.Player.Mount);
        for (var tick = 0; tick < 20; tick++) world.Step(default);
        Assert.True(world.Player.IsGrounded);
        Assert.InRange(MathF.Abs(horse.Feet.Y - SlopeSurfaceY(horse.Feet.X, slopeWidth)), 0f, 12f);
    }

    private static readonly App2d.Core.Kinematics.JointId[] HoofJoints =
    [
        QuadrupedSkeleton.FarHindFoot,
        QuadrupedSkeleton.NearHindFoot,
        QuadrupedSkeleton.FarFrontFoot,
        QuadrupedSkeleton.NearFrontFoot,
    ];

    private static Vector2f HoofSoleWorld(Mount horse, App2d.Core.Kinematics.JointId foot)
    {
        var joint = horse.Pose.World[(int)foot].Translation;
        var restY = horse.Character.Skeleton.RestWorld[(int)foot].Translation.Y;
        return horse.Pose.Place(new Vector2f(joint.X, joint.Y - restY)) * horse.Scale;
    }

    private static void AssertAllHoovesContactSlope(Mount horse, int slopeWidth)
    {
        foreach (var foot in HoofJoints)
        {
            var sole = HoofSoleWorld(horse, foot);
            var groundY = SlopeSurfaceY(sole.X, slopeWidth);
            Assert.InRange(sole.Y - groundY, -2.5f, 2.5f);
        }
    }

    private static float SlopeSurfaceY(float worldX, int slopeWidth, int steps = 10)
    {
        var offset = Math.Max(0f, worldX - RampStart * Tile);
        return 2 * Tile + Math.Min(offset / slopeWidth, steps * Tile);
    }

    private static Mount MountHorse(World world)
    {
        for (var i = 0; i < 10; i++) world.Step(default);
        world.Step(new PlayerCommand { MountHeld = true });
        Assert.NotNull(world.Player.Mount);
        return world.Player.Mount!;
    }

    private static EditableTileMap2D SlopeMap(int slopeWidth, int steps)
    {
        var width = RampStart + slopeWidth * steps + 12;
        var map = new EditableTileMap2D(width, 20, Tile, 8);
        map.Fill((column, row) =>
        {
            if (row < 2) return TileKind2D.Solid;
            if (column < RampStart) return TileKind2D.Empty;
            var slopeColumn = column - RampStart;
            var step = slopeColumn / slopeWidth;
            if (step < steps)
            {
                var slopeRow = 2 + step;
                if (row < slopeRow) return TileKind2D.Solid;
                if (row == slopeRow) return TileKind2D.SlopeUp;
                return TileKind2D.Empty;
            }
            return row < 2 + steps ? TileKind2D.Solid : TileKind2D.Empty;
        });
        return map;
    }

    private static World SlopeCourse(int slopeWidth, int steps)
    {
        var map = SlopeMap(slopeWidth, steps);
        var traversal = LevelFiles.HeroTraversal();
        var startX = 3f * Tile;
        var floorY = 2f * Tile;
        return new World(new(traversal, map,
        [
            new(1, ThingKind.PlayerSpawn, "Rider", true, new(startX, floorY + traversal.PlayerColliderSize.Y / 2f)),
            new(2, ThingKind.Mount, "Horse", true, new(startX, floorY + 26f)) { Mount = Roster.Horse },
        ]));
    }
}
