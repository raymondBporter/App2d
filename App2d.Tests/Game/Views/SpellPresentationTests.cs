using App2d.Core;
using App2d.Simulation.Player;
using App2d.Views.Audio;
using App2d.Views.Hero;
using App2d.Views.Hud;

namespace App2d.Tests.Game.Views;

public sealed class SpellPresentationTests
{
    [Fact]
    public void EveryPlayableSpellHasOneGameplayDefinitionAndMatchingHudText()
    {
        var tuning = new SpellTuning();
        var playable = Enum.GetValues<SpellId>().Where(id => id != SpellId.None);
        Assert.Equal(playable.Order(), SpellCatalog.All.Select(definition => definition.Id).Order());
        foreach (var definition in SpellCatalog.All)
        {
            var info = SpellPresentation.Get(definition.Id);
            Assert.Equal(definition.Id, info.Id);
            Assert.NotEmpty(info.HudLabel);
            Assert.NotEqual(SpellDelivery.None, definition.Delivery);
            var stats = tuning.For(definition.Id);
            Assert.True(stats.Cost > 0 && stats.CastSeconds > 0);
            Assert.Equal(stats.HealFraction > 0, definition.IsSelfCast);
        }
        Assert.False(SpellCatalog.IsSelfCast(SpellId.None));
        Assert.Equal(SpellDelivery.None, SpellCatalog.Get(SpellId.None).Delivery);
        Assert.Equal(default, tuning.For(SpellId.None));
        Assert.Equal("Empty", SpellPresentation.Get(SpellId.None).Name);
    }

    [Fact]
    public void HealVoiceFollowsTheCasterAndStopsOnCompletionOrReset()
    {
        var sounds = new RecordingSink();
        using var view = new SpellView(sounds);
        var healing = new PlayerState { Spells = new(5, 10) { ActiveSpell = SpellId.Heal, IsCasting = true, CastProgress = .5f } };
        view.Apply(healing, [new HealStarted(default) { Spell = SpellId.Heal }]);
        view.Advance(.1f);
        view.Apply(healing with { Position = new(10, 10) }, []);
        var voice = Assert.Single(sounds.Voices);
        Assert.Equal(new Vector2f(17, 18), voice.Position);
        view.Apply(PlayerState.Empty, [new HealCompleted(new(10, 10), 3) { Spell = SpellId.Heal }]);
        Assert.False(voice.IsPlaying);
        Assert.Equal((SoundEffect.HealComplete, new Vector2f(10, 10)), Assert.Single(sounds.Played));

        view.Apply(healing, []);
        Assert.True(sounds.Voices[1].IsPlaying);
        view.Reset();
        Assert.False(sounds.Voices[1].IsPlaying);
    }

    [Fact]
    public void ImpactSoundsPlayOnceAndTargetHeatOutlastsThePillar()
    {
        var sounds = new RecordingSink();
        using var view = new SpellView(sounds);
        var target = new EntityId2D(7);
        view.Apply(PlayerState.Empty, [
            new FlamestrikeHit(new(1, 2), default, target, default),
            new LightningStruck(new(2, 3), target, default),
            new LightningStruck(new(3, 4), default, default),
            new ExplodeFizzled(default)]);
        view.Apply(PlayerState.Empty, []);
        Assert.Equal([(SoundEffect.FireballImpact, new(1, 2)), (SoundEffect.HammerImpact, new(2, 3)),
            (SoundEffect.FireballImpact, new(3, 4))], sounds.Played);
        Assert.Equal(0, view.BurnHeatOn(new(8)));
        view.Advance(.6f);
        Assert.InRange(view.BurnHeatOn(target), .16f, .18f);
        view.Advance(.2f);
        Assert.Equal(0, view.BurnHeatOn(target));
        view.Apply(PlayerState.Empty, [new ExplodeDetonated(default, target)]);
        Assert.Equal(1, view.BurnHeatOn(target));
        view.Reset();
        Assert.Equal(0, view.BurnHeatOn(target));
    }
}
