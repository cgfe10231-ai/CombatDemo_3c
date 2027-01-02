// Follows the player and eases into two-fighter framing during an encounter.
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 5.2f, -6.2f);
    [SerializeField] private float smoothSpeed = 10f;

    [Header("Boss 战构图")]
    [SerializeField, Range(0f, .5f), InspectorName("构图偏向 Boss 的比例")] private float bossWeight = .34f;
    [SerializeField, Min(0f), InspectorName("最大构图偏移（米）")] private float maxFocusShift = 1.25f;
    [SerializeField, Min(0f), InspectorName("最大拉远距离（米）")] private float maxPullback = .95f;
    [SerializeField, Min(.1f), InspectorName("构图过渡速度")] private float framingSpeed = 4f;

    private CombatController playerCombat;
    private Vector3 followPosition;
    private Vector3 encounterOffset;

    private void OnEnable()
    {
        playerCombat = target ? target.GetComponentInParent<CombatController>() : null;
        followPosition = transform.position;
        encounterOffset = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (!target) return;
        float dt = Time.unscaledDeltaTime;
        float weight = 1f - Mathf.Exp(-smoothSpeed * dt);
        followPosition = Vector3.Lerp(followPosition, target.position + offset, weight);
        encounterOffset = Vector3.Lerp(encounterOffset, EncounterOffset(), 1f - Mathf.Exp(-framingSpeed * dt));
        transform.position = followPosition + encounterOffset;
    }

    private Vector3 EncounterOffset()
    {
        Transform opponent = playerCombat ? playerCombat.EncounterTarget : null;
        if (!opponent) return Vector3.zero;
        Vector3 separation = Vector3.ProjectOnPlane(opponent.position - target.position, Vector3.up);
        Vector3 shift = Vector3.ClampMagnitude(separation * bossWeight, maxFocusShift);
        float pullback = Mathf.SmoothStep(0f, maxPullback, Mathf.InverseLerp(1.6f, 4.5f, separation.magnitude));
        return shift + offset.normalized * pullback;
    }
}
