// Poses the temporary weapon.
using UnityEngine;

internal static class WeaponVisual
{
    public static void Relax(Transform weaponPivot)
    {
        if (weaponPivot != null)
            weaponPivot.localRotation = Quaternion.Slerp(weaponPivot.localRotation, Quaternion.identity, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }
    public static void Swing(Transform weaponPivot, AttackData currentAttack, float stateTimer, int comboIndex)
    {
        if (weaponPivot != null)
        {
            float p = Mathf.Clamp01(stateTimer / Mathf.Max(currentAttack.TotalDuration, 0.01f));
            float side = (comboIndex % 2 == 0) ? 1f : -1f;
            float yaw = Mathf.Lerp(-75f * side, 75f * side, p);
            weaponPivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
