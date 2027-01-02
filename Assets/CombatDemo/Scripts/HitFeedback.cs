// Routes feedback events to the scene feedback modules.
using UnityEngine;

[DefaultExecutionOrder(-50)]
public class HitFeedback : MonoBehaviour
{
    public static HitFeedback Instance { get; private set; }

    [Header("震屏节点（CameraRig 下面的 ShakePivot）")]
    [SerializeField] private Transform shakePivot;
    [Header("命中镜头")]
    [SerializeField, Min(0f), InspectorName("重击推近（米）")] private float heavyPush = .42f;
    [SerializeField, Min(0f), InspectorName("破甲反冲（米）")] private float armorBreakRecoil = .62f;
    [Header("命中音效")]
    [SerializeField, InspectorName("轻拳命中")] private AudioClip lightHitClip;
    [SerializeField, InspectorName("重拳命中")] private AudioClip heavyHitClip;
    [SerializeField, InspectorName("命中护甲")] private AudioClip armorHitClip;
    [SerializeField, InspectorName("打空护甲")] private AudioClip armorBreakClip;
    [SerializeField, Range(0f, 1f), InspectorName("音效音量")] private float impactVolume = .75f;

    private readonly HitStop stop = new HitStop();
    private readonly CameraShake shake = new CameraShake();
    private Camera impactCamera;
    private AudioSource impactAudio;
    private void OnEnable()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        shake.Capture(shakePivot);
        impactCamera = shakePivot ? shakePivot.GetComponentInChildren<Camera>() : null;
    }
    private void Update()
    {
        stop.Tick();
        shake.Tick(shakePivot);
    }
    public bool Frozen => stop.Frozen;
    public bool AcceptsInput => stop.AcceptsInput;
    public void ReleaseStop()
    {
        stop.Restore();
        shake.Restore(shakePivot);
    }
    public void TriggerHitStop(float duration) => stop.Begin(duration);
    public void TriggerShake(float amplitude, float duration) => shake.TriggerShake(shakePivot, amplitude, duration);

    public void TriggerPlayerImpact(bool light, bool hitArmor, bool brokeArmor, bool tuned, AttackData attack)
    {
        AudioClip clip = light ? lightHitClip : heavyHitClip;
        if (hitArmor && armorHitClip) clip = armorHitClip;
        if (brokeArmor && armorBreakClip) clip = armorBreakClip;
        PlayImpactSound(clip);
        if (!light) TriggerHitStop(attack.hitStopDuration);
        float travel = brokeArmor ? -armorBreakRecoil : light ? 0f : heavyPush;
        if (!tuned || !impactCamera || travel == 0f)
        {
            TriggerShake(attack.shakeAmplitude, attack.shakeDuration);
            return;
        }

        Vector3 offset = impactCamera.transform.forward * travel;
        if (shakePivot.parent) offset = shakePivot.parent.InverseTransformVector(offset);
        shake.TriggerImpact(shakePivot, offset, brokeArmor ? .25f : .16f);
    }

    private void PlayImpactSound(AudioClip clip)
    {
        if (!clip || impactVolume <= 0f) return;
        if (!impactAudio)
        {
            impactAudio = gameObject.AddComponent<AudioSource>();
            impactAudio.playOnAwake = false;
            impactAudio.spatialBlend = 0f;
        }
        impactAudio.PlayOneShot(clip, impactVolume);
    }
    private void OnDisable()
    {
        stop.Restore();
        if (impactAudio) impactAudio.Stop();
        if (Instance == this) { shake.Restore(shakePivot); Instance = null; }
    }
}
