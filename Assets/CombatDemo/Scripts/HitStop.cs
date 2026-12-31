// Owns the real-time impact pause, including its late input window.
using UnityEngine;

internal sealed class HitStop
{
    private float bufferStart, endTime, previousScale;
    private bool ownsPause;
    public bool Frozen => ownsPause && Time.unscaledTime < endTime;
    public bool AcceptsInput => AcceptsInputAt(Time.unscaledTime);
    internal bool AcceptsInputAt(float now) => ownsPause && now >= bufferStart && now < endTime;

    public void Begin(float seconds)
    {
        if (seconds <= 0f) return;
        if (!ownsPause) previousScale = Time.timeScale;
        ownsPause = true;
        bufferStart = Time.unscaledTime + seconds * .5f;
        endTime = Time.unscaledTime + seconds;
        Time.timeScale = 0f;
    }

    public void Tick()
    {
        if (ownsPause && !Frozen) Restore();
    }

    public void Restore()
    {
        if (!ownsPause) return;
        Time.timeScale = previousScale;
        ownsPause = false;
    }
}
