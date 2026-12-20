using App2d.Core.Audio;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Rendering;
using App2d.Simulation.Combat;
using App2d.Simulation.Player;
using App2d.Tests.Game.Simulation;
using App2d.Views.Audio;
using App2d.Views.Combat;
using App2d.Views.Hero;

namespace App2d.Tests.Game.Views;

public sealed class WeaponPresentationTests
{
    [Fact]
    public void AttachingAndSuspendingAViewManagesChargeVoiceFromState()
    {
        var sounds = new RecordingSink();
        using var view = new BowView(sounds);
        var charging = new BowState(true, new Vector2f(40f, 5f));
        view.ApplyState(charging, []);
        var voice = Assert.Single(sounds.Voices);
        Assert.True(voice.IsPlaying);
        Assert.Equal(charging.LaunchPoint, voice.Position);
        view.ApplyState(charging with
        {
            LaunchPoint = new Vector2f(80f, 5f)
        }, []);
        Assert.Single(sounds.Voices);
        Assert.Equal(new Vector2f(80f, 5f), voice.Position);
        view.Suspend();
        Assert.False(voice.IsPlaying);
        view.ApplyState(BowState.Empty, []);
        Assert.Single(sounds.Voices);
    }

    [Fact]
    public void WhatIsShotThrownAndLandedIsHeardOnceEach()
    {
        var sounds = new RecordingSink();
        using var view = new BowView(sounds);
        view.ApplyState(BowState.Empty, [new ArrowShot(Vector2f.Zero), new WeaponThrown(new(5, 0)),
            new ShotLanded(new(40, 0), Pointed: true), new ShotLanded(new(60, 0), Pointed: false)]);
        Assert.Equal([(SoundEffect.BowRelease, Vector2f.Zero), (SoundEffect.SwordSwing, new(5, 0)),
            (SoundEffect.ArrowImpact, new(40, 0)), (SoundEffect.HammerImpact, new(60, 0))], sounds.Played);
        view.ApplyState(BowState.Empty, []);
        Assert.Equal(4, sounds.Played.Count);
    }

