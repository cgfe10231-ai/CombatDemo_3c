// Draws the phase-coloured attack box.
using UnityEngine;

internal static class CombatDebugGizmos
{
    public static void Draw(Transform transform, CombatController.FighterState state, AttackData currentAttack, float stateTimer)
    {
        if (!transform || !Application.isPlaying || state != CombatController.FighterState.Attack || currentAttack == null) return;

        float activeStart = currentAttack.startupDuration;
        float activeEnd = activeStart + currentAttack.activeDuration;

        if (stateTimer < activeStart) Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.35f);       // 前摇：黄
        else if (stateTimer <= activeEnd) Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.5f);  // 判定：红
        else Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.3f);                                // 后摇：青

        Gizmos.matrix = Matrix4x4.TRS(
            transform.TransformPoint(currentAttack.hitboxLocalOffset),
            transform.rotation,
            Vector3.one
        );
        Gizmos.DrawCube(Vector3.zero, currentAttack.hitboxFullSize);
        Gizmos.DrawWireCube(Vector3.zero, currentAttack.hitboxFullSize);
    }
}
