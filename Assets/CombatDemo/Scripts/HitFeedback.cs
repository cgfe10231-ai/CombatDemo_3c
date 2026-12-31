// Routes feedback events to the scene feedback modules.
using UnityEngine;

[DefaultExecutionOrder(-50)]
public class HitFeedback : MonoBehaviour
{
    public static HitFeedback Instance { get; private set; }

    [Header("震屏节点（CameraRig 下面的 ShakePivot）")]
    [SerializeField] private Transform shakePivot;

    private readonly HitStop stop = new HitStop();
    private readonly CameraShake shake = new CameraShake();
    private void OnEnable()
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
    public bool Frozen => stop.Frozen;
    public bool AcceptsInput => stop.AcceptsInput;
    public void ReleaseStop() => stop.Restore();
    public void TriggerHitStop(float duration) => stop.Begin(duration);
    public void TriggerShake(float amplitude, float duration) => shake.TriggerShake(shakePivot, amplitude, duration);
    private void OnDisable()
    {
        stop.Restore();
        if (Instance == this) { shake.Restore(shakePivot); Instance = null; }
    }
}
