// Draws a high-contrast backing for the combat HUD.
using UnityEngine;

internal static class CombatHudPanel
{
    public static void DrawBackground(Rect bounds)
    {
        Color previous = GUI.color;
        GUI.color = new Color(.035f, .045f, .065f, .92f);
        GUI.DrawTexture(bounds, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
