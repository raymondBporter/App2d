using App2d.Core.Audio;
using System.Collections.Immutable;

namespace App2d.Views.Audio;

/// <summary>The game's sound table: which clips each <see cref="SoundEffect"/> plays, how loud, and how it carries.</summary>
public static class SoundEffectCues
{
    /// <summary>Attenuation for cues without their own: full volume within 96 world units, silent beyond 800.</summary>
    public static SoundFalloff2D DefaultFalloff { get; } = new(96f, 800f);

    private static readonly (SoundEffect Effect, string Key, SoundCue2D Cue)[] Definitions =
    [
        (SoundEffect.PlayerFootstep, "player-footstep", SoundCue2D.Of(0.36f, "player-footstep-01", "player-footstep-02", "player-footstep-03", "player-footstep-04")),
        (SoundEffect.PlayerJump, "player-jump", SoundCue2D.Of(0.62f, "player-jump")),
        (SoundEffect.PlayerLandSoft, "player-land-soft", SoundCue2D.Of(0.48f, "player-land-soft")),
        (SoundEffect.PlayerLandHard, "player-land-hard", SoundCue2D.Of(0.72f, "player-land-hard")),
        (SoundEffect.SwordSwing, "sword-swing", SoundCue2D.Of(0.60f, "sword-swing-01", "sword-swing-02")),
        (SoundEffect.SwordHit, "sword-hit", SoundCue2D.Of(0.75f, "sword-hit-01", "sword-hit-02", "sword-hit-03")),
        (SoundEffect.ShieldSwing, "shield-swing", SoundCue2D.Of(0.66f, "shield-swing-01")),
        (SoundEffect.FireballLaunch, "fireball-launch", SoundCue2D.Of(0.64f, "fireball-launch")),
        (SoundEffect.FireballImpact, "fireball-impact", SoundCue2D.Of(0.70f, "fireball-impact")),
        (SoundEffect.PlayerHurt, "player-hurt", SoundCue2D.Of(0.80f, "player-hurt")),
        (SoundEffect.EnemyHurt, "enemy-hurt", SoundCue2D.Of(0.55f, "enemy-hurt-01", "enemy-hurt-02")),
        (SoundEffect.EnemyDeath, "enemy-death", SoundCue2D.Of(0.75f, "enemy-death")),
        (SoundEffect.HammerWindup, "hammer-windup", SoundCue2D.Of(0.62f, "hammer-windup")),
        // The hammer is the one impact that should be heard from across the arena.
        (SoundEffect.HammerImpact, "hammer-impact", SoundCue2D.Of(0.86f, "hammer-impact") with { Falloff = new(128f, 1200f) }),
        (SoundEffect.PlayerRespawn, "player-respawn", SoundCue2D.Of(0.70f, "player-respawn")),
        // A sustained charge must hold its pitch or it warbles.
        (SoundEffect.BowDraw, "bow-draw", SoundCue2D.Of(0.45f, "bow-draw") with { PitchJitter = false }),
        (SoundEffect.BowRelease, "bow-release", SoundCue2D.Of(0.72f, "bow-release")),
        (SoundEffect.BowRelax, "bow-relax", SoundCue2D.Of(0.34f, "player-land-soft")),
        (SoundEffect.ArrowImpact, "arrow-impact", SoundCue2D.Of(0.5f, "sword-hit-03")),
        (SoundEffect.HealCharge, "heal-charge", SoundCue2D.Of(0.3f, "heal-charge")),
        (SoundEffect.HealComplete, "heal-complete", SoundCue2D.Of(0.55f, "heal-complete")),
        (SoundEffect.HealCancel, "heal-cancel", SoundCue2D.Of(0.25f, "heal-cancel")),
        (SoundEffect.CatMeow, "animal-cat", SoundCue2D.Of(.52f, "animal-cat")),
        (SoundEffect.DogBark, "animal-dog", SoundCue2D.Of(.48f, "animal-dog")),
        (SoundEffect.CowMoo, "animal-cow", SoundCue2D.Of(.52f, "animal-cow")),
        (SoundEffect.RoosterCrow, "animal-rooster", SoundCue2D.Of(.34f, "animal-rooster")),
        (SoundEffect.BirdChirp, "animal-bird", SoundCue2D.Of(.36f, "animal-bird")),
        (SoundEffect.HawkScreech, "animal-hawk", SoundCue2D.Of(.46f, "animal-hawk")),
        (SoundEffect.SheepBleat, "animal-sheep", SoundCue2D.Of(.42f, "animal-sheep")),
        (SoundEffect.GoatBleat, "animal-goat", SoundCue2D.Of(.40f, "animal-goat")),
        (SoundEffect.PigGrunt, "animal-pig", SoundCue2D.Of(.55f, "animal-pig")),
        (SoundEffect.HorseNeigh, "animal-horse", SoundCue2D.Of(.42f, "animal-horse")),
        (SoundEffect.BigCatSnarl, "animal-snarl", SoundCue2D.Of(.64f, "animal-snarl")),
        (SoundEffect.DogGrowl, "animal-growl", SoundCue2D.Of(.57f, "animal-growl")),
        (SoundEffect.BearRoar, "animal-bear", SoundCue2D.Of(.52f, "animal-bear")),
        (SoundEffect.GorillaHoot, "animal-gorilla", SoundCue2D.Of(.58f, "animal-gorilla")),
        (SoundEffect.CatHiss, "animal-cat-hiss", SoundCue2D.Of(.48f, "animal-cat-hiss")),
        (SoundEffect.DragonRoar, "animal-dragon", SoundCue2D.Of(.58f, "animal-dragon")),
        (SoundEffect.ChickenCluck, "animal-hen", SoundCue2D.Of(.48f, "animal-hen")),
        (SoundEffect.DeerSnort, "animal-deer", SoundCue2D.Of(.46f, "animal-deer")),
        (SoundEffect.WalrusBark, "animal-walrus", SoundCue2D.Of(.48f, "animal-walrus")),
        (SoundEffect.LlamaHum, "animal-llama", SoundCue2D.Of(.42f, "animal-llama")),
        (SoundEffect.ToadCroak, "animal-toad", SoundCue2D.Of(.44f, "animal-toad")),
        (SoundEffect.BirdCaw, "animal-caw", SoundCue2D.Of(.39f, "animal-caw")),
        (SoundEffect.WolfHowl, "animal-wolf", SoundCue2D.Of(.44f, "animal-wolf")),
        (SoundEffect.AlligatorGrowl, "animal-gator", SoundCue2D.Of(.52f, "animal-gator")),
        (SoundEffect.RabbitHuff, "animal-rabbit", SoundCue2D.Of(.36f, "animal-rabbit")),
        (SoundEffect.BoarSnort, "animal-boar", SoundCue2D.Of(.54f, "animal-boar")),
        (SoundEffect.BullBellow, "animal-bull", SoundCue2D.Of(.54f, "animal-bull")),
        (SoundEffect.WolfSnarl, "animal-wolf-snarl", SoundCue2D.Of(.54f, "animal-wolf-snarl")),
        (SoundEffect.SpiderChitter, "animal-spider", SoundCue2D.Of(.50f, "animal-spider")),
        (SoundEffect.AirGust, "creature-air-gust", SoundCue2D.Of(.47f, "creature-air-gust")),
        (SoundEffect.WaterSurge, "creature-water-surge", SoundCue2D.Of(.50f, "creature-water-surge")),
        (SoundEffect.EarthGrind, "creature-earth-grind", SoundCue2D.Of(.63f, "creature-earth-grind")),
        (SoundEffect.FireCrackle, "creature-fire-crackle", SoundCue2D.Of(.49f, "creature-fire-crackle")),
        (SoundEffect.GhostWail, "creature-ghost-wail", SoundCue2D.Of(.41f, "creature-ghost-wail")),
        (SoundEffect.OrcGrunt, "creature-orc-grunt", SoundCue2D.Of(.45f, "creature-orc-grunt")),
        (SoundEffect.OrcSnarl, "creature-orc-snarl", SoundCue2D.Of(.54f, "creature-orc-snarl")),
        (SoundEffect.OrcHuff, "creature-orc-huff", SoundCue2D.Of(.46f, "creature-orc-huff")),
        (SoundEffect.OgreRoar, "creature-ogre-roar", SoundCue2D.Of(.55f, "creature-ogre-roar")),
        (SoundEffect.TrollGrowl, "creature-troll-growl", SoundCue2D.Of(.52f, "creature-troll-growl")),
        (SoundEffect.JotunRoar, "creature-jotun-roar", SoundCue2D.Of(.45f, "creature-jotun-roar")),
        (SoundEffect.ZombieMoan, "creature-zombie-moan", SoundCue2D.Of(.46f, "creature-zombie-moan")),
        (SoundEffect.ZombieRasp, "creature-zombie-rasp", SoundCue2D.Of(.52f, "creature-zombie-rasp")),
        (SoundEffect.BoneRattle, "creature-bone-rattle", SoundCue2D.Of(.49f, "creature-bone-rattle")),
        (SoundEffect.RatSqueak, "rat-squeak", SoundCue2D.Of(.62f, "rat-squeak")),
        (SoundEffect.SnakeHiss, "snake-hiss", SoundCue2D.Of(.65f, "snake-hiss")),
    ];

    private static readonly Lazy<ImmutableDictionary<SoundEffect, SoundCue2D>> Resolved =
        new(() => Definitions.ToImmutableDictionary(item => item.Effect, item => GameResources.Shared.Get<SoundCue2D>(item.Key)));

    internal static void Register(GameResources resources)
    {
        foreach (var (_, key, cue) in Definitions)
        {
            var captured = cue;
            resources.Register(key, () => captured, nameof(SoundEffectCues));
        }
    }

    public static ImmutableDictionary<SoundEffect, SoundCue2D> Cues => Resolved.Value;

    /// <summary>Attenuation for a cue played at a position.</summary>
    public static SoundFalloff2D Falloff(SoundEffect effect) => Cues.TryGetValue(effect, out var cue) && cue.Falloff is { } falloff ? falloff : DefaultFalloff;
}
