// Applies unscaled shake offsets to the camera pivot.
using UnityEngine;

internal sealed class CameraShake
{
    private float shakeRemaining = 0f;
    private float shakeDuration = 0.01f;
    private float shakeAmplitude = 0f;
    private Vector3 shakePivotRestPos;
    public void Capture(Transform shakePivot)
    {
        if (shakePivot != null)
            shakePivotRestPos = shakePivot.localPosition;
    }
    public void Tick(Transform shakePivot)
    {
        if (shakePivot != null)
        {
            if (shakeRemaining > 0f)
            {
                shakeRemaining -= Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(shakeRemaining / shakeDuration);
                Vector3 offset = Random.insideUnitSphere * (shakeAmplitude * ratio);
                shakePivot.localPosition = shakePivotRestPos + offset;
            }
            else
            {
                shakePivot.localPosition = shakePivotRestPos;
            }
        }
    }
    public void TriggerShake(float amplitude, float duration)
    {
        if (amplitude <= 0f || duration <= 0f) return;
        shakeAmplitude = Mathf.Max(shakeAmplitude * Mathf.Clamp01(shakeRemaining / Mathf.Max(shakeDuration, 0.001f)), amplitude);
        shakeDuration = duration;
        shakeRemaining = Mathf.Max(shakeRemaining, duration);
    }
}
