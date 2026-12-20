using App2d.Animation;
using App2d.Cast.Skeletons;
using App2d.Core.Characters;
using App2d.Core.Characters.Attachments;
using App2d.Core.Input;
using App2d.Core.Rendering;
using App2d.Core.Rendering.Characters;
using App2d.Simulation.Equipment;
using App2d.Simulation.Player;
using App2d.Tests.Characters;
using App2d.Views.Hero;
using App2d.Views.Hud;
using Microsoft.Xna.Framework.Graphics;
using System.Runtime.InteropServices;
using Matrix = Microsoft.Xna.Framework.Matrix;

namespace App2d.Tests.Rendering;

[Collection("Graphics")]
public sealed class CharacterActorRenderingTests
{
    private static readonly Matrix Projection = LayeredMeshRenderer.Projection(128, 128, new(64), 1);

    [Fact]
    public void HeadgearSwapsKeepOpenFacesAndHideTheHair()
    {
        var wardrobe = new Wardrobe(new(Roster.Hero));
        var helmets = wardrobe.Items.Where(item => item.Headgear is not null).ToArray();
        var idle = wardrobe.Moves[HeroMoves.Idle];
        var climb = wardrobe.Moves[HeroMoves.Climb];
        var front = CharacterPose.Sample(wardrobe.Moves.Skeleton, idle, .4f).SetAttachmentState(PersonFace.Slot, PersonFace.Default);
        var back = CharacterPose.Sample(wardrobe.Moves.Skeleton, climb, .4f);
        Assert.True(back.SeenFromBehind);
        const int cellWidth = 168, height = 184, scale = 179;
        var width = cellWidth * helmets.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var drawn = new List<Attachment>();
        var scene = new LayeredMesh();
        using (graphics.Device.UseRenderTarget(target, new Color4b(27, 37, 54)))
        {
            for (var i = 0; i < helmets.Length; i++)
            {
                var helmet = helmets[i];
                var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), index => wardrobe.Inventory[index] == helmet);
                Assert.True(wardrobe.Equipment.Equip(cell));
                Assert.Same(helmet, wardrobe.Equipped(EquipmentSlot.Head));
                wardrobe.Dress(drawn, back, climb, .4f, WeaponId.None);
                Assert.Contains(drawn, p => p.Name == helmet.Id + "-back");
                Assert.DoesNotContain(drawn, p => p.Name == PersonFace.Slot);
                wardrobe.Dress(drawn, front, idle, .4f, WeaponId.None);
                var open = helmet.Id is "leather-cap" or "studded-leather-cap" or "chainmail-coif" or "helmet" or "norse-helmet";
                Assert.Equal(open, drawn.Any(p => p.Name == PersonFace.Slot));
                Assert.DoesNotContain(drawn, p => p.Name.Contains("hair", StringComparison.Ordinal));
                drawn.RemoveAll(p => p.Mount != PersonSkeleton.HeadArt);
                scene.Clear();
                AttachmentPainter.Paint(scene, front.Posed, CollectionsMarshal.AsSpan(drawn), .4f);
                var anchor = new Vector2f(i * cellWidth + cellWidth / 2, 87)
                    - front.MountPoint(PersonSkeleton.HeadArt, default) * new Vector2f(scale, -scale);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, scale), Matrix.Identity);
            }
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "headgear.png"));
        }
    }

    [Fact]
    public void AllArmorFinishesAreDistinctOnTheRunningHero()
    {
        const int cellWidth = 260, height = 340;
        var sets = ArmorSet.All;
        var width = cellWidth * sets.Length;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var wardrobe = new Wardrobe(new(Roster.Hero));
        Assert.True(wardrobe.Equipment.Unequip(EquipmentSlot.LeftWeapon));
        Assert.True(wardrobe.Equipment.Unequip(EquipmentSlot.RightWeapon));
        var clip = wardrobe.Moves[HeroMoves.Run];
        var time = clip.Duration * .23f;
        var pose = CharacterPose.Sample(wardrobe.Moves.Skeleton, clip, time);
        var drawn = new List<Attachment>();
        var scene = new LayeredMesh();
        using (graphics.Device.UseRenderTarget(target, new Color4b(27, 37, 54)))
        {
            for (var i = 0; i < sets.Length; i++)
            {
                if (sets[i].Head is null) wardrobe.Equipment.Unequip(EquipmentSlot.Head);
                TestArmor.EquipSet(wardrobe, sets[i].Id);
                wardrobe.Dress(drawn, pose, clip, time, WeaponId.None);
                scene.Clear();
                AttachmentPainter.Paint(scene, pose.Posed, CollectionsMarshal.AsSpan(drawn), time);
                var anchor = new Vector2f(i * cellWidth + 103, height - 32);
                renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, anchor, 135), Matrix.Identity);
            }
        }

        Assert.Equal(sets.Length, sets.Select(set => set.Fill).Distinct().Count());
        var pixels = new Color4b[cellWidth * height];
        for (var i = 0; i < sets.Length; i++)
        {
            target.GetData(0, new Microsoft.Xna.Framework.Rectangle(i * cellWidth, 0, cellWidth, height), pixels, 0, pixels.Length);
            Assert.Contains(ColorExtensions.FromHexRgb(sets[i].Fill), pixels);
            Assert.Contains(ColorExtensions.FromHexRgb(sets[i].Shadow), pixels);
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "armor-sets.png"));
        }
    }

    [Fact]
    public void EquippingATallHatKeepsThePaperDollTheSameSize()
    {
        const int width = 268, height = 400;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        var wardrobe = new Wardrobe(new(Roster.Hero));
        var equipment = new EquipmentScreen(wardrobe);
        Color4b[] Capture()
        {
            equipment.RenderPreview(graphics.Device, target);
            var pixels = new Color4b[width * height];
            target.GetData(pixels);
            return pixels;
        }

        try
        {
            TestArmor.EquipSet(wardrobe, "plate");
            var helmet = Capture();
            var hatCell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == "wizard-hat");
            Assert.True(wardrobe.Equipment.Equip(hatCell));
            var hat = Capture();

            var helmetTop = Array.FindIndex(helmet, pixel => pixel.A > 0) / width;
            var hatTop = Array.FindIndex(hat, pixel => pixel.A > 0) / width;
            Assert.InRange(hatTop, 1, helmetTop - 1);
            const int lowerBody = width * (height / 2);
            Assert.Equal(helmet[lowerBody..], hat[lowerBody..]);
        }
        finally
        {
            equipment.ReleaseDevice(null);
        }
    }

    [Fact]
    public void DressingAndPaintingTheRunningWizardAllocatesNothingOnceWarm()
    {
        var wardrobe = new Wardrobe(new(Roster.Hero));
        TestArmor.EquipSet(wardrobe, "plate");
        foreach (var id in new[] { "wizard-hat", "wizard-robe", "cape" })
        {
            var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), i => wardrobe.Inventory[i]?.Id == id);
            Assert.True(wardrobe.Equipment.Equip(cell));
        }

        var clip = wardrobe.Moves[HeroMoves.Run];
        var pose = CharacterPose.Rest(wardrobe.Moves.Skeleton);
        var mesh = new LayeredMesh { PixelsPerUnit = 120 };
        var drawn = new List<Attachment>();
        void Run()
        {
            for (var i = 0; i < 32; i++)
            {
                var t = clip.Duration * i / 32;
                pose.Resample(clip, t);
                wardrobe.Dress(drawn, pose, clip, t, WeaponId.None, new(i / 32f, 0));
                mesh.Clear();
                AttachmentPainter.Paint(mesh, pose.Posed, CollectionsMarshal.AsSpan(drawn), t);
            }
        }

        // Run with the other graphics tests so concurrent previews cannot evict the hero's cached meshes.
        Run();
        var least = long.MaxValue;
        for (var attempt = 0; attempt < 5 && least > 0; attempt++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            Run();
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.Equal(0, least);
    }

    [Fact]
    public void ControllerEquippedWizardClothingRendersInIdleAndMotion()
    {
        var wardrobe = new Wardrobe(new(Roster.Hero));
        TestArmor.EquipSet(wardrobe, "plate");
        var equipment = new EquipmentScreen(wardrobe);
        var now = 0d;
        void Pad(GamepadButton2D button)
        {
            equipment.UpdateGamepad(new(default, button, button, default), now += .02);
            equipment.UpdateGamepad(default, now += .02);
        }

        equipment.Toggle(usingGamepad: true);
        foreach (var (id, slot) in new[] { ("wizard-hat", EquipmentSlot.Head), ("wizard-robe", EquipmentSlot.Robe), ("cape", EquipmentSlot.Cape) })
        {
            var cell = Assert.Single(Enumerable.Range(0, wardrobe.Inventory.Count), index => wardrobe.Inventory[index]?.Id == id);
            for (var row = 0; row < cell / EquipmentState.Columns; row++) Pad(GamepadButton2D.DPadDown);
            for (var column = 0; column < cell % EquipmentState.Columns; column++) Pad(GamepadButton2D.DPadRight);
            Pad(GamepadButton2D.X);
            Assert.Equal(id, wardrobe.Equipped(slot)?.Id);
            equipment.Toggle(usingGamepad: true);
            equipment.Toggle(usingGamepad: true);
        }

        const int width = 990, height = 426;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh();
        var drawn = new List<Attachment>();
        var moves = wardrobe.Moves;
        void Draw(string role, float phase, float x, Vector2f airflow)
        {
            var clip = moves[role];
            var time = clip.Duration * phase;
            var pose = CharacterPose.Sample(moves.Skeleton, clip, time).SetAttachmentState(PersonFace.Slot, PersonFace.Default);
            wardrobe.Dress(drawn, pose, clip, time, WeaponId.None, airflow);
            scene.Clear();
            AttachmentPainter.Paint(scene, pose.Posed, CollectionsMarshal.AsSpan(drawn), time);
            renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, new(x, 367), 135), Matrix.Identity);
        }

        var background = new Color4b(27, 37, 54);
        using (graphics.Device.UseRenderTarget(target, background))
        {
            Draw(HeroMoves.Idle, .4f, 156, default);
            wardrobe.Equipment.Unequip(EquipmentSlot.RightWeapon);
            Draw(HeroMoves.Run, .23f, 495, new(.52f, 0));
            Draw(HeroMoves.Dash, .35f, 820, new(.97f, 0));
        }

        var pixels = new Color4b[width * height];
        target.GetData(pixels);
        for (var panel = 0; panel < 3; panel++)
        {
            var start = panel * (width / 3);
            var colors = Enumerable.Range(0, height).SelectMany(y => pixels.Skip(y * width + start).Take(width / 3)).ToArray();
            Assert.Contains(colors, color => color.R > color.G + 45 && color.R > color.B + 15); // Cape
            Assert.Contains(colors, color => color.G > color.R + 28 && color.B > color.R + 25); // Robe
            Assert.Contains(colors, color => color.B > color.G + 27 && color.R > color.G + 14); // Hat
        }
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, "wizard-outfit.png"));
        }

        Pad(GamepadButton2D.DPadLeft);
        for (var row = 0; row < 3; row++) Pad(GamepadButton2D.DPadDown);
        Pad(GamepadButton2D.X);
        Assert.Null(wardrobe.Equipped(EquipmentSlot.Cape));
        Assert.Contains(wardrobe.Inventory, item => item?.Id == "cape");
    }

    /// <summary>A puppet: a triangle centred on x at depth z. Smaller z is nearer the camera.</summary>
    private static LayeredMesh Puppet(float x, float z, Color4b color)
    {
        var drawing = new LayeredMesh();
        drawing.Triangle(new(x - 12, -12, z), new(x + 12, -12, z), new(x, 12, z), color);
        return drawing;
    }

    [Fact]
    public void DrawActorLayersEachActorAgainstItselfOnly()
    {
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, 128, 128, DepthFormat.Depth24, 0);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        using (graphics.Device.UseRenderTarget(target, Color4b.White))
        {
            // Left: a farther puppet drawn into the same layer stays hidden behind the near one.
            renderer.DrawActor(Puppet(-32, 0, Color4b.Red), Projection, Matrix.Identity);
            renderer.Draw(Puppet(-32, 10, Color4b.Blue), Projection, Matrix.Identity);
            // Right: each actor starts its own layer, so the farther one drawn later shows.
            renderer.DrawActor(Puppet(32, 0, Color4b.Red), Projection, Matrix.Identity);
            renderer.DrawActor(Puppet(32, 10, Color4b.Blue), Projection, Matrix.Identity);
        }

        var pixels = new Color4b[128 * 128];
        target.GetData(pixels);
        Assert.Equal(Color4b.Red, pixels[64 * 128 + 32]);
        Assert.Equal(Color4b.Blue, pixels[64 * 128 + 96]);
    }

    [Fact]
    public void DrawActorDrawsTheSwooshIntoThePuppetsLayerBehindIt()
    {
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, 128, 128, DepthFormat.Depth24, 0);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var puppet = new LayeredMesh();
        puppet.Triangle(new(-44, -12, 0), new(-20, -12, 0), new(-32, 12, 0), Color4b.Red);
        puppet.Triangle(new(20, -12, 10), new(44, -12, 10), new(32, 12, 10), Color4b.Blue);
        var swoosh = new LayeredMesh(3);
        swoosh.Triangle(new(-60, -20, 5), new(60, -20, 5), new(0, 40, 5), Color4b.Lime);
        using (graphics.Device.UseRenderTarget(target, Color4b.White))
        {
            renderer.DrawActor(puppet, Projection, Matrix.Identity, swoosh);
            renderer.DrawActor(Puppet(0, 0, Color4b.Red), Projection, Matrix.Identity, new LayeredMesh(3));
        }

        var pixels = new Color4b[128 * 128];
        target.GetData(pixels);
        Assert.Equal(Color4b.Red, pixels[64 * 128 + 32]);
        Assert.Equal(Color4b.Lime, pixels[64 * 128 + 96]);
        Assert.Equal(Color4b.Red, pixels[64 * 128 + 64]);
    }

    [Fact]
    public void ClearDepthStartsANewLayerForPlainMeshes()
    {
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, 128, 128, DepthFormat.Depth24, 0);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var near = new LayeredMesh(3);
        near.Triangle(new(-12, -12, 0), new(12, -12, 0), new(0, 12, 0), Color4b.Red);
        var far = new LayeredMesh(3);
        far.Triangle(new(-12, -12, 10), new(12, -12, 10), new(0, 12, 10), Color4b.Blue);
        using (graphics.Device.UseRenderTarget(target, Color4b.White))
        {
            renderer.Draw(near, Projection, Matrix.Identity);
            renderer.ClearDepth();
            renderer.Draw(far, Projection, Matrix.Identity);
        }

        var pixels = new Color4b[128 * 128];
        target.GetData(pixels);
        Assert.Equal(Color4b.Blue, pixels[64 * 128 + 64]);
    }

    [Fact]
    public void GraftedDinoCentaursAndDinoHeadChargersRenderInIdleAndCharge()
    {
        var pixels = RenderLineup(
        [
            Roster.DinoCentaurSword, Roster.DinoCentaurFalchion, Roster.DinoCentaurAxe,
            Roster.DinoCentaurSpear, Roster.DinoCentaurJavelin, Roster.CentaurHammer, Roster.CentaurAxe,
            Roster.DinoChargerSword, Roster.DinoChargerFalchion, Roster.DinoChargerHammer,
            Roster.DinoChargerClub, Roster.DinoChargerAxe, Roster.DinoChargerSpear,
        ], "grafted-raiders.png");
        // Check that dino-teal (#79bdb0 -> R~121, G~189, B~176) and plate-steel (#adb6c2 -> R~173, G~182, B~194) both painted.
        Assert.Contains(pixels, p => p.G > 175 && p.B > 160 && p.R is > 105 and < 140);
        Assert.Contains(pixels, p => p.R is > 165 and < 185 && p.G is > 175 and < 192 && p.B is > 185 and < 205);
    }

    [Fact]
    public void PeopleAndRolledRabbleRenderInIdleAndAttack()
    {
        EnemyType[] people =
        [
            Roster.SpearGuard, Roster.CinderArcher, Roster.MaulBrute, Roster.ClubCaveman,
            Roster.RockThrower, Roster.ShieldDefender, Roster.Swordsman, Roster.WingedThrower,
        ];
        EnemyType[] rabble = [.. Enumerable.Range(1, Roster.RabbleCount).Select(Roster.Rabble)];
        // The same seed is the same enemy, and the seeds do not all roll the same one.
        Assert.True(rabble.Select(type => type.Character.Action(CharacterAnimator.Attack)!.Clip.Name).Distinct().Count() > 2);
        Assert.Equal(Roster.RabbleCount, rabble.Select(type => type.Name).Distinct().Count());

        var background = new Color4b(30, 38, 48);
        foreach (var (lineup, file) in new[] { (people, "people.png"), (rabble, "rabble.png") })
        {
            var pixels = RenderLineup(lineup, file);
            Assert.Contains(pixels, p => p != background);
        }
    }

    /// <summary>Draws each enemy standing and again mid-attack, and returns the picture. Saved to APP2D_SMOKE_DIR when that is set.</summary>
    private static Color4b[] RenderLineup(EnemyType[] lineup, string file)
    {
        const int cols = 7, cellW = 220, cellH = 250;
        var rows = (lineup.Length + cols - 1) / cols;
        int width = cols * cellW, height = 2 * rows * cellH;
        using var graphics = new GraphicsTestContext();
        using var target = RenderCapture2D.CreateTarget(graphics.Device, width, height);
        using var renderer = new PointCharacterRenderer(graphics.Device);
        var scene = new LayeredMesh();
        var drawn = new List<Attachment>();

        void DrawEnemy(EnemyType type, bool actionPose, int index, int rowOffset)
        {
            var character = type.Character;
            var col = index % cols;
            var row = rowOffset + index / cols;
            CharacterPose pose;
            const float clock = .8f;
            if (actionPose)
            {
                var action = character.Action(CharacterAnimator.Charge) ?? character.Action(CharacterAnimator.Attack)!;
                var time = action.Name == CharacterAnimator.Charge ? .82f : action.Clip.Duration * .55f;
                var underRole = action.Name == CharacterAnimator.Charge ? CharacterAnimator.ChargeRush : CharacterAnimator.Idle;
                var under = character.Clip(underRole)!;
                pose = action.Mask is { } mask
                    ? CharacterPose.Sample(character.Skeleton, under, .2f, repeat: true, overlays: [new(action.Clip, time, mask, 1f)])
                    : CharacterPose.Sample(character.Skeleton, action.Clip, time);
            }
            else
            {
                var idle = character.Clip(CharacterAnimator.Idle)!;
                pose = CharacterPose.Sample(character.Skeleton, idle, .4f, repeat: true);
            }

            pose.Clock = clock;
            drawn.Clear();
            character.AppendDrawn(drawn, pose);
            scene.Clear();
            AttachmentPainter.Paint(scene, pose.Posed, CollectionsMarshal.AsSpan(drawn), clock);
            var origin = new Vector2f(col * cellW + cellW * .48f, (row + 1) * cellH - 28);
            renderer.DrawActor(scene, LayeredMeshRenderer.Projection(width, height, origin, 86), Matrix.Identity);
        }

        using (graphics.Device.UseRenderTarget(target, new Color4b(30, 38, 48)))
        {
            for (var i = 0; i < lineup.Length; i++)
            {
                DrawEnemy(lineup[i], actionPose: false, i, rowOffset: 0);
                DrawEnemy(lineup[i], actionPose: true, i, rowOffset: rows);
            }
        }

        var pixels = new Color4b[width * height];
        target.GetData(pixels);
        if (Environment.GetEnvironmentVariable("APP2D_SMOKE_DIR") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            target.SavePng(Path.Combine(directory, file));
        }
        return pixels;
    }
}
