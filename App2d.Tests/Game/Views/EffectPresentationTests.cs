using App2d.Core.Library.Effects;
using App2d.Core.Physics;
using App2d.Core.Rendering;
using App2d.Rendering;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;
using App2d.Tests.Rendering;
using App2d.Views.Combat;
using App2d.Views.Effects;

namespace App2d.Tests.Game.Views;

[Collection("Graphics")]
public sealed class EffectPresentationTests
{
    [Fact]
    public void AirJumpReusesTheGroupAndHidesItOnExpiryAndReset()
    {
        var scene = new Scene2D();
        using (var view = new AirJumpView(scene))
        {
            var group = Assert.IsType<RenderGroup2D>(Assert.Single(scene));
            Assert.False(group.IsVisible);
            view.Present(default);
            Assert.True(group.IsVisible);
            var initial = group.Cast<WorldObject2D>().Count(p => p.IsVisible);
            view.Advance(.1f, new(0, 40));
            Assert.True(group.Cast<WorldObject2D>().Count(p => p.IsVisible) > initial);
            view.Present(new(0, 40));
            Assert.Equal(initial, group.Cast<WorldObject2D>().Count(p => p.IsVisible));
            view.Advance(AirJumpArt.Duration, default);
            Assert.False(group.IsVisible);
            view.Present(default);
            Assert.Same(group, Assert.Single(scene));
            view.Reset();
            Assert.False(group.IsVisible);
        }
        Assert.Empty(scene);
    }

    [Fact]
    public void StatusSnapshotsAreIndependentOfTheTargetAndSkipDisabledEnemies()
    {
        var enemy = new Enemy(new(1), Roster.SpearGuard, new PhysicsWorld2D(), default, default);
        enemy.SetSimulationEnabled(true);
        var statuses = new StatusEffects();
        statuses.Apply(new PoisonStatusEffect(enemy, new(2), Faction.Player, 1, 1, 3));
        var active = new List<StatusState>();
        var view = new StatusEffectsView(active);
        statuses.CaptureActive(active);
        var observed = Assert.Single(active);
        Assert.Equal(enemy.Body.WorldBounds, observed.Bounds);
        Assert.Equal(1f, observed.RemainingFraction);
        var tint = Assert.IsType<TintEffect2D>(Assert.Single(view.EffectsOn(enemy.Id)));
        var vertex = new LayeredVertex(default, new(80, 90, 100, 130), default, 0);
        Assert.Equal(vertex.Color.A, tint.Apply(vertex, 0).Color.A);
        Assert.NotEqual(tint.Apply(vertex, 0).Color, tint.Apply(vertex, .2f).Color);
        Assert.Empty(view.EffectsOn(new(2)));

        enemy.SetSimulationEnabled(false);
        Assert.Single(view.EffectsOn(enemy.Id));
        statuses.CaptureActive(active);
        Assert.Empty(view.EffectsOn(enemy.Id));
        Assert.True(statuses.Has(enemy.Id, StatusEffectKind.Poison));
    }

    [Fact]
    public void FinalPoisonTickStillDrawsAfterExpiryAndResetClearsTheBurst()
    {
        using var graphics = new GraphicsTestContext();
        using var renderer = new Renderer2D(new Camera2D(), graphics.Device);
        var view = new StatusEffectsView([]);
        var tick = new StatusEffectTicked(new(1), default, StatusEffectKind.Poison);

        bool HasPixels()
        {
            renderer.BeginFrame(128, 128);
            renderer.Clear(Color4b.Transparent);
            view.Draw(renderer);
            renderer.EndFrame();
            return graphics.ReadPixels().Any(pixel => pixel.A != 0);
        }

        view.Apply([tick, new StatusEffectExpired(tick.TargetId, tick.Position, tick.Kind)]);
        view.Advance(.01f);
        Assert.True(HasPixels());
        view.Advance(PoisonArt.Status.TickSeconds);
        Assert.False(HasPixels());
        view.Apply([tick]);
        view.Reset();
        Assert.False(HasPixels());
    }

    [Fact]
    public void ExpiringOneEffectKeepsOtherEffectsInDrawOrder()
    {
        var effects = new TimedEffects<int>();
        effects.Add(1, 2);
        effects.Add(2, 1);
        effects.Add(3, 4);
        effects.Advance(1);
        Assert.Equal(2, effects.Count);
        Assert.Equal((1, .5f), effects[0]);
        Assert.Equal((3, .75f), effects[1]);
        effects.Clear();
        Assert.Equal(0, effects.Count);
    }
}
