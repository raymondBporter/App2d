using App2d.Animation;
using App2d.Core.Characters;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;
using App2d.Tests.Game.Simulation;
using App2d.Views.Hero;

namespace App2d.Tests.Game.Views;

public sealed class HeroPresentationTests
{
    [Fact]
    public void FallingFaceChangesOnlyOnTheReusableDisplayPose()
    {
        var director = new HeroDirector(new(Roster.Hero));
        using var view = new HeroView(new Scene2D(), director);
        var falling = new PlayerState
        {
            Facing = -1,
            HitPoints = 10,
            MaximumHitPoints = 10,
            LinearVelocity = new(0, -120)
        };
        director.Step(falling, new(4, 10), .1f);
        view.ApplyState(falling);
        var display = Assert.IsType<CharacterPose>(view.Pose);
        Assert.Equal("focused", display.AttachmentState(PersonFace.Slot));

        director.Step(falling, new(4, 2), .6f);
        view.ApplyState(falling);
        Assert.Same(display, view.Pose);
        Assert.Equal("panic", display.AttachmentState(PersonFace.Slot));
        var live = director.GameplayPose;
        Assert.Equal("focused", live.AttachmentState(PersonFace.Slot));
        Assert.Equal(live.Transform, display.Transform);
        Assert.Equal(live.MountFrame(PersonSkeleton.HeadArt), display.MountFrame(PersonSkeleton.HeadArt));
        Assert.Equal(live.Clock, display.Clock);
    }

    [Fact]
    public void OnlyTheViewThatSawTheImpactDelaysItsSword()
    {
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(), []));
        var arsenal = world.Arsenal;
        var director = arsenal.Director;
        using var delayed = new HeroView(new Scene2D(), director);
        using var live = new HeroView(new Scene2D(), director);
        arsenal.UseWeapon(WeaponHand.Left, 1);
        arsenal.UpdateAfterPhysics(.06f, 1);
        var state = world.Player.CaptureState();
        live.ApplyState(state);
        delayed.ApplyState(state);
        delayed.Presentation.PresentContact(new(new(999), Faction.Enemy, default, false)
        {
            Contact = new(world.Player.Id, default, new(1, 0), ImpactKind.Sword)
        }, world.Player.Id);

        arsenal.UpdateAfterPhysics(.03f, 1);
        state = world.Player.CaptureState();
        var hand = director.GameplayPose.MountFrame(PersonSkeleton.LeftWeaponHand);
        delayed.ApplyState(state);
        live.ApplyState(state);
        Assert.True(delayed.Presentation.Frame.PropSeconds < live.Presentation.Frame.PropSeconds);
        Assert.Equal(director.Animator.Frame, live.Presentation.Frame);
        Assert.Equal(hand, live.Pose!.MountFrame(PersonSkeleton.LeftWeaponHand));

        var time = director.Animator.ActionTime;
        delayed.Advance(.04f, paused: true);
        Assert.Equal(time, director.Animator.ActionTime);
        Assert.Equal(hand, director.GameplayPose.MountFrame(PersonSkeleton.LeftWeaponHand));
        Assert.Equal(hand, live.Pose.MountFrame(PersonSkeleton.LeftWeaponHand));
    }
}
