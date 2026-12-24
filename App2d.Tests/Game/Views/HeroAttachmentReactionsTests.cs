using App2d.Animation;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Views;

public sealed class HeroAttachmentReactionsTests
{
    private static readonly PlayerState Standing = new() { HitPoints = 30, MaximumHitPoints = 30, IsGrounded = true };

    [Fact]
    public void TheClipCanHideTheFaceAndAProlongedFallCanOverrideItsStartingExpression()
    {
        var face = new HeroAttachmentReactions();
        face.Update(Standing, .1f, "");
        Assert.Equal("", face.State);
        var falling = Standing with { IsGrounded = false, LinearVelocity = new(0, -10) };
        face.Update(falling, .1f, "focused", falling: true);
        Assert.Equal("focused", face.State);
        face.Update(falling, .6f, "focused", falling: true);
        Assert.Equal("panic", face.State);
    }

    [Fact]
    public void DamageOverridesCelebrationAndDeathOverridesDamage()
    {
        var face = new HeroAttachmentReactions();
        face.Celebrate();
        face.Hit();
        face.Update(Standing, .02f);
        Assert.Equal("hurt", face.State);
        face.Update(Standing with
        {
            HitPoints = 0
        }, 0);
        Assert.Equal("knocked-out", face.State);
        face.Reset();
        face.Update(Standing, .1f);
        Assert.Equal("relaxed", face.State);
    }

    [Fact]
    public void SustainedDescentEscalatesButWallGripAndLandingEndPanic()
    {
        var face = new HeroAttachmentReactions();
        var falling = Standing with
        {
            IsGrounded = false,
            LinearVelocity = new Vector2f(0, -100)
        };
        face.Update(falling, .3f);
        Assert.Equal("surprised", face.State);
        face.Update(falling, .4f);
        Assert.Equal("panic", face.State);
        face.Update(falling with
        {
            IsWallGripping = true
        }, .01f);
        Assert.Equal("strained", face.State);
        face.Update(falling, .1f);
        Assert.NotEqual("panic", face.State);
        face.Land();
        face.Update(Standing, .01f);
        Assert.Equal("strained", face.State);
        face.Update(Standing, .4f);
        Assert.Equal("relaxed", face.State);
    }

    [Fact]
    public void ObservationsDoNotAdvanceReactionTimeAndLowHealthReturnsAfterHit()
    {
        var face = new HeroAttachmentReactions();
        var injured = Standing with
        {
            HitPoints = 5
        };
        face.Hit();
        for (var i = 0; i < 100; i++)
        {
            face.Update(injured, 0);
        }

        Assert.Equal("hurt", face.State);
        face.Update(injured, .4f);
        Assert.Equal("worried", face.State);
    }
}
