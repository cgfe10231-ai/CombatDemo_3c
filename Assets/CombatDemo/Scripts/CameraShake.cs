// Plays a brief damped impact pulse on the visual camera pivot.
using UnityEngine;

internal sealed class CameraShake
{
    private Vector3 rest;

    private float elapsed, duration, strength;

    public void Capture(Transform pivot)
    {
        if (pivot) rest = pivot.localPosition;
    }

    public void TriggerShake(Transform pivot, float amplitude, float seconds)
    {
        if (amplitude <= 0f || seconds <= 0f) return;

        strength = amplitude;
        duration = seconds;
        elapsed = 0f;
        if (pivot) pivot.localPosition = rest + Offset();
    }

    private Vector3 Offset()
    {
        if (elapsed >= duration) return Vector3.zero;
        float phase = elapsed / duration;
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
