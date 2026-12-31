// Follows player translation while preserving the authored third-person framing.
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 5.2f, -6.2f);
    [SerializeField] private float smoothSpeed = 10f;

    private void LateUpdate()
    {
        if (!target) return;
        float weight = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
        transform.position = Vector3.Lerp(transform.position, target.position + offset, weight);
    }
}
