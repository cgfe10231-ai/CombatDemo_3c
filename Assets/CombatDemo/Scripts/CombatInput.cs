// Samples controls and buffers action timestamps.
using UnityEngine;

internal sealed class CombatInput
{
    private float lastAttackPressTime = -99f;
    private float lastDodgePressTime = -99f;
    public bool SwitchMode => Input.GetKeyDown(KeyCode.F1);
    public bool Reset => Input.GetKeyDown(KeyCode.R);
    public bool HasAttack(float window) => HasBufferedInput(lastAttackPressTime, window);
    public bool HasDodge(float window) => HasBufferedInput(lastDodgePressTime, window);
    public void ClearAttack() => lastAttackPressTime = -99f;
    public void ClearDodge() => lastDodgePressTime = -99f;
    public void Sample()
    {
        if (Input.GetMouseButtonDown(0))
            lastAttackPressTime = Time.unscaledTime;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift))
            lastDodgePressTime = Time.unscaledTime;
    }
    public Vector3 ReadMoveInput()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 dir = new Vector3(h, 0f, v);
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        return dir;
    }
    private bool HasBufferedInput(float pressTime, float window)
    {
        if (window <= 0f)
        {
            // RAW 模式无缓冲，仅当帧有效
            return Mathf.Abs(Time.unscaledTime - pressTime) < 0.001f;
        }
        return (Time.unscaledTime - pressTime) <= window;
    }
}
