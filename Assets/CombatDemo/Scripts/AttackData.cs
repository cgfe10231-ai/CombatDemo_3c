// Stores attack parameters.
using UnityEngine;

[CreateAssetMenu(menuName = "CombatDemo/Attack Data", fileName = "ATK_")]
public class AttackData : ScriptableObject
{
    [Header("基础信息")]
    public string attackName = "Light_1";

    [Header("阶段时长（秒，60fps 下 1帧≈0.0167s）")]
    public float startupDuration = 0.133f;   // 前摇（约8帧）
    public float activeDuration = 0.100f;    // 判定持续（约6帧）
    public float recoveryDuration = 0.250f;  // 后摇（约15帧）

    [Header("Cancel 窗口起点（从本段开始计算的秒数）")]
    public float comboCancelStart = 0.233f;  // 允许派生下一段攻击的最早时间
    public float dodgeCancelStart = 0.180f;  // 允许闪避打断的最早时间

    [Header("位移冲量")]
    public float forwardSpeed = 5.0f;        // 前冲峰值速度
    public float impulseDuration = 0.18f;    // 冲量持续时间
    public AnimationCurve impulseCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("判定盒（相对于角色局部坐标）")]
    public Vector3 hitboxLocalOffset = new Vector3(0f, 1.0f, 1.25f);
    public Vector3 hitboxFullSize = new Vector3(1.6f, 1.2f, 2.0f);

    [Header("命中反馈")]
    public float hitStopDuration = 0.06f;    // 顿帧时长（秒）
    public float shakeAmplitude = 0.16f;     // 震屏幅度
    public float shakeDuration = 0.12f;      // 震屏时长
    public float knockbackTiltAngle = 14f;   // 木桩受击后仰角
    public float damage = 20f;

    public float TotalDuration => startupDuration + activeDuration + recoveryDuration;
}
