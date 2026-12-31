// Stores the dodge direction and evaluates its velocity.
using UnityEngine;

internal sealed class DodgeController
{
    private Vector3 dodgeDir = Vector3.forward;
    public Vector3 Begin(Vector3 moveInput, Transform transform)
    {
        dodgeDir = moveInput.sqrMagnitude > 0.01f ? moveInput : transform.forward;
        return dodgeDir;
    }
    public Vector3 Velocity(float stateTimer, float dodgeDuration, float dodgePeakSpeed, AnimationCurve dodgeCurve)
    {
        float t = Mathf.Clamp01(stateTimer / Mathf.Max(dodgeDuration, 0.01f));
        return dodgeDir * (dodgePeakSpeed * dodgeCurve.Evaluate(t));
    }
}
