// Draws combat state and cancellation diagnostics.
using UnityEngine;

internal static class CombatDebugHUD
{
    public static void Draw(bool showDebugHUD, CombatController.FighterState state, AttackData currentAttack, float stateTimer, bool useTunedMode, float CurrentBufferWindow, string lastTriggerNote, bool interruptible, bool canChain, Rect area)
    {
        if (!showDebugHUD) return;
        GUIStyle boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.UpperLeft, wordWrap = true };
        string phase = "—";
        string cancelFlag = "—";

        if (state == CombatController.FighterState.Attack && currentAttack != null)
        {
            if (stateTimer < currentAttack.startupDuration) phase = "Startup (前摇)";
            else if (stateTimer <= currentAttack.startupDuration + currentAttack.activeDuration) phase = "ACTIVE (判定中)";
            else phase = "Recovery (后摇)";

            cancelFlag = $"Combo:{(canChain && stateTimer >= currentAttack.comboCancelStart ? "ON" : "OFF")} | Dodge:{(interruptible && stateTimer >= currentAttack.dodgeCancelStart ? "ON" : "OFF")}";
        }

        string modeLabel = useTunedMode ? "TUNED (调优后)" : "RAW (调优前)";
        string info =
            $"[F1] Mode: {modeLabel}    [R] Reset\n" +
            $"State: {state}  |  Atk: {(currentAttack != null ? currentAttack.attackName : "None")}\n" +
            $"Phase: {phase}  ({stateTimer:F2}s)\n" +
            $"Cancel: {cancelFlag}\n" +
            $"Buffer Window: {CurrentBufferWindow:F2}s\n" +
            $"Last Event: {lastTriggerNote}";

        float width = Mathf.Min(430f, area.width * .45f - 18f);
        float height = boxStyle.CalcHeight(new GUIContent(info), width);
        Rect panel = new Rect(area.xMin + 18, area.yMin + 56, width, height);
        CombatHudPanel.DrawBackground(panel);
        boxStyle.normal.background = null;
        boxStyle.normal.textColor = Color.white;
        GUI.Label(panel, info, boxStyle);
    }
}
