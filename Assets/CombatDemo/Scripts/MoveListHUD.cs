// Draws the configured combos inside the visible upper-right corner.
using UnityEngine;

internal static class MoveListHUD
{
    public static void Draw(string rows, Rect area)
    {
        var style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 15,
            wordWrap = true,
            padding = new RectOffset(10, 10, 7, 7)
        };
        var content = new GUIContent("出招表    左键轻 · 右键重\n" + rows);
        float width = Mathf.Min(style.CalcSize(content).x, area.width * .54f - 12f);
        float height = style.CalcHeight(content, width);
        Rect panel = new Rect(area.xMax - width - 12, area.yMin + 12, width, height);
        CombatHudPanel.DrawBackground(panel);
        style.normal.background = null;
        style.normal.textColor = Color.white;
        GUI.Label(panel, content, style);
    }
}
