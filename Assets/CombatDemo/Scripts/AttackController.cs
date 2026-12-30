// Evaluates attack phases, cancel windows and impulse.
using UnityEngine;

internal static class AttackController
{
    public static bool Active(AttackData currentAttack, float stateTimer)
    {
        float activeStart = currentAttack.startupDuration;
        float activeEnd = activeStart + currentAttack.activeDuration;
        return stateTimer >= activeStart && stateTimer <= activeEnd;
    }
    public static bool CanDodge(AttackData attack, float time) => time >= attack.dodgeCancelStart;
    public static bool CanChain(AttackData attack, float time, int index, int count) => index + 1 < count && time >= attack.comboCancelStart;
    public static Vector3 Impulse(Transform transform, AttackData currentAttack, float stateTimer)
    {
        if (stateTimer <= currentAttack.impulseDuration && currentAttack.impulseDuration > 0f)
        {
            float t = Mathf.Clamp01(stateTimer / currentAttack.impulseDuration);
            float speed = currentAttack.forwardSpeed * currentAttack.impulseCurve.Evaluate(t);
            return transform.forward * speed;
        }

        return Vector3.zero;
    }
}
