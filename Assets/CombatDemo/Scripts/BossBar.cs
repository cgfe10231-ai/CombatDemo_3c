// Displays the encounter target's health and armor at the bottom of the game view.
using UnityEngine;

internal static class BossBar
{
    public static void Draw(DummyTarget boss, Rect area)
    {
        float width = Mathf.Min(area.width * 0.64f, 780f);
        float x = area.center.x - width * 0.5f;
        float y = area.yMax - 63f;
        GUI.Label(new Rect(x, y - 21f, width, 22f),
            $"BOSS    HP {boss.Health:0}/{boss.MaxHealth:0}     护甲 {boss.Armor:0}/{boss.MaxArmor:0}     标记 {boss.Stacks}");
        Bar(new Rect(x, y, width, 12f), boss.Health / boss.MaxHealth, new Color(.78f,.12f,.14f));
        ArmorBar(new Rect(x, y + 16f, width, 9f), boss);
    }

    private static void ArmorBar(Rect bounds, DummyTarget boss)
    {
        float capacity = Mathf.Max(1f, boss.MaxArmor);
        float baseWidth = bounds.width * Mathf.Clamp01((boss.Armor - boss.ConvertedArmor) / capacity);
        float convertedWidth = bounds.width * Mathf.Clamp01(boss.ConvertedArmor / capacity);
        Color saved = GUI.color;
        GUI.color = new Color(.10f, .10f, .12f);
        GUI.DrawTexture(bounds, Texture2D.whiteTexture);
        GUI.color = new Color(.88f, .70f, .30f);
        GUI.DrawTexture(new Rect(bounds.x, bounds.y, baseWidth, bounds.height), Texture2D.whiteTexture);
        GUI.color = new Color(.77f, .65f, .96f);
        GUI.DrawTexture(new Rect(bounds.x + baseWidth, bounds.y, convertedWidth, bounds.height), Texture2D.whiteTexture);
        GUI.color = saved;
    }

    public static void DrawPlayer(float health, float maxHealth, Rect area)
    {
        float x = area.xMin + 20f;
        float y = area.yMin + 12f;
        float width = Mathf.Min(200f, Mathf.Max(0f, area.width - 40f));
        CombatHudPanel.DrawBackground(new Rect(x - 6f, y - 4f, width + 12f, 42f));
        GUI.Label(new Rect(x, y, 260f, 23f), health > 0f
            ? $"玩家生命 {health:0}/{maxHealth:0}" : "战败 · 按 R 重试");
        Bar(new Rect(x, y + 24f, width, 8f),
            health / maxHealth, new Color(.26f, .72f, .40f));
    }

    private static void Bar(Rect bounds, float value, Color fill)
    {
        Color saved = GUI.color;
        GUI.color = new Color(.10f,.10f,.12f);
        GUI.DrawTexture(bounds, Texture2D.whiteTexture);
        GUI.color = fill;
        bounds.width *= Mathf.Clamp01(value);
        GUI.DrawTexture(bounds, Texture2D.whiteTexture);
        GUI.color = saved;
    }
}
