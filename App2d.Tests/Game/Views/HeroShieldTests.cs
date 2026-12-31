using App2d.Animation;
using App2d.Cast.Clips;
using App2d.Cast.Skeletons;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Primitives;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using App2d.Tests.Characters;
using App2d.Tests.Game.Simulation;
using App2d.Views.Hero;

namespace App2d.Tests.Game.Views;

public sealed class HeroShieldTests
{
    [Fact]
    public void EitherEquippedShieldCanGuardAndSwitchingHandsRetiresThePreviousRim()
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(TestLevels.Body(), map, [new(1, ThingKind.PlayerSpawn, "Start", true, new(0, 28))]));
        world.Arsenal.EquipWeapons(new(WeaponId.Buckler, WeaponId.TowerShield));
        foreach (var left in new[] { false, true, false })
        {
            var command = new PlayerCommand { LeftWeaponHeld = left, RightWeaponHeld = !left };
            for (var i = 0; i < 90; i++) world.Step(command);
            var weapon = left ? WeaponId.Buckler : WeaponId.TowerShield;
            Assert.Equal(weapon, world.Arsenal.GuardWeapon);
            Assert.Same(WeaponCatalog.Rules(weapon).Shield!.Value.Shape, world.Arsenal.ActiveGuard!.Shape);
            var pose = world.Arsenal.Director.GameplayPose;
            var rest = left ? MathF.PI - pose.MountTilt(PersonSkeleton.RightGrip) : pose.MountTilt(PersonSkeleton.LeftGrip);
            Assert.InRange(rest, .5f, 1.05f);
            world.Step(default);
            Assert.Null(world.Arsenal.ActiveGuard);
        }
    }

    [Fact]
    public void SwordHitstopDelaysOnlyTheDrawnPoseWhileTheGuardUsesLiveAnimation()
    {
        using var world = new World(new(TestLevels.Body(), TestLevels.Map(), []));
        var arsenal = world.Arsenal;
        var director = arsenal.Director;
        using var view = new HeroView(new Scene2D(), director);
        arsenal.SetShieldInput(new PlayerCommand { RightWeaponHeld = true }, true);
        arsenal.UseWeapon(WeaponHand.Left, 1);
        arsenal.UpdateAfterPhysics(.06f, 1);
        view.ApplyState(world.Player.CaptureState());
        view.Presentation.PresentContact(new(new(999), App2d.Simulation.Combat.Faction.Enemy, default, false)
        {
            Contact = new(world.Player.Id, default, new(1, 0), App2d.Simulation.Combat.ImpactKind.Sword)
        }, world.Player.Id);
        arsenal.UpdateAfterPhysics(.03f, 1);
        view.ApplyState(world.Player.CaptureState());
        Assert.Same(view.Presentation.Pose, view.Pose);
        Assert.NotSame(director.Animator.Pose, view.Pose);
        Assert.True(view.Presentation.Frame.PropSeconds < director.Animator.Frame.PropSeconds);
        Assert.Equal(.09, director.Animator.Frame.PropSeconds, 5);
        var guard = WeaponCatalog.Rules(WeaponId.RoundShield).Shield!.Value;
        var expected = CharacterCollider.OnMount(guard, PersonSkeleton.RightGrip).Place(director.Animator.Pose, director.Scale);
        Assert.Equal(expected, arsenal.ActiveGuard!.Pose);
        arsenal.UpdateAfterPhysics(Hitstop.Curve.Duration, 1);
        view.ApplyState(world.Player.CaptureState());
        Assert.Equal(director.Animator.Frame, view.Presentation.Frame);
        Assert.Equal(director.GameplayPose.MountPoint(PersonSkeleton.RightGrip, default), view.Pose!.MountPoint(PersonSkeleton.RightGrip, default));
    }

    [Fact]
    public void DrawingPreservesTheFaceKeyedByTheShieldBash()
    {
        var combat = new HeroCombat(Roster.Hero, new(26, 72));
        var director = new HeroDirector(new(Roster.Hero), combat.WorldUnitsPerModelUnit);
        var animator = director.Animator;
        using var view = new HeroView(new Scene2D(), director);
        var state = new PlayerState
        {
            HitPoints = 5,
            MaximumHitPoints = 5,
            Facing = 1,
            IsGrounded = true,
            Weapons = WeaponLoadout.Starting,
            Action = new(AttackKind.Melee, .15f, .38f, HeroCombat.ShieldBash, WeaponId.RoundShield)
        };
        director.Step(state, combat.Feet(state.Position), World.TickSeconds);
        Assert.Equal("angry", animator.Pose.AttachmentState(PersonFace.Slot));
        view.ApplyState(state);
        view.Advance(.02f);
        Assert.Equal("angry", view.Pose!.AttachmentState(PersonFace.Slot));
        Assert.Equal("angry", animator.Pose.AttachmentState(PersonFace.Slot));
    }

    [Fact]
    public void CelebrationAdvancesOnlyTheDrawnPoseAndRespawnReturnsToLivePlayback()
    {
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(Traversal.ForBody(new(26, 72)), map,
            [new(1, ThingKind.PlayerSpawn, "Start", true, new(100, 36))]));
        var director = world.Arsenal.Director;
        var animator = director.Animator;
        using var view = new HeroView(new Scene2D(), director);
        for (var i = 0; i < 10; i++) world.Step(default);
        view.ApplyState(world.Player.CaptureState());
        var live = animator.Frame;
        var clock = director.Clock;
        var grip = director.GameplayPose.MountFrame(PersonSkeleton.RightGrip);
        view.Presentation.Celebrate();
        view.Advance(.05f, paused: true);
        Assert.Equal(HeroMoves.Celebrate, view.Presentation.Frame.Key);
        var first = view.Presentation.Frame.Seconds;
        view.Advance(.05f, paused: true);
        Assert.True(view.Presentation.Frame.Seconds > first);
        Assert.Equal(live, animator.Frame);
        Assert.Equal(clock, director.Clock);
        Assert.Equal(grip, director.GameplayPose.MountFrame(PersonSkeleton.RightGrip));

        Assert.True(world.Player.TakeDamage(world.Player.Health.Current, default));
        Assert.Equal(HeroMoves.Death, animator.Frame.Key);
        for (var i = 0; i < 10; i++) world.Step(default);
        Assert.True(animator.Frame.Seconds > 0);
        for (var i = 0; i < 600 && !world.Player.IsAlive; i++) world.Step(default);
        Assert.True(world.Player.IsAlive);
        Assert.NotEqual(HeroMoves.Death, animator.Frame.Key);
        view.Reset();
        view.ApplyState(world.Player.CaptureState());
        Assert.Equal(animator.Frame, view.Presentation.Frame);
        Assert.Equal(animator.Pose.MountFrame(PersonSkeleton.RightGrip), view.Pose!.MountFrame(PersonSkeleton.RightGrip));
    }

    public static TheoryData<string, bool, int> ShieldPoses
    {
        get
        {
            var poses = new TheoryData<string, bool, int>();
            foreach (var id in new[] { "buckler", "round-shield", "heater-shield", "tower-shield" })
            {
                poses.Add(id, true, 1);
                poses.Add(id, true, -1);
                poses.Add(id, false, 1);
                poses.Add(id, false, -1);
            }
            return poses;
        }
    }

    [Theory]
    [MemberData(nameof(ShieldPoses))]
    public void RenderedShieldRimMatchesGuardAndBashAcrossHandActions(string id, bool left, int facing)
    {
        var traversal = Traversal.ForBody(new(26, 72));
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(traversal, map, [new(1, ThingKind.PlayerSpawn, "Start", true, new(100, 36))]));
        var scene = new Scene2D();
        using var view = new HeroView(scene, world.Arsenal.Director);
        var visual = Assert.Single(scene.OfType<CharacterVisual2D>(), drawing => drawing.Swoosh is not null); // The other is a rider's far leg.
        var wardrobe = view.Wardrobe;
        TestArmor.EquipSet(wardrobe, "plate");
        if (id != WeaponId.RoundShield.Id)
        {
            var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == id);
            Assert.True(wardrobe.Equipment.Equip(cell, EquipmentSlot.RightWeapon));
        }
        if (left) Assert.True(wardrobe.Equipment.SwapEquipped(EquipmentSlot.LeftWeapon, EquipmentSlot.RightWeapon));
        world.Player.Face(facing);
        world.Arsenal.EquipWeapons(wardrobe.Equipment.Weapons);

        var part = WeaponCatalog.Get(id).Part!;
        var colliders = part.Colliders;
        var guard = colliders.Single(c => c.Collision.Overlaps(Layers.GuardRole));
        var bash = colliders.Single(c => c.Collision.Overlaps(Layers.AttackRole));
        var guardMount = left ? PersonSkeleton.LeftGrip : PersonSkeleton.RightGrip;
        var holdShield = left ? new PlayerCommand { LeftWeaponHeld = true } : new PlayerCommand { RightWeaponHeld = true };
        var holdShieldAndSwingSword = new PlayerCommand { LeftWeaponHeld = true, RightWeaponHeld = true };
        var probeMesh = new LayeredMesh();

        float PaintedLayer(Attachment piece, PosedSkeleton2D posed)
        {
            probeMesh.Clear();
            piece.Paint(probeMesh, posed);
            return probeMesh.Vertices[0].Layer;
        }

        // At rest (no button down), the 3D shield rests angled at the hero's side with no active guard collider.
        Step();
        Assert.Null(world.Arsenal.ActiveGuard);
        Assert.False(world.Player.CaptureState().IsGuarding);
        var restTilt = visual.Pose!.MountTilt(guardMount);
        Assert.InRange(left ? restTilt : MathF.PI - restTilt, 0.50f, 1.05f);
        var face = -visual.Pose.MountFrame(guardMount).ZAxis;
        Assert.True(face.X > 0);
        Assert.True(left ? face.Z < 0 : face.Z > 0);
        if (!left)
        {
            var restPosed = visual.Pose.Posed;
            var restShield = Assert.Single(visual.Drawn, p => p.Mount == guardMount);
            var restCuirass = Assert.Single(visual.Drawn, p => p.Name == "plate-cuirass");
            var restGauntlet = Assert.Single(visual.Drawn, p => p.Mount == PersonSkeleton.RightHandArt && p.Name == "plate-gauntlet");
            var restShieldLayer = PaintedLayer(restShield, restPosed);
            // On the far arm at rest, the shield sits over the far hand holding it while tucked behind the torso.
            Assert.True(restShieldLayer < PaintedLayer(restGauntlet, restPosed));
            Assert.True(restShieldLayer > PaintedLayer(restCuirass, restPosed));
        }
        for (var tick = 0; tick < 20; tick++) Step(new PlayerCommand { MoveX = facing });
        var fullRunSpeed = MathF.Abs(world.Player.Body.LinearVelocity.X);
        Assert.True(fullRunSpeed > 350f);
        for (var tick = 0; tick < 25; tick++) Step();

        // Pressing and holding the shield button shoves the shield out in a punch, then holds it out in front as a blocker.
        var liveBashTicks = 0;
        Step(holdShield);
        do
        {
            if (world.Arsenal.GetActiveAttackHitboxes().SingleOrDefault() is { } hitbox)
            {
                AssertRim(hitbox, bash, mustFaceFront: true);
                AssertRim(world.Arsenal.ActiveGuard!, guard, mustFaceFront: true);
                liveBashTicks++;
            }
            Step(holdShield);
        } while (world.Arsenal.IsMeleeAttackActive);
        Assert.True(liveBashTicks > 1);
        Assert.True(world.Player.CaptureState().IsGuarding);
        AssertRim(world.Arsenal.ActiveGuard!, guard, mustFaceFront: true);

        // Once the held-guard pose and history have warmed up, sampling allocates nothing.
        for (var tick = 0; tick < 160; tick++) Step(holdShield);
        var quiet = 0;
        for (var tick = 0; tick < 120; tick++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            Step(holdShield);
            if (before == GC.GetAllocatedBytesForCurrentThread()) quiet++;
        }
        Assert.True(quiet >= 102, $"Only {quiet} of 120 quiet shield ticks and frames allocated nothing.");

        // Holding guard slows movement and strafe-locks facing even while backpedaling away from an enemy.
        for (var tick = 0; tick < 25; tick++) Step(holdShield with { MoveX = -facing });
        var guardedSpeed = MathF.Abs(world.Player.Body.LinearVelocity.X);
        Assert.Equal(facing, (int)world.Player.Facing);
        Assert.InRange(guardedSpeed, 100f, fullRunSpeed * 0.55f);
        AssertRim(world.Arsenal.ActiveGuard!, guard, mustFaceFront: true);

        // Swinging the other hand's sword while holding guard keeps the shield raised in front.
        Step(holdShieldAndSwingSword);
        do
        {
            AssertRim(world.Arsenal.ActiveGuard!, guard, mustFaceFront: true);
            Step(holdShield);
        } while (world.Arsenal.IsMeleeAttackActive);

        // Chaining a second sword swing clears any active shield-pose hitstop from an earlier blow.
        view.Presentation.PresentContact(
            new(new(999), App2d.Simulation.Combat.Faction.Enemy, world.Player.Position, false)
            {
                Contact = new(world.Player.Id, world.Player.Position, new(facing, 0), App2d.Simulation.Combat.ImpactKind.Sword)
            },
            world.Player.Id);
        Step(holdShieldAndSwingSword);
        Assert.Equal(HumanoidClips.BackhandSlash.Name, world.Arsenal.Director.Animator.Frame.PropClip.Name);
        Assert.Equal(world.Arsenal.Director.Animator.Frame, view.Presentation.Frame);
        do { Step(holdShield); } while (world.Arsenal.IsMeleeAttackActive);

        // Releasing the shield button immediately drops guard and returns the shield to rest.
        Step();
        Assert.Null(world.Arsenal.ActiveGuard);
        Assert.False(world.Player.CaptureState().IsGuarding);

        // A quick tap pushes out to bash and drops guard again once the push finishes.
        Step(holdShield);
        var tapBashTicks = 0;
        do
        {
            Step();
            if (world.Arsenal.GetActiveAttackHitboxes().SingleOrDefault() is { } hitbox)
            {
                AssertRim(hitbox, bash, mustFaceFront: true);
                tapBashTicks++;
            }
        } while (world.Arsenal.IsMeleeAttackActive);
        Assert.True(tapBashTicks > 1);
        Assert.Null(world.Arsenal.ActiveGuard);

        // Re-hold guard, then verify health depletion drops the cached guard immediately.
        Step(holdShield);
        do { Step(holdShield); } while (world.Arsenal.IsMeleeAttackActive);
        var raised = world.Arsenal.ActiveGuard!;
        Assert.NotNull(raised);
        if (left)
        {
            Assert.True(world.Player.TakeDamage(world.Player.Health.Current, default));
        }
        else
        {
            world.Player.Health.Damage(world.Player.Health.Current);
            world.Arsenal.UpdateAfterPhysics(0, facing);
        }
        Assert.False(raised.IsEnabled);
        Assert.Null(world.Arsenal.ActiveGuard);
        world.Arsenal.UpdateAfterPhysics(0, facing);
        Assert.Null(world.Arsenal.ActiveGuard);

        void Step(PlayerCommand command = default)
        {
            world.Step(command);
            view.ApplyState(world.Player.CaptureState());
            view.Advance(World.TickSeconds * .5f);
        }

        void AssertRim(Collider2D collider, PartCollider local, bool mustFaceFront = false)
        {
            Assert.NotNull(collider);
            Assert.True(collider.IsEnabled);
            Assert.Same(local.Shape, collider.Shape);
            var shield = Assert.Single(visual.Drawn, p => p.Mount == guardMount);
            Assert.InRange(visual.Pose!.MountTilt(guardMount), 1.10f, MathF.PI - 1.10f);
            Assert.True(visual.Pose.MountFrame(guardMount).ZAxis.X < 0);
            var posed = visual.Pose.Posed;
            var rimLayer = PaintedLayer(shield, posed);
            var handMount = left ? PersonSkeleton.LeftHandArt : PersonSkeleton.RightHandArt;
            var gauntlet = Assert.Single(visual.Drawn, p => p.Mount == handMount && p.Name == "plate-gauntlet");
            var cuirass = Assert.Single(visual.Drawn, p => p.Name == "plate-cuirass");
            var leftCuisse = Assert.Single(visual.Drawn, p => p.Mount == PersonSkeleton.LeftThighArt && p.Name == "plate-cuisse");
            var leftGreave = Assert.Single(visual.Drawn, p => p.Mount == PersonSkeleton.LeftShinArt && p.Name == "plate-greave");
            // Smaller layer values draw closer to the camera: while guarding or bashing, the shield sits over its holding arm, torso, and both legs.
            Assert.True(rimLayer < PaintedLayer(gauntlet, posed));
            Assert.True(rimLayer < PaintedLayer(cuirass, posed));
            Assert.True(rimLayer < PaintedLayer(leftCuisse, posed));
            Assert.True(rimLayer < PaintedLayer(leftGreave, posed));
            if (mustFaceFront)
            {
                Assert.True((collider.Position.X - world.Player.Position.X) * facing > 0);
            }
            var offsetShift = visual.Pose.MountFrame(guardMount).TransformDirection(new(local.Offset, 0)).XY;
            probeMesh.Clear();
            shield.Paint(probeMesh, posed);
            var projected = new List<Vector2f>(probeMesh.Count);
            foreach (var vertex in probeMesh.Vertices)
            {
                projected.Add(visual.LocalToWorld.TransformPoint(vertex.Position.XY + offsetShift));
            }
            var renderedBounds = Rect2f.FromPoints(projected);
            var polygon = Assert.IsType<ConvexPolygon2D>(collider.Shape);
            var hitPoints = new List<Vector2f>(polygon.Vertices.Length);
            foreach (var vertex in polygon.Vertices)
            {
                hitPoints.Add(collider.Pose.TransformPoint(vertex));
            }
            var hitBounds = Rect2f.FromPoints(hitPoints);
            Assert.InRange(MathF.Abs(renderedBounds.Min.X - hitBounds.Min.X), 0f, 2.5f);
            Assert.InRange(MathF.Abs(renderedBounds.Max.X - hitBounds.Max.X), 0f, 2.5f);
            Assert.InRange(MathF.Abs(renderedBounds.Min.Y - hitBounds.Min.Y), 0f, 2.5f);
            Assert.InRange(MathF.Abs(renderedBounds.Max.Y - hitBounds.Max.Y), 0f, 2.5f);
        }
    }
}
