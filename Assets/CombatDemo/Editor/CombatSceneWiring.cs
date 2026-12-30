// Wires combat, follow and feedback components.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal static class CombatSceneWiring
{
    internal static void Player(GameObject player, GameObject weaponPivot, DummyTarget dummy1, DummyTarget dummy2, int enemyLayer, AttackData[] rawAssets, AttackData[] tunedAssets, AnimationCurve easeOutCurve)
    {
        CombatController combat = player.AddComponent<CombatController>();
        SerializedObject combatSo = new SerializedObject(combat);
        SetObjectArray(combatSo.FindProperty("rawCombo"), rawAssets);
        SetObjectArray(combatSo.FindProperty("tunedCombo"), tunedAssets);
        combatSo.FindProperty("useTunedMode").boolValue = true;
        combatSo.FindProperty("tunedBufferWindow").floatValue = 0.22f;
        combatSo.FindProperty("dodgeCurve").animationCurveValue = easeOutCurve;
        combatSo.FindProperty("enemyLayer").intValue = 1 << enemyLayer;
        combatSo.FindProperty("weaponPivot").objectReferenceValue = weaponPivot.transform;
        SetObjectArray(combatSo.FindProperty("resetTargets"), new Object[] { dummy1, dummy2 });
        combatSo.FindProperty("showDebugHUD").boolValue = true;
        combatSo.ApplyModifiedProperties();
    }
    internal static void Camera(GameObject camRig, GameObject player)
    {
        CameraFollow camFollow = camRig.AddComponent<CameraFollow>();
        SerializedObject followSo = new SerializedObject(camFollow);
        followSo.FindProperty("target").objectReferenceValue = player.transform;
        followSo.FindProperty("offset").vector3Value = new Vector3(0f, 5.2f, -6.2f);
        followSo.FindProperty("smoothSpeed").floatValue = 10f;
        followSo.ApplyModifiedProperties();
    }
    internal static void Feedback(GameObject gm, GameObject shakePivot)
    {
        HitFeedback hf = gm.AddComponent<HitFeedback>();
        SerializedObject hfSo = new SerializedObject(hf);
        hfSo.FindProperty("shakePivot").objectReferenceValue = shakePivot.transform;
        hfSo.FindProperty("hitStopTimeScale").floatValue = 0.02f;
        hfSo.ApplyModifiedProperties();
    }
    private static void SetObjectArray(SerializedProperty prop, Object[] items)
    {
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }
}
