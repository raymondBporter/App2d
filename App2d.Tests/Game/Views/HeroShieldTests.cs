using App2d.Cast.Skeletons;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Collision;
using App2d.Core.Geometry.Shapes;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Core.Tiles;
using App2d.Simulation.Level;
using App2d.Simulation.Player;
using App2d.Tests.Game.Simulation;
using App2d.Views.Hero;

namespace App2d.Tests.Game.Views;

public sealed class HeroShieldTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(true, -1)]
    [InlineData(false, 1)]
    [InlineData(false, -1)]
    public void RenderedShieldRimMatchesGuardAndBashAcrossHandActions(bool left, int facing)
    {
        var traversal = Traversal.ForBody(new(26, 72));
        var map = TestLevels.Map();
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        using var world = new World(new(traversal, map, [new(1, ThingKind.PlayerSpawn, "Start", true, new(100, 36))]));
        var scene = new Scene2D();
        using var view = new HeroView(scene, new(Roster.Hero), traversal) { Arsenal = world.Arsenal };
        var visual = Assert.Single(scene.OfType<CharacterVisual2D>());
        var wardrobe = view.Wardrobe;
        if (left) Assert.True(wardrobe.SwapEquipped(WardrobeSlot.LeftWeapon, WardrobeSlot.RightWeapon));
        var shieldCell = wardrobe.Inventory.ToList().FindIndex(item => item?.Weapon?.Kind == WeaponId.ScavengedShell);
        Assert.True(wardrobe.Equip(shieldCell, left ? WardrobeSlot.LeftWeapon : WardrobeSlot.RightWeapon));
        world.Player.Face(facing);
        world.Arsenal.EquipWeapons(wardrobe.Weapons);

        var part = WeaponCatalog.Get(WeaponId.ScavengedShell).Part!;
        var colliders = part.EffectiveColliders();
        var guard = colliders.Single(c => c.Use == ColliderUse.Guard);
        var bash = colliders.Single(c => c.Use == ColliderUse.Attack);
        var shieldHand = left ? WeaponHand.Left : WeaponHand.Right;
        var swordHand = left ? WeaponHand.Right : WeaponHand.Left;
        var guardMount = left ? PersonSkeleton.LeftGrip : PersonSkeleton.RightGrip;

        view.ApplyState(world.Player.CaptureState(), world.Tick);
        AssertRim(world.Arsenal.ActiveGuard!, guard);
        for (var tick = 0; tick < 8; tick++) Step();
        AssertRim(world.Arsenal.ActiveGuard!, guard);

        // Once the idle pose and history have warmed up, sampling a carried shield reuses their storage.
        for (var tick = 0; tick < 160; tick++) Step();
        var quiet = 0;
        for (var tick = 0; tick < 120; tick++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            Step();
            if (before == GC.GetAllocatedBytesForCurrentThread()) quiet++;
        }
        Assert.True(quiet >= 102, $"Only {quiet} of 120 quiet shield ticks and frames allocated nothing.");

        // Walking keeps the shield raised on the front side of the body in either hand.
        for (var tick = 0; tick < 20; tick++) Step(new PlayerCommand { MoveX = facing });
        AssertRim(world.Arsenal.ActiveGuard!, guard, mustFaceFront: true);

        world.Arsenal.UseWeapon(swordHand, facing);
        do
        {
            Step();
            AssertRim(world.Arsenal.ActiveGuard!, guard, mustFaceFront: true);
        } while (world.Arsenal.IsMeleeAttackActive);

        // Chaining or starting an attack clears any active shield-pose hitstop from an earlier blow.
        world.Arsenal.Shield!.PresentContact(
            new(new(999), App2d.Simulation.Combat.Faction.Enemy, world.Player.Position, false)
            {
                Contact = new(world.Player.Id, 1, world.Player.Position, new(facing, 0), App2d.Simulation.Combat.ImpactKind.Sword)
            },
            world.Player.Id);
        world.Arsenal.UseWeapon(swordHand, facing);
        Step();
        Assert.Equal("player-sword-backhand", world.Arsenal.Shield.Body.Frame.PropClip.Name);
        do { Step(); } while (world.Arsenal.IsMeleeAttackActive);

        world.Arsenal.UseWeapon(shieldHand, facing);
        var liveTicks = 0;
        do
        {
            Step();
            if (!world.Arsenal.IsMeleeAttackActive) break;
            Assert.Null(world.Arsenal.ActiveGuard);
            // Throughout the entire bash (brace, punch, and settle), the shield stays out in front of the body.
            var bashRim = Assert.Single(visual.Drawn.OfType<MountedShape>(), p => p.Name == guard.Name);
            Assert.True(visual.Pose!.MountPoint(bashRim.Mount, default).X > 0.1f);
            if (world.Arsenal.GetActiveAttackHitboxes().SingleOrDefault() is { } hitbox)
            {
                AssertRim(hitbox, bash, mustFaceFront: true);
                liveTicks++;
            }
        } while (world.Arsenal.IsMeleeAttackActive);
        Assert.True(liveTicks > 1);
        AssertRim(world.Arsenal.ActiveGuard!, guard);

        // Drop the cached guard even when health changes before the next equipment tick.
        var raised = world.Arsenal.ActiveGuard!;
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
            view.ApplyState(world.Player.CaptureState(), world.Tick);
            view.Advance(World.TickSeconds * .5f);
        }

        void AssertRim(Collider2D collider, ResolvedPartCollider local, bool mustFaceFront = false)
        {
            Assert.NotNull(collider);
            Assert.True(collider.IsEnabled);
            Assert.Same(local.Shape, collider.Shape);
            var rim = Assert.Single(visual.Drawn.OfType<MountedShape>(), p => p.Name == guard.Name);
            Assert.Equal(guardMount, rim.Mount);
            var posed = visual.Pose!.Posed;
            var rimLayer = posed.MountLayer(rim.Mount) + rim.Layer;
            var handMount = left ? PersonSkeleton.LeftHandArt : PersonSkeleton.RightHandArt;
            var gauntlet = Assert.Single(visual.Drawn.OfType<MountedShape>(), p => p.Mount == handMount && p.Name == "plate-gauntlet");
            var cuirass = Assert.Single(visual.Drawn.OfType<MountedShape>(), p => p.Name == "plate-cuirass");
            var leftCuisse = Assert.Single(visual.Drawn.OfType<MountedShape>(), p => p.Mount == PersonSkeleton.LeftThighArt && p.Name == "plate-cuisse");
            var leftGreave = Assert.Single(visual.Drawn.OfType<MountedShape>(), p => p.Mount == PersonSkeleton.LeftShinArt && p.Name == "plate-greave");
            // Smaller layer values draw closer to the camera: the shield sits over its holding arm, torso, and both legs.
            Assert.True(rimLayer < posed.MountLayer(gauntlet.Mount) + gauntlet.Layer);
            Assert.True(rimLayer < posed.MountLayer(cuirass.Mount) + cuirass.Layer);
            Assert.True(rimLayer < posed.MountLayer(leftCuisse.Mount) + leftCuisse.Layer);
            Assert.True(rimLayer < posed.MountLayer(leftGreave.Mount) + leftGreave.Layer);
            if (mustFaceFront)
            {
                Assert.True((collider.Position.X - world.Player.Position.X) * facing > 0);
            }
            var vertices = Assert.IsType<SimplePolygon2D>(rim.Shape).Vertices;
            foreach (var vertex in vertices)
            {
                var model = visual.Pose!.MountPoint(rim.Mount, vertex + local.Offset);
                var shown = visual.Position + new Vector2f(model.X * facing, model.Y) * visual.Scale;
                var hit = collider.Pose.TransformPoint(vertex);
                Assert.InRange((shown - hit).Length(), 0, .001f);
            }
        }
    }
}
