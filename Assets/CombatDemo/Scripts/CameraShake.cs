// Plays a brief damped impact pulse on the visual camera pivot.
using UnityEngine;

internal sealed class CameraShake
{
    private Vector3 rest;

    private float elapsed, duration, strength;
    private Vector3 impactOffset;

    public void Capture(Transform pivot)
    {
        if (pivot) rest = pivot.localPosition;
    }

    public void TriggerShake(Transform pivot, float amplitude, float seconds)
    {
        if (amplitude <= 0f || seconds <= 0f) return;

        strength = amplitude;
        impactOffset = Vector3.zero;
        duration = seconds;
        elapsed = 0f;
        if (pivot) pivot.localPosition = rest + Offset();
    }

    public void TriggerImpact(Transform pivot, Vector3 offset, float seconds)
    {
        if (!pivot || seconds <= 0f) return;
        strength = 0f;
        impactOffset = offset;
        duration = seconds;
        elapsed = 0f;
        pivot.localPosition = rest + Offset();
    }

    private Vector3 Offset()
    {
        if (elapsed >= duration) return Vector3.zero;
        float phase = elapsed / duration;
        if (impactOffset.sqrMagnitude > 0f)
        {
            const float peak = .16f;
            float weight = phase < peak
                ? Mathf.SmoothStep(.45f, 1f, phase / peak)
                : Mathf.SmoothStep(1f, 0f, (phase - peak) / (1f - peak));
            return impactOffset * weight;
        }
        float decay = (1f - phase) * (1f - phase);
        float pulse = Mathf.Cos(phase * Mathf.PI) * decay * strength;
        return new Vector3(0f, .32f * pulse, -.75f * pulse);
    }

    public void Tick(Transform pivot)
    {
        elapsed = Mathf.Min(duration, elapsed + Time.unscaledDeltaTime);
        if (pivot) pivot.localPosition = rest + Offset();
    }

    public void Restore(Transform pivot)
    {
        elapsed = duration;
        if (pivot) pivot.localPosition = rest;
    }
}
