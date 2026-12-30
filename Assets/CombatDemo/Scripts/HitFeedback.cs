// Routes feedback events to the scene feedback modules.
using UnityEngine;

public class HitFeedback : MonoBehaviour
{
    public static HitFeedback Instance { get; private set; }

    [Header("震屏节点（CameraRig 下面的 ShakePivot）")]
    [SerializeField] private Transform shakePivot;

    [Header("顿帧时保留的最小时间缩放（避免部分组件完全死锁）")]
    [SerializeField] private float hitStopTimeScale = 0.02f;
    private readonly HitStop stop = new HitStop();
    private readonly CameraShake shake = new CameraShake();
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        shake.Capture(shakePivot);
    }
    private void Update()
    {
        stop.Tick();
        shake.Tick(shakePivot);
    }
    public void TriggerHitStop(float duration) => stop.TriggerHitStop(duration, hitStopTimeScale);
    public void TriggerShake(float amplitude, float duration) => shake.TriggerShake(amplitude, duration);
    private void OnDisable() => stop.Restore();
}
