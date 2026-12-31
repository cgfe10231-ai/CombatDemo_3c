// Draws the configured combos inside the visible upper-right corner.
using UnityEngine;

internal static class MoveListHUD
{
    public static void Draw(string rows)
    {
        Rect area = BossBar.VisibleArea();
        var style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 15,
            padding = new RectOffset(10, 10, 7, 7)
        };
        var content = new GUIContent("出招表    左键轻 · 右键重\n" + rows);
        Vector2 size = style.CalcSize(content);
        GUI.Box(new Rect(area.xMax - size.x - 12, area.yMin + 12, size.x, size.y), content, style);
    }
}
