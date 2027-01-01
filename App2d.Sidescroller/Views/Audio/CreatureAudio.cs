using App2d.Animation;
using App2d.Core.Audio;
using App2d.Simulation.Combat;
using App2d.Simulation.Enemies;
using static App2d.Views.Audio.SoundEffect;

namespace App2d.Views.Audio;

/// <summary>Local presentation only. Calls never consume combat or world-generation randomness.</summary>
internal sealed class CreatureAudio(World world, ISoundEffectSink2D<SoundEffect> sounds, Random random)
{
    internal readonly record struct Voice(SoundEffect? Idle, SoundEffect? Attack, SoundEffect? Hurt, bool TimedCue = false);

    internal static Voice For(string key) => key switch
    {
        "cat" => new(CatMeow, CatHiss, CatHiss),
        "dog" => new(DogBark, DogGrowl, DogBark),
        "cow" => new(CowMoo, CowMoo, CowMoo),
        "chicken" => new(RoosterCrow, ChickenCluck, ChickenCluck),
        "bird" => new(BirdChirp, BirdCaw, BirdCaw),
        "sheep" => new(SheepBleat, null, SheepBleat),
        "goat" or "mountain-goat" => new(GoatBleat, GoatBleat, GoatBleat),
        "pig" => new(PigGrunt, PigGrunt, PigGrunt),
        "boar" => new(PigGrunt, BoarSnort, BoarSnort),
        "deer" or "stag" => new(DeerSnort, DeerSnort, DeerSnort),
        "llama" => new(LlamaHum, null, LlamaHum),
        "walrus" => new(WalrusBark, WalrusBark, WalrusBark),
        "rabbit" => new(null, null, RabbitHuff),
        "horse" => new(HorseNeigh, null, null),
        "gorilla" => new(GorillaHoot, GorillaHoot, GorillaHoot),
        "bull" => new(null, BullBellow, BullBellow),
        "cougar" or "panther" or "snow-panther" => new(null, BigCatSnarl, BigCatSnarl),
        "bear" or "black-bear" or "grizzly-bear" or "polar-bear" => new(null, BearRoar, BearRoar),
        "wolf" or "dire-wolf" or "timber-wolf" or "white-wolf" => new(WolfHowl, WolfSnarl, WolfSnarl),
        "giant-spider" => new(null, SpiderChitter, SpiderChitter),
        "giant-toad" => new(ToadCroak, ToadCroak, ToadCroak),
        "alligator" => new(null, AlligatorGrowl, AlligatorGrowl),
        "giant-rat" => new(RatSqueak, RatSqueak, RatSqueak, TimedCue: true),
        "giant-snake" or "ice-serpent" => new(null, SnakeHiss, SnakeHiss, TimedCue: true),
        "hawk" => new(null, HawkScreech, HawkScreech, TimedCue: true),
        "fire-dragon" or "ice-dragon" or "bone-dragon" or "drake" => new(null, DragonRoar, DragonRoar, TimedCue: true),

        "air-elemental" => new(AirGust, AirGust, AirGust),
        "water-elemental" => new(WaterSurge, WaterSurge, WaterSurge),
        "earth-elemental" => new(EarthGrind, EarthGrind, EarthGrind),
        "fire-elemental" => new(FireCrackle, FireCrackle, FireCrackle),
        "ghost" => new(GhostWail, GhostWail, GhostWail),
        "ratman" => new(RatSqueak, RatSqueak, RatSqueak),
        "lizardman" => new(AlligatorGrowl, AlligatorGrowl, AlligatorGrowl),
        "orc" or "orc-knight" or "orc-magi" => new(OrcGrunt, OrcSnarl, OrcHuff),
        "troll" or "ice-troll" => new(null, TrollGrowl, TrollGrowl),
        "ogre" or "ice-ogre" => new(null, OgreRoar, OgreRoar),
        "jotun" => new(null, JotunRoar, JotunRoar),
        "zombie" or "diseased-corpse" => new(ZombieMoan, ZombieRasp, ZombieMoan),
        "skeleton" or "skeleton-knight" or "skeleton-archer" or "skeleton-mage" or "skeleton-magi"
            => new(BoneRattle, BoneRattle, BoneRattle),
        _ => default,
    };

    private const int Second = (int)(1f / World.TickSeconds + .5f);
    private const float AttackChance = .35f;
    private const float Nearby = 420f;
    private readonly Dictionary<SoundEffect, long> _repeatAfter = [];
    private long _tick, _quietUntil;
    private long _nextIdle = random.Next(5, 11) * Second;

    // One idle lottery for the whole area, so a town of six is no louder than a lone creature.
    public void Step()
    {
        _tick++;
        if (_tick < _nextIdle || _tick < _quietUntil) return;
        var all = world.Level.Enemies.All;
        int count = 0;
        SoundEffect chosen = default;
        Vector2f source = default;
        for (int i = 0; i < all.Count; i++)
        {
            var creature = all[i];
            if (creature.IsEnabled && creature.IsAlive && creature.ActionName == CharacterAnimator.Idle)
                Consider(For(creature.Type.Key).Idle, creature.Position);
        }
        var mounts = world.Level.Mounts;
        for (int i = 0; i < mounts.Count; i++)
        {
            var mount = mounts[i];
            if (mount.IsEnabled && mount.Rider is null)
                Consider(For(mount.Type.Key).Idle, mount.Feet);
        }
        _nextIdle = _tick + (count == 0 ? 3 : random.Next(12, 25)) * Second;
        if (count > 0 && random.NextDouble() < .75) Play(chosen, source);

        void Consider(SoundEffect? effect, Vector2f position)
        {
            if (effect is not { } cue || !CanPlay(cue, position)) return;
            // Reservoir sampling gives each nearby creature equal odds, without building a list.
            count++;
            if (random.Next(count) != 0) return;
            chosen = cue;
            source = position;
        }
    }

    public void Attack(EnemyAttackStarted attack)
    {
        var voice = For(attack.EnemyKey);
        if (!voice.TimedCue) React(voice.Attack, attack.Position, AttackChance);
    }

    public void Hurt(CombatDamage damage)
    {
        if (world.Combat.Combatants.Find(damage.TargetId) is Enemy { IsEnabled: true } enemy)
            React(For(enemy.Type.Key).Hurt, damage.Position, .25f);
    }

    // Preserve existing animation markers. Roll the chance only once, at the marker.
    public bool TryCue(EnemyCue cue)
    {
        if (cue.Cue is not ("rat-squeak" or "snake-hiss" or "hawk-screech" or "dragon-roar")) return false;
        if (world.Combat.Combatants.Find(cue.EnemyId) is Enemy { IsEnabled: true, IsAlive: true } creature)
            React(For(creature.Type.Key).Attack, cue.Position, AttackChance);
        return true;
    }

    private bool CanPlay(SoundEffect cue, Vector2f position) =>
        _tick >= _quietUntil && _tick >= _repeatAfter.GetValueOrDefault(cue) &&
        (position - world.Player.Position).LengthSquared() < Nearby * Nearby;

    private void React(SoundEffect? effect, Vector2f position, float chance)
    {
        if (effect is { } cue && CanPlay(cue, position) && random.NextDouble() < chance)
            Play(cue, position);
    }

    private void Play(SoundEffect cue, Vector2f position)
    {
        sounds.PlayAt(cue, position);
        _quietUntil = _tick + 3 * Second;
        _repeatAfter[cue] = _tick + 8 * Second;
        _nextIdle = Math.Max(_nextIdle, _tick + 10 * Second);
    }
}
