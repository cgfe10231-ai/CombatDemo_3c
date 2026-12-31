// Draws combat state and cancellation diagnostics.
using UnityEngine;

internal static class CombatDebugHUD
{
    public static void Draw(bool showDebugHUD, CombatController.FighterState state, AttackData currentAttack, float stateTimer, bool useTunedMode, float CurrentBufferWindow, string lastTriggerNote, bool interruptible, bool canChain)
    {
        if (!showDebugHUD) return;
        GUIStyle boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.UpperLeft };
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

        GUI.Box(new Rect(18, 12, 430, 140), info, boxStyle);
    }
}
