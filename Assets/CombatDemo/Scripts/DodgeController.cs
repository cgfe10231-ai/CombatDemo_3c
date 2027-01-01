// Stores the dodge direction and evaluates dodge velocity and combo timing.
using UnityEngine;

internal sealed class DodgeController
{
    private Vector3 dodgeDir = Vector3.forward;

    internal static bool CanContinueCombo(float elapsed, float duration) =>
        elapsed >= duration * .5f && elapsed < duration;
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
