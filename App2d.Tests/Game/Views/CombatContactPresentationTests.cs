using App2d.Animation;
using App2d.Core.Library.Actors.Humanoids;
using App2d.Core.Rendering;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;
using App2d.Views.Combat;

namespace App2d.Tests.Game.Views;

public sealed class CombatContactPresentationTests
{
    private static CombatDamage Hit(Vector2f direction, bool kill = false) => new(new(2), Faction.Enemy, new(100, 50), kill)
    {
        Contact = new(new(1), new(90, 60), direction, ImpactKind.Sword)
    };

    [Theory]
    [InlineData(true, false, "hurt")]
    [InlineData(true, true, "knocked-out")]
    [InlineData(false, false, null)]
    [InlineData(false, true, null)]
    public void HitstopKeepsTheLiveExpressionOnlyOnCharactersWithFaces(bool person, bool kill, string? expression)
    {
        var damage = Hit(Vector2f.UnitX, kill);
        var enemy = new Enemy(damage.TargetId, person ? Roster.ClubCaveman : Roster.Bull, new(), default, default);
        enemy.SetSimulationEnabled(true);
        Assert.True(enemy.TakeDamage(kill ? enemy.Health.Maximum : 1, Vector2f.UnitX));
        var hitstop = new EnemyHitstop(Hitstop.Curve);
        hitstop.Present(damage);
        var delayed = hitstop.Sample(enemy);
        Assert.NotSame(enemy.Pose, delayed);
        Assert.Equal(expression, enemy.Pose.AttachmentState(PersonFace.Slot));
        Assert.Equal(expression, delayed.AttachmentState(PersonFace.Slot));
    }

    [Fact]
    public void BurstsFollowContactDirectionExpireAndReuseTheirSceneObjects()
    {
        var scene = new Scene2D();
        using var effects = new ContactView(scene);
        effects.Present(Hit(Vector2f.UnitX) with
        {
            Contact = null
        });
        Assert.Empty(scene);
        effects.Present(Hit(Vector2f.UnitX));
        var right = scene.WorldObjects.Select(v => v.Position).ToArray();
        Assert.All(scene.WorldObjects, v => Assert.True(v.IsVisible));
        effects.Advance(.2f);
        Assert.All(scene.WorldObjects, v => Assert.False(v.IsVisible));
        effects.Present(Hit(-Vector2f.UnitX));
        var left = scene.WorldObjects.Select(v => v.Position).ToArray();
        Assert.Equal(right.Length, left.Length);
        for (var i = 0; i < right.Length; i++)
        {
            Assert.True(Vector2f.Distance(new(180, 120), right[i] + left[i]) < .001f);
        }

        effects.Reset();
        Assert.All(scene.WorldObjects, v => Assert.False(v.IsVisible));
        effects.Dispose();
        Assert.Empty(scene);
    }

    [Fact]
    public void ZeroDirectionUsesTheSameHeadingAsPositiveX()
    {
        var scene = new Scene2D();
        using var effects = new ContactView(scene);
        effects.Present(Hit(Vector2f.UnitX));
        var expected = scene.WorldObjects.Select(v => (v.Position, v.Rotation)).ToArray();
        effects.Reset();

        effects.Present(Hit(Vector2f.Zero));

        Assert.All(scene.WorldObjects, v => Assert.True(v.IsVisible));
        Assert.Equal(expected, scene.WorldObjects.Select(v => (v.Position, v.Rotation)).ToArray());
    }

    [Fact]
    public void MultipleTargetsHaveIndependentEffectsAndKillsHoldLonger()
    {
        var scene = new Scene2D();
        using var effects = new ContactView(scene);
        effects.Present(Hit(Vector2f.UnitX));
        var count = scene.WorldObjects.Count();
        effects.Present(Hit(-Vector2f.UnitX, true));
        Assert.Equal(count * 2, scene.WorldObjects.Count());
        effects.Advance(.13f);
        Assert.Equal(count, scene.WorldObjects.Count(v => v.IsVisible));
        effects.Enabled = false;
        effects.Advance(0);
        Assert.DoesNotContain(scene.WorldObjects, v => v.IsVisible);
        effects.Enabled = true;
        effects.Advance(.1f);
        Assert.DoesNotContain(scene.WorldObjects, v => v.IsVisible);
    }
}
