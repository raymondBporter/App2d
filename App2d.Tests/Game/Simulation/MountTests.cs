using App2d.Core.Library.Actors.Quadrupeds;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class MountTests
{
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
}
