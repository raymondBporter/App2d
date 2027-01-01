using App2d.Core.Characters;
using App2d.Core.Geometry.Bounds;
using App2d.Core.Geometry.Primitives.Operations;
using App2d.Core.Library.Actors.Snakes;
using App2d.Core.Tiles;
using App2d.Simulation.Combat;
using App2d.Simulation.Level;
using App2d.Simulation.Player;

namespace App2d.Tests.Game.Simulation;

public sealed class RatAndSnakeTests
{
    private static World Arena(EnemyType type, int distance, int seed)
    {
        var map = TestLevels.Map();
        var height = WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(type.Character.Movement).Size.Y);
        map.Fill((_, y) => y == 19 ? TileKind2D.Solid : TileKind2D.Empty);
        return new(new(TestLevels.Body(), map, [
            new(100, ThingKind.PlayerSpawn, "Hero", true, new(0, 28)),
            new(seed, ThingKind.Enemy, null, true, new(distance, height / 2)) { Enemy = type },
        ]) { PlayerMaximumHealth = Roster.HeroHealth });
    }

    [Fact]
    public void RatmanKeepsHisWeaponAndLeatherBetweenLoads()
    {
        var weapons = new HashSet<string>();
        var kits = new HashSet<string>();
        for (var seed = 1; seed <= 20; seed++)
        {
            var actor = Roster.Ratman.Loadout!(seed).Character;
            var armor = actor.Body.Where(p => p.Name.StartsWith("armor/", StringComparison.Ordinal)).ToArray();
            Assert.InRange(armor.Length, 1, 4);
            Assert.Single(armor, p => p.Name.EndsWith("-cuirass", StringComparison.Ordinal));
            Assert.All(armor, p => Assert.True(p.Name.StartsWith("armor/leather-", StringComparison.Ordinal) ||
                p.Name.StartsWith("armor/studded-leather-", StringComparison.Ordinal)));
            Assert.Single(actor.Body, p => p.Name == "head");
            Assert.Single(actor.Body, p => p.Name == "tail");
            var held = Assert.Single(actor.Worn, w => w.Name == "weapon");
            var weapon = WeaponCatalog.All.Single(item => item.Rules.Colliders == held.Pieces.Single().Colliders).Id;
            weapons.Add(weapon);
            kits.Add(string.Join(",", armor.Select(p => p.Name)));
            var again = Roster.Ratman.Loadout(seed).Character;
            Assert.Equal(actor.Body.Select(p => (p.Name, p.Mount)), again.Body.Select(p => (p.Name, p.Mount)));
            Assert.Equal(held.Pieces.Single().Colliders, again.Worn.Single(w => w.Name == "weapon").Pieces.Single().Colliders);
        }
        Assert.True(weapons.SetEquals(["spear", "sword"]));
        Assert.True(kits.Count > 1);
    }

    [Fact]
    public void LizardmanRollsRingmailScrapArmorAndWeaponsAndHitsThePlayer()
    {
        var weapons = new HashSet<string>();
        var kits = new HashSet<string>();
        for (var seed = 1; seed <= 30; seed++)
        {
            var actor = Roster.Lizardman.Loadout!(seed).Character;
            var armor = actor.Body.Where(p => p.Name.StartsWith("armor/", StringComparison.Ordinal)).ToArray();
            Assert.InRange(armor.Length, 1, 3);
            Assert.All(armor, p => Assert.StartsWith("armor/ringmail-", p.Name, StringComparison.Ordinal));
            Assert.Single(actor.Body, p => p.Name == "head");
            Assert.Single(actor.Body, p => p.Name == "tail");
            var held = Assert.Single(actor.Worn, w => w.Name == "weapon");
            var weapon = WeaponCatalog.All.Single(item => item.Rules.Colliders == held.Pieces.Single().Colliders).Id;
            weapons.Add(weapon);
            kits.Add(string.Join(",", armor.Select(p => p.Name)));
        }
        Assert.True(weapons.Count >= 3);
        Assert.True(kits.Count > 1);

        using var world = Arena(Roster.Lizardman, 180, seed: 3);
        for (var tick = 0; tick < 240 && world.Player.Health.Current == Roster.HeroHealth; tick++) world.Step(default);
        Assert.True(world.Player.Health.Current < Roster.HeroHealth);
    }

    [Theory]
    [InlineData(1, 180)]
    [InlineData(2, -180)]
    public void RatmanClosesAndHitsWithEitherWeapon(int seed, int distance)
    {
        using var world = Arena(Roster.Ratman, distance, seed);
        for (var tick = 0; tick < 240 && world.Player.Health.Current == Roster.HeroHealth; tick++) world.Step(default);
        Assert.True(world.Player.Health.Current < Roster.HeroHealth);
    }

    [Fact]
    public void StandingSwordSwingReachesTheRat()
    {
        using var world = Arena(Roster.GiantRat, 48, 35);
        var rat = Assert.Single(world.Level.Enemies.All);
        world.Step(new() { LeftWeaponHeld = true });
        for (var tick = 0; tick < 30; tick++) world.Step(default);
        Assert.True(rat.Health.Current < rat.Health.Maximum);
    }

    [Fact]
    public void BlockingAVenomousBitePreventsPoison()
    {
        using var world = Arena(Roster.GiantSnake, 165, 35);
        world.Arsenal.EquipWeapons(new(WeaponId.RoundShield, WeaponId.Sword));
        var blocks = 0;
        world.Player.Blocked += _ => blocks++;
        for (var tick = 0; tick < 200 && blocks == 0; tick++) world.Step(new() { LeftWeaponHeld = true });
        Assert.Equal(1, blocks);
        Assert.Equal(Roster.HeroHealth, world.Player.Health.Current);
        Assert.Empty(world.Combat.Statuses.Active);
    }

    [Theory]
    [InlineData(true, -50)]
    [InlineData(true, 42)]
    [InlineData(true, 150)]
    [InlineData(false, -80)]
    [InlineData(false, 34)]
    [InlineData(false, 160)]
    public void WarnsThenBitesOnce(bool rat, int distance)
    {
        using var world = Arena(rat ? Roster.GiantRat : Roster.GiantSnake, distance, 35);
        var enemy = Assert.Single(world.Level.Enemies.All);
        var warned = false;
        var struck = false;
        var jaw = enemy.Colliders.Find("jaw", Layers.AttackRole)!;
        for (var i = 0; i < 200; i++)
        {
            world.Step(default);
            foreach (var cue in world.Events.OfType<EnemyCue>())
            {
                if (cue.Cue != (rat ? "rat-squeak" : "snake-hiss")) continue;
                Assert.False(jaw.Enabled);
                warned = true;
            }
            if (jaw.Enabled)
            {
                Assert.True(warned);
                struck = true;
            }
            else if (struck) break;
        }
        Assert.True(struck);
        Assert.Equal(Roster.HeroHealth - (rat ? 1 : 2), world.Player.Health.Current);
        Assert.Equal(!rat, world.Combat.Statuses.Has(world.Player.Id, StatusEffectKind.Poison));
    }

    [Theory]
    [InlineData(146, 12)] // Rolls 0 and 1 are greater poison.
    [InlineData(35, 12)]
    [InlineData(58, 8)]  // Rolls 2 through 19 are ordinary poison.
    [InlineData(43, 8)]
    [InlineData(66, 0)]  // Rolls 20 through 99 are dry bites.
    [InlineData(12, 0)]
    public void BiteRollsOnceAndVenomOutlastsTheSnake(int seed, int total)
    {
        using var world = Arena(Roster.GiantSnake, 65, seed);
        var snake = Assert.Single(world.Level.Enemies.All);
        for (var i = 0; i < 55 && world.Player.Health.Current == Roster.HeroHealth; i++)
        {
            world.Step(default);
            Assert.DoesNotContain(world.Events, e => e is PoisonCast);
        }
        var hp = Roster.HeroHealth - 2;
        Assert.Equal(hp, world.Player.Health.Current);
        Assert.Null(snake.Magic);
        if (total == 0)
        {
            Assert.Empty(world.Combat.Statuses.Active);
            return;
        }
        var status = Assert.IsType<PoisonStatusEffect>(Assert.Single(world.Combat.Statuses.Active));
        Assert.Equal(snake.Id, status.Source);
        Assert.Equal(world.Player.Id, status.TargetId);
        snake.TakeDamage(snake.Health.Maximum, default);
        var ticks = 0;
        var interval = (int)MathF.Round(world.Setup.Spells.PoisonTickIntervalSeconds / World.TickSeconds);
        for (var i = 1; i <= 9 * interval; i++)
        {
            world.Step(default);
            if (!world.Events.Any(e => e is StatusEffectTicked)) continue;
            ticks++;
            Assert.InRange(i, ticks * interval - 1, ticks * interval + 1);
            Assert.Equal(hp - total * ticks / 8, world.Player.Health.Current);
        }
        Assert.Equal(8, ticks);
        Assert.Empty(world.Combat.Statuses.Active);
    }

    [Fact]
    public void SlitherTravelsDownTheSpineAndTheStrikeUncoils()
    {
        var rig = SnakeSkeleton.Skeleton;
        var start = CharacterPose.Sample(rig, SnakeClips.Slither, 0);
        var later = CharacterPose.Sample(rig, SnakeClips.Slither, .2f);
        Assert.Equal(start.Layers[12], later.Layers[10], 3);
        Assert.True(later.World[10].Translation.Y > start.World[10].Translation.Y);
        var raised = CharacterPose.Sample(rig, SnakeClips.Bite, .4f);
        var extended = CharacterPose.Sample(rig, SnakeClips.Bite, .6f);
        Assert.True(raised.World[(int)SnakeSkeleton.Head].Translation.Y > 1.5f);
        Assert.True(extended.World[(int)SnakeSkeleton.Head].Translation.X > 1.4f);
        Assert.Equal(raised.World[8], extended.World[8]);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    public void GiantSnakeConformsToSlopesWithoutSlidingOrStickingOut(int slopeWidth)
    {
        const float tile = 32f;
        const int rampStart = 22;
        const int steps = 4;
        var map = new EditableTileMap2D(rampStart + slopeWidth * steps + 12, 20, tile, 32);
        map.Fill((column, row) =>
        {
            if (row < 2) return TileKind2D.Solid;
            if (column < rampStart) return TileKind2D.Empty;
            var slopeColumn = column - rampStart;
            var step = slopeColumn / slopeWidth;
            if (step < steps)
            {
                var slopeRow = 2 + step;
                return row < slopeRow ? TileKind2D.Solid : row == slopeRow ? TileKind2D.SlopeUp : TileKind2D.Empty;
            }
            return row < 2 + steps ? TileKind2D.Solid : TileKind2D.Empty;
        });

        float SurfaceY(float worldX) =>
            2 * tile + Math.Clamp((worldX - rampStart * tile) / slopeWidth, 0f, steps * tile);

        var snakeX = (rampStart + slopeWidth * 2f) * tile;
        var snakeHeight = WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(Roster.GiantSnake.Character.Movement).Size.Y);
        var halfWidth = WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(Roster.GiantSnake.Character.Movement).Size.X) / 2f;
        var startY = SurfaceY(snakeX + halfWidth) + snakeHeight / 2f;

        // Place the player beyond pursuit range (> 14 authored units = 560px) while keeping the snake's chunk loaded.
        using var world = new World(new(LevelFiles.HeroTraversal(), map,
        [
            new(1, ThingKind.PlayerSpawn, "Hero", true, new(2 * tile, 2 * tile + 36f)),
            new(2, ThingKind.Enemy, "Snake", true, new(snakeX, startY)) { Enemy = Roster.GiantSnake },
        ]));

        var snake = Assert.Single(world.Level.Enemies.All);
        for (var tick = 0; tick < 30; tick++) world.Step(default);
        Assert.True(snake.IsEnabled);
        var settledX = snake.Position.X;
        for (var tick = 0; tick < 90; tick++) world.Step(default);
        Assert.True(snake.IsEnabled);

        // Does not slide downhill while idle on the slope.
        Assert.InRange(MathF.Abs(snake.Position.X - settledX), 0f, 1.5f);

        // Every ground-hugging body segment (0..13) rests along the actual slope contour instead of sticking out horizontally.
        var scale = WorldUnits.WorldUnitsPerAuthoredUnit;
        for (var i = 0; i <= 13; i++)
        {
            var jointWorld = snake.Pose.Place(snake.Pose.World[i].Translation) * scale;
            var radiusWorld = SnakeSkeleton.Radius(i) * scale;
            var groundY = SurfaceY(jointWorld.X);
            var clearance = (jointWorld.Y - radiusWorld) - groundY;
            Assert.InRange(clearance, -4f, 12f);
        }
    }

    [Fact]
    public void GiantSnakeSlithersUpAndDownASlopeToReachThePlayer()
    {
        const float tile = 32f;
        const int rampStart = 6;
        const int slopeWidth = 2;
        const int steps = 4;
        var map = new EditableTileMap2D(rampStart + slopeWidth * steps + 12, 20, tile, 8);
        map.Fill((column, row) =>
        {
            if (row < 2) return TileKind2D.Solid;
            if (column < rampStart) return TileKind2D.Empty;
            var slopeColumn = column - rampStart;
            var step = slopeColumn / slopeWidth;
            if (step < steps)
            {
                var slopeRow = 2 + step;
                return row < slopeRow ? TileKind2D.Solid : row == slopeRow ? TileKind2D.SlopeUp : TileKind2D.Empty;
            }
            return row < 2 + steps ? TileKind2D.Solid : TileKind2D.Empty;
        });

        var snakeHeight = WorldUnits.AuthoredToWorld(ShapeBounds2D.Calculate(Roster.GiantSnake.Character.Movement).Size.Y);
        var playerX = (rampStart + slopeWidth * steps + 1) * tile;
        var playerY = (2 + steps) * tile + 36f;

        // Snake starts at the foot of the ramp and slithers UP the entire slope toward the player at the top.
        using var world = new World(new(LevelFiles.HeroTraversal(), map,
        [
            new(1, ThingKind.PlayerSpawn, "Hero", true, new(playerX, playerY)),
            new(2, ThingKind.Enemy, "Snake", true, new((rampStart - 1) * tile, 2 * tile + snakeHeight / 2f)) { Enemy = Roster.GiantSnake },
        ]));

        var snake = Assert.Single(world.Level.Enemies.All);
        var startX = snake.Position.X;
        var startY = snake.Position.Y;
        for (var tick = 0; tick < 240; tick++) world.Step(default);

        Assert.True(snake.Position.X > startX + 120f, $"Snake should climb the slope (moved {snake.Position.X - startX:F1}px).");
        Assert.True(snake.Position.Y > startY + 60f, $"Snake should gain elevation (rose {snake.Position.Y - startY:F1}px).");
    }
}
