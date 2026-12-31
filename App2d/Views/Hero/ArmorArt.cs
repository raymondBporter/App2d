using App2d.Cast.Armor;
using App2d.Core.Characters.Attachments;
using App2d.Core.Mathematics.Transforms;
using App2d.Core.Rendering;
using App2d.Simulation.Equipment;
using System.Collections.Immutable;
using static App2d.Core.Library.Humanoid.PersonSkeleton;

namespace App2d.Views.Hero;

/// <summary>One inventory row per set. Each joint keeps its own mount when a whole limb is equipped.</summary>
internal static class ArmorArt
{
    public static WardrobeItem HeadItem(Headgear head)
    {
        var worn = head.Wear();
        return new(head.Id, head.Name, worn.Pieces, worn.Pieces[0].Visual)
        {
            Headgear = head,
            Dress = (drawn, pose, _) => worn.AppendDrawn(drawn, pose),
        };
    }

    public static WardrobeItem?[] Row(ArmorSet set)
    {
        WardrobeItem Item(EquipmentSlot slot, string label, ImmutableArray<Attachment> pieces, RenderGraphic? icon = null) =>
            new($"{set.Id}-{slot.ToString().ToLowerInvariant()}", $"{set.Name} {label}", pieces, icon ?? pieces[0].Visual);

        var shoulder = set.Bind("pauldron", LeftShoulderArt);
        var upper = set.Bind("rerebrace", LeftUpperArmArt);
        var lower = set.Bind("vambrace", LeftForearmArt);
        var glove = set.Bind("gauntlet", LeftHandArt);
        var hip = set.Bind("fauld", HipsArt);
        var thigh = set.Bind("cuisse", LeftThighArt);
        var shin = set.Bind("greave", LeftShinArt);
        var boot = set.CoversFeet ? set.Bind("boot", LeftFootArt) : null;

        // Pose a bent sleeve and a pair of pants for the small inventory icons.
        var sleeve = RenderGraphic.Group(shoulder.Visual,
            upper.Visual.Transformed(Similarity2D.FromTranslation(new(0, -.32f))),
            lower.Visual.Transformed(Similarity2D.FromRotation(.75f).Translated(new(.22f, -.56f))));
        var leg = RenderGraphic.Group(thigh.Visual.Transformed(Similarity2D.FromTranslation(new(0, .39f))),
            shin.Visual, boot?.Visual ?? RenderGraphic.Empty);
        var pants = RenderGraphic.Group(hip.Visual,
            leg.Transformed(Similarity2D.FromTranslation(new(-.1f, -.79f), mirror: true)),
            leg.Transformed(Similarity2D.FromTranslation(new(.1f, -.79f))));

        return
        [
            set.Head is { } head ? HeadItem(head) : null,
            Item(EquipmentSlot.Neck, "neck guard", [set.Bind("gorget", NeckArt)]),
            Item(EquipmentSlot.Body, "body armor", [set.Bind("cuirass", BodyArt)]),
            Item(EquipmentSlot.Arms, "arms", [
                shoulder, shoulder with { Mount = RightShoulderArt },
                upper, upper with { Mount = RightUpperArmArt },
                lower, lower with { Mount = RightForearmArt },
            ], sleeve),
            Item(EquipmentSlot.Gloves, "gloves", [glove, glove with { Mount = RightHandArt }]),
            Item(EquipmentSlot.Legs, "legs", [
                hip, thigh, thigh with { Mount = RightThighArt }, shin, shin with { Mount = RightShinArt },
                .. boot is null ? Array.Empty<Attachment>() : [boot, boot with { Mount = RightFootArt }],
            ], pants),
        ];
    }
}
