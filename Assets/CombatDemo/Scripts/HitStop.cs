// Controls hit stop using an unscaled deadline.
using UnityEngine;

internal sealed class HitStop
{
    private float hitStopEndTime = -1f;
    private bool isHitStopping = false;
    public void Tick()
    {
        float now = Time.unscaledTime;

        // 顿帧结束恢复
        if (isHitStopping && now >= hitStopEndTime)
        {
            Time.timeScale = 1f;
            isHitStopping = false;
        }
    }
    public void TriggerHitStop(float duration, float hitStopTimeScale)
    {
        if (duration <= 0f) return;
        // 延长而不覆盖，防多目标连击冲突
        hitStopEndTime = Mathf.Max(hitStopEndTime, Time.unscaledTime + duration);
        if (!isHitStopping)
        {
            Time.timeScale = hitStopTimeScale;
            isHitStopping = true;
        }
    }
    public void Restore()
    {
        // 防止切场景或退出时时间缩放残留
        Time.timeScale = 1f;
        isHitStopping = false;
    }
}
