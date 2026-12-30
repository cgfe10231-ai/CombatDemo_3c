// Displays hit reactions and resets the target.
using UnityEngine;

public class DummyTarget : MonoBehaviour
{
    [SerializeField] private Renderer bodyRenderer;
    [SerializeField] private float flashDuration = 0.09f;
    [SerializeField] private float tiltRecoverSpeed = 10f;
    [SerializeField] private Color hitColor = Color.white;

    // Built-in Standard 材质用 "_Color"，URP Lit 材质改为 "_BaseColor"
    [SerializeField] private string colorPropertyName = "_Color";

    private MaterialPropertyBlock mpb;
    private int colorPropId;
    private Color originalColor = new Color(0.85f, 0.35f, 0.35f);
    private float flashTimer = 0f;

    private Quaternion initialLocalRot;
    private Vector3 initialPos;

    private void Awake()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
        colorPropId = Shader.PropertyToID(colorPropertyName);
        if (bodyRenderer != null && bodyRenderer.sharedMaterial != null && bodyRenderer.sharedMaterial.HasProperty(colorPropId))
        {
            originalColor = bodyRenderer.sharedMaterial.GetColor(colorPropId);
        }
        initialLocalRot = transform.localRotation;
        initialPos = transform.position;
    }

    public void OnHit(Vector3 attackerPos, float damage, float tiltAngle)
    {
        flashTimer = flashDuration;
        ApplyColor(hitColor);

        Vector3 pushDir = (transform.position - attackerPos);
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude < 0.0001f) pushDir = transform.forward;
        pushDir.Normalize();

        Vector3 tiltAxis = Vector3.Cross(Vector3.up, pushDir);
        transform.localRotation = Quaternion.AngleAxis(tiltAngle, tiltAxis) * initialLocalRot;
    }

    public void ResetDummy()
    {
        transform.position = initialPos;
        transform.localRotation = initialLocalRot;
        flashTimer = 0f;
        ApplyColor(originalColor);
    }

    private void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.unscaledDeltaTime;
            if (flashTimer <= 0f)
                ApplyColor(originalColor);
        }

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            initialLocalRot,
            1f - Mathf.Exp(-tiltRecoverSpeed * Time.deltaTime)
        );
    }

    private void ApplyColor(Color c)
    {
        if (bodyRenderer == null) return;
        bodyRenderer.GetPropertyBlock(mpb);
        mpb.SetColor(colorPropId, c);
        bodyRenderer.SetPropertyBlock(mpb);
    }
}
