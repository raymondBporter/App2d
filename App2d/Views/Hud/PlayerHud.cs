using App2d.Core.Rendering;
using App2d.Core.Validation;
using App2d.Rendering;
using App2d.Simulation.Player;

namespace App2d.Views.Hud;

public static class PlayerHud
{
    // The HUD is drawn every frame and its numbers rarely change, so each line of text is kept until they do.
    private static (int Energy, int Maximum, string Text) _energy = (-1, -1, "");
    private static (int Current, int Maximum, string Text) _health = (-1, -1, "");
    private static readonly Dictionary<(string Keys, WeaponId Weapon), string> WeaponLabels = [];
    private static readonly Dictionary<(string Keys, SpellId Spell), string> SpellLabels = [];

    private static readonly GameControls Defaults = new();
    public static void Draw(Renderer2D renderer, PlayerState player) => Draw(renderer, player, Defaults);

    internal static void Draw(Renderer2D renderer, PlayerState player, GameControls controls)
    {
        var currentHealth = player.HitPoints;
        var maximumHealth = player.MaximumHitPoints;
        var spells = player.Spells;
        Ensure.NotNull(renderer);
        Ensure.Positive(maximumHealth);

        const float left = 24f;
        const float top = 24f;
        const float panelHeight = 52f;
        const float barLeft = 105f;
        const float barWidth = 245f;
        const float segmentGap = 3f;
        var lifePanel = new ScreenRectangle2D(left, top, left + 350f, top + panelHeight);
        var barBounds = new ScreenRectangle2D(barLeft, top + 13f, barLeft + barWidth, top + 39f);
        var panelColor = GameUiTheme.HudPanel;
        var accentColor = GameUiTheme.HudAccent;
        var emptyHealthColor = GameUiTheme.EmptyBar;
        var filledHealthColor = currentHealth > maximumHealth * 0.3f
            ? GameUiTheme.Health
            : GameUiTheme.LowHealth;

        renderer.DrawScreenRoundedRectangle(lifePanel, 9f, panelColor);
        renderer.DrawScreenText("LIFE", new Vector2f(left + 14f, top + 35f), GameUiTheme.Text);
        renderer.DrawScreenRoundedRectangle(barBounds, 6f, emptyHealthColor);

        var filledSegments = Math.Clamp(currentHealth, 0, maximumHealth);
        var segmentsBounds = barBounds.InsetBy(3f, 3f);
        var segmentCount = maximumHealth > 20 ? 1 : maximumHealth;
        var segmentWidth = (segmentsBounds.Width - segmentGap * (segmentCount - 1)) / segmentCount;
        for (var segment = 0; segment < segmentCount; segment++)
        {
            var segmentLeft = segmentsBounds.Left + segment * (segmentWidth + segmentGap);
            var segmentBounds = new ScreenRectangle2D(
                segmentLeft,
                segmentsBounds.Top,
                segmentLeft + segmentWidth * (maximumHealth > 20 ? filledSegments / (float)maximumHealth : 1),
                segmentsBounds.Bottom);
            renderer.DrawScreenRoundedRectangle(
                segmentBounds,
                3f,
                segment < filledSegments ? filledHealthColor : emptyHealthColor);
        }

        renderer.DrawScreenRoundedRectangle(barBounds, 6f, accentColor, 3f);
        if (maximumHealth > 20)
        {
            if (_health.Current != currentHealth || _health.Maximum != maximumHealth) _health = (currentHealth, maximumHealth, $"{currentHealth}/{maximumHealth}");
            renderer.DrawScreenText(_health.Text, new Vector2f(barLeft + 88, top + 33), GameUiTheme.Text);
        }

        const float energyTop = top + panelHeight + 10f;
        renderer.DrawScreenRoundedRectangle(new(left, energyTop, left + 350, energyTop + 124), 9, panelColor);
        if (_energy.Energy != spells.Energy || _energy.Maximum != spells.MaximumEnergy) _energy = (spells.Energy, spells.MaximumEnergy, $"ENERGY  {spells.Energy}/{spells.MaximumEnergy}");
        renderer.DrawScreenText(_energy.Text, new(left + 12, energyTop + 22), accentColor);
        const float energyLeft = left + 12;
        renderer.DrawScreenRoundedRectangle(new(energyLeft, energyTop + 30, left + 338, energyTop + 43), 4, emptyHealthColor);
        var fill = spells.MaximumEnergy > 0 ? 326f * spells.Energy / spells.MaximumEnergy : 0f;
        if (fill > 0)
        {
            renderer.DrawScreenRoundedRectangle(new(energyLeft, energyTop + 30, energyLeft + fill, energyTop + 43), 4, accentColor);
        }

        DrawWeapon(left + 12, controls.Badge(GameAction.LeftWeapon), player.Weapons.Left);
        DrawWeapon(left + 182, controls.Badge(GameAction.RightWeapon), player.Weapons.Right);
        for (var slot = 0; slot < SpellLoadout.SlotCount; slot++)
            DrawSpell(slot, left + 12 + 170 * (slot % 2), energyTop + 89 + 22 * (slot / 2), controls.SpellBadge(slot));

        void DrawSpell(int slot, float x, float y, string keys)
        {
            var spell = spells.Equipped[slot];
            if (!SpellLabels.TryGetValue((keys, spell), out var label))
            {
                label = spell == SpellId.None ? $"{keys}  -" : $"{keys}  {SpellPresentation.Get(spell).HudLabel}";
                SpellLabels.Add((keys, spell), label);
            }
            var cost = spells.CostOfSlot(slot);
            var ready = spell != SpellId.None && spells.Energy >= cost && (!SpellCatalog.IsSelfCast(spell) || currentHealth < maximumHealth);
            renderer.DrawScreenText(label, new(x, y), ready ? GameUiTheme.Text : GameUiTheme.DisabledText, MathF.Min(.72f, 156f / renderer.MeasureScreenText(label)));
            if (spells.ActiveSlot == slot && spells.CastProgress > 0)
                renderer.DrawScreenRoundedRectangle(new(x, y + 3, x + 145 * spells.CastProgress, y + 6), 1, accentColor);
        }

        void DrawWeapon(float x, string keys, WeaponId weapon)
        {
            var item = WeaponCatalog.Get(weapon);
            if (!WeaponLabels.TryGetValue((keys, weapon), out var label)) WeaponLabels.Add((keys, weapon), label = $"{keys}  {item.Name.ToUpperInvariant()}");
            renderer.DrawScreenText(label, new(x, energyTop + 66), GameUiTheme.Text, MathF.Min(.78f, 156f / renderer.MeasureScreenText(label)));
            if (player.IsDrawingBow && (player.DrawingWeapon == weapon || (player.DrawingWeapon.IsNone && item.IsDrawRanged)))
                renderer.DrawScreenRoundedRectangle(new(x, energyTop + 69, x + 145 * player.DrawProgress, energyTop + 72), 1, accentColor);
        }
    }
}
