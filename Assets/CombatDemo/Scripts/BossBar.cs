// Displays the encounter target's health and armor at the bottom of the game view.
using UnityEngine;

internal static class BossBar
{
    public static void Draw(DummyTarget boss)
    {
        Rect area = VisibleArea();
        float width = Mathf.Min(area.width * 0.64f, 780f);
        float x = area.center.x - width * 0.5f;
        float y = area.yMax - 63f;
        GUI.Label(new Rect(x, y - 21f, width, 22f),
            $"BOSS    HP {boss.Health:0}/{boss.MaxHealth:0}     护甲 {boss.Armor:0}/{boss.MaxArmor:0}     标记 {boss.Stacks}");
        Bar(new Rect(x, y, width, 12f), boss.Health / boss.MaxHealth, new Color(.78f,.12f,.14f));
        Bar(new Rect(x, y + 16f, width, 6f), boss.MaxArmor > 0 ? boss.Armor / boss.MaxArmor : 0f, new Color(.82f,.65f,.32f));
    }

    public static void DrawPlayer(float health, float maxHealth)
    {
        Rect area = VisibleArea();
        float x = area.xMin + 20f;
        float y = area.yMax - 105f;
        GUI.Label(new Rect(x, y, 260f, 23f), health > 0f
            ? $"玩家生命 {health:0}/{maxHealth:0}" : "战败 · 按 R 重试");
        Bar(new Rect(x, y + 24f, 200f, 8f), health / maxHealth, new Color(.26f, .72f, .40f));
    }

    // In the editor the zoomed Game view can crop the render target.
    internal static Rect VisibleArea()
    {
        Rect screen = new Rect(0, 0, Screen.width, Screen.height);
#if UNITY_EDITOR
        var window = UnityEditor.EditorWindow.focusedWindow;
        if (!window || window.GetType() != GameViewType)
            window = LastView ? LastView : MainView?.Invoke(null, null) as UnityEditor.EditorWindow;
        if (window && window.GetType() == GameViewType && TargetRect != null && ViewRect != null)
        {
            LastView = window;
            Rect target = (Rect)TargetRect.GetValue(window);
            Rect view = (Rect)ViewRect.GetValue(window);
            if (target.width > 0f && target.height > 0f)
            {
                Vector2 min = Rect.PointToNormalized(target, view.min);
                Vector2 max = Rect.PointToNormalized(target, view.max);
                if (max.x > min.x && max.y > min.y)
                    return Rect.MinMaxRect(min.x * screen.width, min.y * screen.height,
                        max.x * screen.width, max.y * screen.height);
            }
        }
#endif
        return screen;
    }

#if UNITY_EDITOR
    private static readonly System.Type GameViewType = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView");
    private const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance |
        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    private static readonly System.Reflection.PropertyInfo ViewRect = GameViewType?.GetProperty("viewInParent", Flags);
    private static readonly System.Reflection.PropertyInfo TargetRect = GameViewType?.GetProperty("targetInParent", Flags);
    private static readonly System.Reflection.MethodInfo MainView = GameViewType?.BaseType?.GetMethod(
        "GetMainPlayModeView", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic |
        System.Reflection.BindingFlags.Public, null, System.Type.EmptyTypes, null);
    private static UnityEditor.EditorWindow LastView;
#endif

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