    [Theory]
    [InlineData("rock-bag")]
    [InlineData("throwing-spears")]
    public void WhatIsThrownFliesAsThePartThatWasInTheHand(string weaponKey)
    {
        WeaponId weapon = weaponKey;
        var scene = new Scene2D();
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(), []));
        var views = new ShotViews(scene);
        var arsenal = world.Arsenal;
        arsenal.EquipWeapons(new(weapon, WeaponId.None));
        arsenal.UseWeapon(WeaponHand.Left, 1);
        arsenal.UpdateAfterPhysics(arsenal.CaptureActionState().DurationSeconds, 1);
        var shot = Assert.Single(arsenal.Shots);
        views.Update(arsenal.Shots, true);

        var part = WeaponCatalog.Get(weapon).Part!;
        var visual = Assert.IsType<GraphicVisual2D>(Assert.Single(scene));
        Assert.True(visual.IsVisible);
        Assert.Same(part.Visual, visual.Graphic);
        // Its middle is where the shot is, and a pointed one is turned the way it flies.
        var placed = visual.LocalToWorld;
        Assert.InRange((placed.TransformPoint(part.Bounds().Center) - shot.Position).Length(), 0, .01f);
        var along = shot.Pointed ? Vector2f.Normalize(shot.Velocity) : Vector2f.UnitX;
        Assert.InRange((Vector2f.Normalize(placed.TransformDirection(Vector2f.UnitX)) - along).Length(), 0, .001f);

        views.Update(arsenal.Shots, false);
        Assert.False(visual.IsVisible);
        views.Dispose();
        Assert.Empty(scene);
    }

    [Fact]
    public void ArchersUseCatalogArrowsAndKeepTheirAuthoredSizes()
    {
        static CharacterPart ArtFor(Projectile projectile) => GameResources.Shared.Get<ProjectileArt>(projectile.Id.Name).Part;

        var bow = WeaponCatalog.Rules(WeaponId.Bow).Projectile!;
        var arrow = GameResources.Shared.Get<CharacterPart>("props/arrow");
        Assert.Same(arrow, ArtFor(bow));
        Assert.Same(arrow, ArtFor(Roster.CinderArcher.Character.Action("attack")!.Projectile!));
        Assert.Equal(new Vector2f(.75f, .14f), arrow.Bounds().Size);

        var shortArrow = GameResources.Shared.Get<CharacterPart>("props/centaur-arrow");
        Assert.Same(shortArrow, ArtFor(Roster.CentaurArcher.Character.Action("attack")!.Projectile!));
        Assert.Same(shortArrow, ArtFor(Roster.WingedCentaur.Character.Action("attack")!.Projectile!));
        Assert.Equal(new Vector2f(.72f, .14f), shortArrow.Bounds().Size);
    }

    [Fact]
    public void AProjectileSlotCanChangeArtAndScaleWithoutLeavingAnArrowBehind()
    {
        var scene = new Scene2D();
        using var views = new ShotViews(scene);
        var shots = new Shots(new CollisionSystem2D(), new(1), Faction.Player, (_, _) => default, (_, _) => { });
        var arrow = WeaponCatalog.Get(WeaponId.Bow).Projectile!;
        var rock = WeaponCatalog.Get(WeaponId.RockBag).Projectile!;
        var direction = new Vector2f(-3, 4);
        var first = shots.Launch(arrow, 40, new(25, 5), direction);
        views.Update(shots.Flying, true);
        var visual = Assert.IsType<GraphicVisual2D>(Assert.Single(scene));
        Assert.Same(GameResources.Shared.Get<CharacterPart>("props/arrow").Visual, visual.Graphic);
        Assert.InRange((Vector2f.Normalize(visual.LocalToWorld.XAxis) - Vector2f.Normalize(direction)).Length(), 0, .001f);

        shots.Clear();
        shots.Launch(rock, 32, default, direction);
        views.Update(shots.Flying, true);
        Assert.Same(visual, Assert.Single(scene));
        Assert.Same(WeaponCatalog.Get(WeaponId.RockBag).Part!.Visual, visual.Graphic);
        Assert.Equal(32f, visual.Scale);
        Assert.Equal(Vector2f.UnitX, Vector2f.Normalize(visual.LocalToWorld.XAxis));

        shots.Clear();
        var raw = shots.Launch(Vector2f.Zero, direction, first.Size, 1, 1);
        Assert.Same(first, raw);
        Assert.Equal(default, raw.ProjectileId);
        Assert.Equal(1, raw.Scale);
        views.Update(shots.Flying, true);
        Assert.False(visual.IsVisible);
    }

    [Fact]
    public void ReplacingTheSwordPartKeepsItsAttackCollider()
    {
        var sword = WeaponCatalog.Get(WeaponId.Sword);
        var reskinned = sword with { Part = WeaponCatalog.Get(WeaponId.Hammer).Part };
        var held = reskinned.InHand(sword.Rig.RightHand);
        Assert.Equal(sword.Rules.Colliders, Assert.Single(held.Pieces).Colliders);
    }

    [Fact]
    public void ReplacingTheSpearGraphicCannotMoveTheReleasePoint()
    {
        var weapon = WeaponCatalog.Get(WeaponId.ThrowingSpears);
        var spear = weapon.Part!;
        var replacement = WeaponCatalog.Get(WeaponId.RockBag).Part!;
        Assert.NotEqual(spear.Bounds().Center, replacement.Bounds().Center);
        var reskinned = weapon with { Part = replacement };
        Assert.Equal(new Vector2f(.1975f, 0), weapon.Rules.LaunchOffset);
        Assert.Equal(weapon.Rules.LaunchOffset, reskinned.Rules.LaunchOffset);
        Assert.Equal(weapon.Rules.LaunchOffset * 2, reskinned.InHand(weapon.Rig.RightHand, 2).LaunchPoint);
        var unanchored = weapon.Rules with { LaunchPoint = null };
        Assert.Throws<InvalidDataException>(unanchored.Validate);
    }

    private sealed class RecordingSink : ISoundEffectSink2D<SoundEffect>
    {
        public List<Voice> Voices { get; } = [];
        public List<(SoundEffect Effect, Vector2f Position)> Played { get; } = [];
        public void Play(SoundEffect effect) => Played.Add((effect, Vector2f.Zero));
        public void PlayAt(SoundEffect effect, Vector2f position) => Played.Add((effect, position));
        public SoundEffectVoice2D BeginAt(SoundEffect effect, Vector2f position, float initialVolumeScale = 1f)
        {
            var voice = new Voice();
            voice.SetPosition(position);
            Voices.Add(voice);
            return new SoundEffectVoice2D(voice);
        }
    }

    private sealed class Voice : ISoundEffectVoice2D
    {
        public bool IsPlaying { get; private set; } = true;
        public Vector2f Position { get; private set; }
        public void SetPosition(Vector2f position) => Position = position;
        public void SetVolumeScale(float volume, float seconds)
        {
        }
        public void Stop(float seconds) => IsPlaying = false;
    }
}
