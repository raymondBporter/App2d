using App2d.Core.Rendering;
using App2d.Core.Validation;
using App2d.Rendering;

namespace App2d.Views;

public static class PlayerHud
{
    public static void Draw(Renderer2D renderer, PlayerState player)
    {
        var currentHealth = player.HitPoints;
        var maximumHealth = player.MaximumHitPoints;
        var spells = player.Spells;
        Ensure.ThrowIfNull(renderer);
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
            renderer.DrawScreenText($"{currentHealth}/{maximumHealth}", new Vector2f(barLeft + 88, top + 33), GameUiTheme.Text);
        }

        const float energyTop = top + panelHeight + 10f;
        renderer.DrawScreenRoundedRectangle(new(left, energyTop, left + 350, energyTop + 100), 9, panelColor);
        renderer.DrawScreenText($"ENERGY  {spells.Energy}/{spells.MaximumEnergy}", new(left + 12, energyTop + 22), accentColor);
        const float energyLeft = left + 12;
        renderer.DrawScreenRoundedRectangle(new(energyLeft, energyTop + 30, left + 338, energyTop + 43), 4, emptyHealthColor);
        var fill = 326f * spells.Energy / spells.MaximumEnergy;
        if (fill > 0)
        {
            renderer.DrawScreenRoundedRectangle(new(energyLeft, energyTop + 30, energyLeft + fill, energyTop + 43), 4, accentColor);
        }

        DrawWeapon(left + 12, "LB/F", player.Weapons.Left);
        DrawWeapon(left + 182, "RB/Q", player.Weapons.Right);
        DrawSpell(left + 12, "X/C  BLAST", spells.Energy >= spells.BlastCost, spells.BlastProgress);
        DrawSpell(left + 182, "B/R  HEAL", spells.Energy >= spells.HealCost && currentHealth < maximumHealth, spells.HealProgress);

        void DrawSpell(float x, string label, bool ready, float progress)
        {
            renderer.DrawScreenText(label, new(x, energyTop + 89), ready ? GameUiTheme.Text : GameUiTheme.DisabledText, .78f);
            if (progress > 0)
                renderer.DrawScreenRoundedRectangle(new(x, energyTop + 92, x + 145 * progress, energyTop + 95), 1, accentColor);
        }

        void DrawWeapon(float x, string keys, HeroWeapon weapon)
        {
            var name = weapon == HeroWeapon.None ? "PUNCH" : weapon.ToString().ToUpperInvariant();
            var ready = weapon != HeroWeapon.Pistol || spells.Energy >= spells.ShotCost;
            renderer.DrawScreenText($"{keys}  {name}", new(x, energyTop + 66), ready ? GameUiTheme.Text : GameUiTheme.DisabledText, .78f);
            if (weapon == HeroWeapon.Pistol && player.IsChargingGun)
                renderer.DrawScreenRoundedRectangle(new(x, energyTop + 69, x + 145 * spells.ChargeProgress, energyTop + 72), 1, accentColor);
        }
    }
}
