using UnityEngine;

public class HitFeedback : MonoBehaviour
{
    public static HitFeedback Instance { get; private set; }

    [Header("震屏节点（CameraRig 下面的 ShakePivot）")]
    [SerializeField] private Transform shakePivot;

    [Header("顿帧时保留的最小时间缩放（避免部分组件完全死锁）")]
    [SerializeField] private float hitStopTimeScale = 0.02f;

    private float hitStopEndTime = -1f;
    private bool isHitStopping = false;

    private float shakeRemaining = 0f;
    private float shakeDuration = 0.01f;
    private float shakeAmplitude = 0f;
    private Vector3 shakePivotRestPos;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (shakePivot != null)
            shakePivotRestPos = shakePivot.localPosition;
    }

    private void Update()
    {
        float now = Time.unscaledTime;

        // 顿帧结束恢复
        if (isHitStopping && now >= hitStopEndTime)
        {
            Time.timeScale = 1f;
            isHitStopping = false;
        }

        // 震屏必须用 unscaledDeltaTime，否则顿帧期间画面完全不震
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

    public void TriggerHitStop(float duration)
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

    public void TriggerShake(float amplitude, float duration)
    {
        if (amplitude <= 0f || duration <= 0f) return;
        shakeAmplitude = Mathf.Max(shakeAmplitude * Mathf.Clamp01(shakeRemaining / Mathf.Max(shakeDuration, 0.001f)), amplitude);
        shakeDuration = duration;
        shakeRemaining = Mathf.Max(shakeRemaining, duration);
    }

    private void OnDisable()
    {
        // 防止切场景或退出时时间缩放残留
        Time.timeScale = 1f;
        isHitStopping = false;
    }
}
