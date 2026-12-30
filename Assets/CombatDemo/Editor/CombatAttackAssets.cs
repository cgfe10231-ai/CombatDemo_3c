// Loads tuned assets and initializes only missing attacks.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal static class CombatAttackAssets
{
    private const string RootDir = "Assets/CombatDemo";
    private const string DataDir = RootDir + "/Data";
    internal static void Load(out AttackData[] rawAssets, out AttackData[] tunedAssets, out AnimationCurve easeOutCurve)
    {
        AnimationCurve flatCurve = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        easeOutCurve = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -2.2f),
            new Keyframe(0.35f, 0.45f, -1.0f, -1.0f),
            new Keyframe(1f, 0f, -0.2f, 0f)
        );

        rawAssets = new AttackData[3];
        rawAssets[0] = CreateOrUpdateAttack(DataDir + "/ATK_Raw_1.asset", "Raw_1", 0.250f, 0.100f, 0.380f, 0.700f, 0.730f, 0f, 0f, flatCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.5f, 1.2f, 1.9f), 0f, 0f, 0f, 0f, 20f);
        rawAssets[1] = CreateOrUpdateAttack(DataDir + "/ATK_Raw_2.asset", "Raw_2", 0.250f, 0.100f, 0.380f, 0.700f, 0.730f, 0f, 0f, flatCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.5f, 1.2f, 1.9f), 0f, 0f, 0f, 0f, 20f);
        rawAssets[2] = CreateOrUpdateAttack(DataDir + "/ATK_Raw_3.asset", "Raw_3", 0.250f, 0.100f, 0.380f, 0.700f, 0.730f, 0f, 0f, flatCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.5f, 1.2f, 1.9f), 0f, 0f, 0f, 0f, 20f);

        tunedAssets = new AttackData[3];
        tunedAssets[0] = CreateOrUpdateAttack(DataDir + "/ATK_Tuned_1.asset", "Light_1", 0.117f, 0.083f, 0.200f, 0.217f, 0.167f, 4.5f, 0.16f, easeOutCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.7f, 1.2f, 2.0f), 0.045f, 0.10f, 0.08f, 10f, 20f);
        tunedAssets[1] = CreateOrUpdateAttack(DataDir + "/ATK_Tuned_2.asset", "Light_2", 0.100f, 0.083f, 0.217f, 0.200f, 0.167f, 5.2f, 0.16f, easeOutCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.8f, 1.2f, 2.1f), 0.050f, 0.12f, 0.09f, 12f, 25f);
        tunedAssets[2] = CreateOrUpdateAttack(DataDir + "/ATK_Tuned_3.asset", "Heavy_3", 0.183f, 0.117f, 0.317f, 0.617f, 0.283f, 7.5f, 0.22f, easeOutCurve, new Vector3(0f, 1f, 1.45f), new Vector3(2.2f, 1.4f, 2.5f), 0.095f, 0.24f, 0.16f, 24f, 45f);
    }
    private static AttackData CreateOrUpdateAttack(
        string path, string atkName,
        float startup, float active, float recovery,
        float comboCancel, float dodgeCancel,
        float fwdSpeed, float impulseDur, AnimationCurve curve,
        Vector3 boxOffset, Vector3 boxSize,
        float hitStop, float shakeAmp, float shakeDur,
        float tilt, float damage)
    {
        AttackData asset = AssetDatabase.LoadAssetAtPath<AttackData>(path);
        if (asset != null) return asset;

        asset = ScriptableObject.CreateInstance<AttackData>();
        AssetDatabase.CreateAsset(asset, path);

        asset.attackName = atkName;
        asset.startupDuration = startup;
        asset.activeDuration = active;
        asset.recoveryDuration = recovery;
        asset.comboCancelStart = comboCancel;
        asset.dodgeCancelStart = dodgeCancel;
        asset.forwardSpeed = fwdSpeed;
        asset.impulseDuration = impulseDur;
        asset.impulseCurve = curve;
        asset.hitboxLocalOffset = boxOffset;
        asset.hitboxFullSize = boxSize;
        asset.hitStopDuration = hitStop;
        asset.shakeAmplitude = shakeAmp;
        asset.shakeDuration = shakeDur;
        asset.knockbackTiltAngle = tilt;
        asset.damage = damage;

        EditorUtility.SetDirty(asset);
        return asset;
    }
}
