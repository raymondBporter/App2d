using App2d.Core.Assets;
using App2d.Core.Tiles;
using App2d.Simulation.Combat;
using App2d.Simulation.Level;
using App2d.Tests.Game.Simulation;
using App2d.Views.Audio;
using NAudio.Wave;

namespace App2d.Tests.Game.Views;

public sealed class CreatureAudioTests
{
    private static World Arena(string key, params int[] positions)
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        var type = ThingTypes.Require(key).Enemy!;
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            .. positions.Select((x, i) => new LevelThing(i + 1, ThingKind.Enemy, null, true, new(x, 16)) { Enemy = type }),
        ]));
    }

    private sealed class Rolls(double value) : Random(1)
    {
        public int Count { get; private set; }
        public override double NextDouble() { Count++; return value; }
    }

    [Fact]
    public void IdleCallBudgetIsSharedByTheWholeTown()
    {
        using var world = Arena("cat", 55, 100, 140, 166, 210, 245);
        var sink = new RecordingSink();
        var audio = new CreatureAudio(world, sink, new Rolls(0));
        int last = -10000;
        for (int tick = 0; tick < 60 * 90; tick++)
        {
            var before = sink.Played.Count;
            audio.Step();
            if (before == sink.Played.Count) continue;
            Assert.Equal(before + 1, sink.Played.Count);
            Assert.True(tick - last >= 12 * 60);
            Assert.Equal(SoundEffect.CatMeow, sink.Played[^1].Effect);
            Assert.Contains(world.Level.Enemies.All, e => e.Position == sink.Played[^1].Position);
            last = tick;
        }
        Assert.InRange(sink.Played.Count, 4, 8);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(.9, false)]
    public void AChickenCanCrowOnlyWhileResting(double roll, bool shouldCall)
    {
        using var world = Arena("chicken", 70);
        var animal = Assert.Single(world.Level.Enemies.All);
        var sink = new RecordingSink();
        var audio = new CreatureAudio(world, sink, new Rolls(roll));
        for (int tick = 0; tick < 60 * 30; tick++)
        {
            world.Step(default);
            var before = sink.Played.Count;
            audio.Step();
            if (before == sink.Played.Count) continue;
            Assert.Equal(App2d.Animation.CharacterAnimator.Idle, animal.ActionName);
            Assert.Equal(SoundEffect.RoosterCrow, sink.Played[^1].Effect);
        }
        Assert.Equal(shouldCall, sink.Played.Count > 0);
    }

    [Fact]
    public void DifferentSpeciesShareQuietTimeAndSameCallHasLongerCooldown()
    {
        using var world = Arena("cat", 48);
        var sink = new RecordingSink();
        var audio = new CreatureAudio(world, sink, new Rolls(0));
        for (int tick = 0; tick < 480; tick++)
        {
            audio.Step();
            audio.Attack(new("dog", world.Player.Position));
            audio.Attack(new("cat", world.Player.Position));
        }
        Assert.Equal([SoundEffect.DogGrowl, SoundEffect.CatHiss], sink.Played.Select(x => x.Effect));
        audio.Step();
        audio.Attack(new("dog", world.Player.Position));
        Assert.Equal(3, sink.Played.Count);
    }

    [Fact]
    public void DistantDisabledAndDeadAnimalsAreSilent()
    {
        using var world = Arena("cat", 660, 70, 45);
        var animals = world.Level.Enemies.All;
        animals[1].SetSimulationEnabled(false);
        animals[2].TakeDamage(1, default);
        var sink = new RecordingSink();
        var audio = new CreatureAudio(world, sink, new Rolls(0));
        for (int tick = 0; tick < 60 * 60; tick++) audio.Step();
        Assert.Empty(sink.Played);
    }

    [Theory]
    [InlineData(.24, 1)]
    [InlineData(.26, 0)]
    public void HurtChanceIsOptionalAndRapidHitsDoNotStack(double roll, int expected)
    {
        using var world = Arena("cat", 48);
        var animal = Assert.Single(world.Level.Enemies.All);
        var sink = new RecordingSink();
        var audio = new CreatureAudio(world, sink, new Rolls(roll));
        for (int tick = 0; tick < 120; tick++)
        {
            audio.Step();
            audio.Hurt(new(animal.Id, Faction.Enemy, animal.Position, false));
        }
        Assert.Equal(expected, sink.Played.Count);
    }

    [Theory]
    [InlineData(.34, 1)]
    [InlineData(.36, 0)]
    public void TimedBiteUsesOnlyTheAnimationCue(double roll, int expected)
    {
        using var world = Arena("giant-rat", 42);
        var sink = new RecordingSink();
        var rolls = new Rolls(roll);
        var audio = new CreatureAudio(world, sink, rolls);
        for (int i = 0; i < 35; i++)
        {
            world.Step(default);
            audio.Step();
            foreach (var attack in world.Events.OfType<EnemyAttackStarted>()) audio.Attack(attack);
            foreach (var e in world.Events.OfType<EnemyCue>()) audio.TryCue(e);
        }
        Assert.Equal(1, rolls.Count);
        Assert.Equal(expected, sink.Played.Count);
    }

    [Theory]
    [InlineData(.34, 1)]
    [InlineData(.36, 0)]
    public void ChargeRollsOnlyOnceAtTheStart(double roll, int expected)
    {
        using var world = Arena("bull", 130);
        var sink = new RecordingSink();
        var rolls = new Rolls(roll);
        var audio = new CreatureAudio(world, sink, rolls);
        for (int i = 0; i < 60; i++)
        {
            world.Step(default);
            audio.Step();
            foreach (var attack in world.Events.OfType<EnemyAttackStarted>()) audio.Attack(attack);
        }
        Assert.Equal(1, rolls.Count);
        Assert.Equal(expected, sink.Played.Count);
        Assert.All(sink.Played, call => Assert.Equal(SoundEffect.BullBellow, call.Effect));
    }

    [Theory]
    [InlineData("air-elemental", SoundEffect.AirGust)]
    [InlineData("fire-elemental", SoundEffect.FireCrackle)]
    [InlineData("water-elemental", SoundEffect.WaterSurge)]
    [InlineData("earth-elemental", SoundEffect.EarthGrind)]
    [InlineData("ghost", SoundEffect.GhostWail)]
    [InlineData("ratman", SoundEffect.RatSqueak)]
    [InlineData("lizardman", SoundEffect.AlligatorGrowl)]
    [InlineData("orc", SoundEffect.OrcSnarl)]
    [InlineData("orc-knight", SoundEffect.OrcSnarl)]
    [InlineData("orc-magi", SoundEffect.OrcSnarl)]
    [InlineData("troll", SoundEffect.TrollGrowl)]
    [InlineData("ice-troll", SoundEffect.TrollGrowl)]
    [InlineData("ogre", SoundEffect.OgreRoar)]
    [InlineData("ice-ogre", SoundEffect.OgreRoar)]
    [InlineData("jotun", SoundEffect.JotunRoar)]
    [InlineData("zombie", SoundEffect.ZombieRasp)]
    [InlineData("diseased-corpse", SoundEffect.ZombieRasp)]
    public void MonsterAttackUsesItsOwnCallAndSharesTheAnimalCooldown(string key, SoundEffect expected)
    {
        using var world = Arena(key, 50);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var sink = new RecordingSink();
        var audio = new CreatureAudio(world, sink, new Rolls(0));
        audio.Attack(new(enemy.Type.Key, enemy.Position));
        audio.Attack(new("dog", enemy.Position));
        Assert.Equal(expected, Assert.Single(sink.Played).Effect);
    }

    [Theory]
    [InlineData("orc", SoundEffect.OrcGrunt, SoundEffect.OrcHuff)]
    [InlineData("zombie", SoundEffect.ZombieMoan, SoundEffect.ZombieMoan)]
    [InlineData("diseased-corpse", SoundEffect.ZombieMoan, SoundEffect.ZombieMoan)]
    public void MonsterRestAndDamageUseTheCorrectCalls(string key, SoundEffect idle, SoundEffect hurt)
    {
        using var world = Arena(key, 50);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var sink = new RecordingSink();
        var audio = new CreatureAudio(world, sink, new Rolls(0));
        audio.Hurt(new(enemy.Id, Faction.Enemy, enemy.Position, false));
        Assert.Equal(hurt, Assert.Single(sink.Played).Effect);
        for (int i = 0; i < 60 * 11; i++) audio.Step();
        Assert.Equal(2, sink.Played.Count);
        Assert.Equal(idle, sink.Played[^1].Effect);
    }

    [Fact]
    public void SkeletonVariantsShareTheSameRattleAndCooldown()
    {
        using var world = Arena("skeleton", 50);
        var sink = new RecordingSink();
        var audio = new CreatureAudio(world, sink, new Rolls(0));
        audio.Attack(new("skeleton", world.Player.Position));
        // Other creatures can call again after three seconds, but this rattle needs eight.
        for (int tick = 0; tick < 4 * 60; tick++) audio.Step();
        var variants = Roster.Enemies.Where(e => e.Key == "skeleton" || e.Key.StartsWith("skeleton-", StringComparison.Ordinal));
        var rattle = new CreatureAudio.Voice(SoundEffect.BoneRattle, SoundEffect.BoneRattle, SoundEffect.BoneRattle);
        foreach (var variant in variants)
        {
            Assert.Equal(rattle, CreatureAudio.For(variant.Key));
            audio.Attack(new(variant.Key, world.Player.Position));
        }
        Assert.Equal(SoundEffect.BoneRattle, Assert.Single(sink.Played).Effect);
    }

    [Fact]
    public void EveryAssignedCreatureCallHasAnAudibleGameFormatClip()
    {
        foreach (var key in Roster.Enemies.Select(x => x.Key).Concat(Roster.Mounts.Select(x => x.Key)))
        {
            var voice = CreatureAudio.For(key);
            foreach (var cue in new[] { voice.Idle, voice.Attack, voice.Hurt }.OfType<SoundEffect>())
            foreach (var stem in SoundEffectCues.Cues[cue].Stems)
            {
                using var file = new AudioFileReader(Path.Combine(AssetPaths.Current.SoundEffects, stem + ".wav"));
                Assert.Equal(44100, file.WaveFormat.SampleRate);
                Assert.InRange(file.WaveFormat.Channels, 1, 2);
                var samples = new float[file.Length / sizeof(float)];
                var read = file.Read(samples.AsSpan());
                Assert.True(read > 0 && samples.Any(s => Math.Abs(s) > .05f), stem);
            }
        }
    }
}
