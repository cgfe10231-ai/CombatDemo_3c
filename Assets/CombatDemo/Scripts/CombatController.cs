using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class CombatController : MonoBehaviour
{
    public enum FighterState { Idle, Attack, Dodge }

    [Header("两套对比配置（F1 运行时切换）")]
    [SerializeField] private AttackData[] rawCombo;
    [SerializeField] private AttackData[] tunedCombo;
    [SerializeField] private bool useTunedMode = true;

    [Header("移动与输入缓冲")]
    [SerializeField] private float moveSpeed = 5.5f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float tunedBufferWindow = 0.22f; // 调优后时间戳缓冲窗口（秒）

    [Header("闪避参数")]
    [SerializeField] private float dodgeDuration = 0.30f;
    [SerializeField] private float dodgePeakSpeed = 12.5f;
    [SerializeField] private AnimationCurve dodgeCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("检测与视觉反馈")]
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private Transform weaponPivot; // 可选：白盒阶段旋转一下示意挥砍
    [SerializeField] private DummyTarget[] resetTargets;
    [SerializeField] private bool showDebugHUD = true;

    private CharacterController cc;
    private FighterState state = FighterState.Idle;
    private AttackData currentAttack;
    private int comboIndex = -1;
    private float stateTimer = 0f;
    private float verticalVel = 0f;

    // 必须用 Time.unscaledTime 记录输入时间戳，防止顿帧期间吞键
    private float lastAttackPressTime = -99f;
    private float lastDodgePressTime = -99f;
    private string lastTriggerNote = "None";

    // 单次挥砍去重集合 & 非分配缓存
    private readonly HashSet<Collider> hitThisSwing = new HashSet<Collider>();
    private readonly Collider[] overlapBuffer = new Collider[16];

    private Vector3 dodgeDir = Vector3.forward;
    private Vector3 spawnPos;
    private Quaternion spawnRot;

    private float CurrentBufferWindow => useTunedMode ? tunedBufferWindow : 0f;
    private AttackData[] ActiveCombo => useTunedMode ? tunedCombo : rawCombo;

    private void Awake()
    {
        cc = GetComponent<CharacterController>();
        spawnPos = transform.position;
        spawnRot = transform.rotation;
    }

    private void Update()
    {
        // 热键：F1 切换 Raw/Tuned，R 键一键重置位置和木桩（录视频神器）
        if (Input.GetKeyDown(KeyCode.F1))
        {
            useTunedMode = !useTunedMode;
            ForceReturnToIdle();
            lastTriggerNote = useTunedMode ? "Switched -> TUNED" : "Switched -> RAW";
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetDemoScene();
        }

        // 记录原始按键时间戳
        if (Input.GetMouseButtonDown(0))
            lastAttackPressTime = Time.unscaledTime;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift))
            lastDodgePressTime = Time.unscaledTime;

        Vector3 moveInput = ReadMoveInput();
        Vector3 horizontalMotion = Vector3.zero;

        switch (state)
        {
            case FighterState.Idle:
                horizontalMotion = UpdateIdle(moveInput);
                break;
            case FighterState.Attack:
                horizontalMotion = UpdateAttack(moveInput);
                break;
            case FighterState.Dodge:
                horizontalMotion = UpdateDodge();
                break;
        }

        // 简易重力
        if (cc.isGrounded && verticalVel < 0f) verticalVel = -2f;
        verticalVel += gravity * Time.deltaTime;
        horizontalMotion.y = verticalVel;

        cc.Move(horizontalMotion * Time.deltaTime);
    }

    private Vector3 ReadMoveInput()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 dir = new Vector3(h, 0f, v);
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        return dir;
    }

    private bool HasBufferedInput(float pressTime)
    {
        float window = CurrentBufferWindow;
        if (window <= 0f)
        {
            // RAW 模式无缓冲，仅当帧有效
            return Mathf.Abs(Time.unscaledTime - pressTime) < 0.001f;
        }
        return (Time.unscaledTime - pressTime) <= window;
    }

    private Vector3 UpdateIdle(Vector3 moveInput)
    {
        // 闪避优先级高于攻击
        if (HasBufferedInput(lastDodgePressTime))
        {
            lastDodgePressTime = -99f;
            StartDodge(moveInput);
            return Vector3.zero;
        }
        if (HasBufferedInput(lastAttackPressTime))
        {
            lastAttackPressTime = -99f;
            StartAttack(0, moveInput);
            return Vector3.zero;
        }

        if (moveInput.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveInput, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        if (weaponPivot != null)
            weaponPivot.localRotation = Quaternion.Slerp(weaponPivot.localRotation, Quaternion.identity, 1f - Mathf.Exp(-12f * Time.deltaTime));

        return moveInput * moveSpeed;
    }

    private void StartAttack(int nextIndex, Vector3 moveInput)
    {
        AttackData[] combo = ActiveCombo;
        if (combo == null || combo.Length == 0) return;

        comboIndex = Mathf.Clamp(nextIndex, 0, combo.Length - 1);
        currentAttack = combo[comboIndex];
        state = FighterState.Attack;
        stateTimer = 0f;
        hitThisSwing.Clear();

        if (moveInput.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(moveInput, Vector3.up);
    }

    private Vector3 UpdateAttack(Vector3 moveInput)
    {
        stateTimer += Time.deltaTime;

        // 1. 判定阶段（Active Window）
        float activeStart = currentAttack.startupDuration;
        float activeEnd = activeStart + currentAttack.activeDuration;
        if (stateTimer >= activeStart && stateTimer <= activeEnd)
        {
            PerformHitCheck();
        }

        // 白盒简易挥砍示意（左右交替扫动，接入真实 Animator 后可删除这段）
        if (weaponPivot != null)
        {
            float p = Mathf.Clamp01(stateTimer / Mathf.Max(currentAttack.TotalDuration, 0.01f));
            float side = (comboIndex % 2 == 0) ? 1f : -1f;
            float yaw = Mathf.Lerp(-75f * side, 75f * side, p);
            weaponPivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // 2. 闪避 Cancel 窗口（优先级高于派生连击）
        if (stateTimer >= currentAttack.dodgeCancelStart && HasBufferedInput(lastDodgePressTime))
        {
            lastDodgePressTime = -99f;
            lastAttackPressTime = -99f;
            lastTriggerNote = $"Dodge Cancel @ {stateTimer:F2}s";
            StartDodge(moveInput);
            return Vector3.zero;
        }

        // 3. 下一段连击派生 Cancel 窗口
        bool hasNext = (comboIndex + 1) < ActiveCombo.Length;
        if (hasNext && stateTimer >= currentAttack.comboCancelStart && HasBufferedInput(lastAttackPressTime))
        {
            lastAttackPressTime = -99f;
            lastTriggerNote = $"Combo {comboIndex + 1}->{comboIndex + 2} (Buffered)";
            StartAttack(comboIndex + 1, moveInput);
            return Vector3.zero;
        }

        // 4. 攻击自然结束
        if (stateTimer >= currentAttack.TotalDuration)
        {
            ForceReturnToIdle();
            return Vector3.zero;
        }

        // 5. 攻击位移冲量平滑衰减
        if (stateTimer <= currentAttack.impulseDuration && currentAttack.impulseDuration > 0f)
        {
            float t = Mathf.Clamp01(stateTimer / currentAttack.impulseDuration);
            float speed = currentAttack.forwardSpeed * currentAttack.impulseCurve.Evaluate(t);
            return transform.forward * speed;
        }

        return Vector3.zero;
    }

    private void StartDodge(Vector3 moveInput)
    {
        // 离开攻击状态时立刻清理命中缓存，防止残留判定
        hitThisSwing.Clear();
        currentAttack = null;
        comboIndex = -1;

        state = FighterState.Dodge;
        stateTimer = 0f;
        dodgeDir = moveInput.sqrMagnitude > 0.01f ? moveInput : transform.forward;
        transform.rotation = Quaternion.LookRotation(dodgeDir, Vector3.up);
    }

    private Vector3 UpdateDodge()
    {
        stateTimer += Time.deltaTime;
        if (stateTimer >= dodgeDuration)
        {
            ForceReturnToIdle();
            return Vector3.zero;
        }
        float t = Mathf.Clamp01(stateTimer / Mathf.Max(dodgeDuration, 0.01f));
        return dodgeDir * (dodgePeakSpeed * dodgeCurve.Evaluate(t));
    }

    private void PerformHitCheck()
    {
        Vector3 center = transform.TransformPoint(currentAttack.hitboxLocalOffset);
        // 注意：OverlapBox 第二个参数是半尺寸（halfExtents），必须 * 0.5f
        int count = Physics.OverlapBoxNonAlloc(
            center,
            currentAttack.hitboxFullSize * 0.5f,
            overlapBuffer,
            transform.rotation,
            enemyLayer
        );

        bool hitNewTarget = false;
        for (int i = 0; i < count; i++)
        {
            Collider col = overlapBuffer[i];
            if (col == null || hitThisSwing.Contains(col)) continue;

            hitThisSwing.Add(col);
            hitNewTarget = true;

            DummyTarget dummy = col.GetComponentInParent<DummyTarget>();
            if (dummy != null)
            {
                dummy.OnHit(transform.position, currentAttack.damage, currentAttack.knockbackTiltAngle);
            }
        }

        if (hitNewTarget && HitFeedback.Instance != null)
        {
            HitFeedback.Instance.TriggerHitStop(currentAttack.hitStopDuration);
            HitFeedback.Instance.TriggerShake(currentAttack.shakeAmplitude, currentAttack.shakeDuration);
        }
    }

    private void ForceReturnToIdle()
    {
        state = FighterState.Idle;
        currentAttack = null;
        comboIndex = -1;
        stateTimer = 0f;
        hitThisSwing.Clear();
    }

    private void ResetDemoScene()
    {
        ForceReturnToIdle();
        cc.enabled = false;
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        cc.enabled = true;
        verticalVel = 0f;
        lastAttackPressTime = -99f;
        lastDodgePressTime = -99f;
        lastTriggerNote = "Scene Reset";
        if (resetTargets != null)
        {
            foreach (var d in resetTargets)
                if (d != null) d.ResetDummy();
        }
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying || state != FighterState.Attack || currentAttack == null) return;

        float activeStart = currentAttack.startupDuration;
        float activeEnd = activeStart + currentAttack.activeDuration;

        if (stateTimer < activeStart) Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.35f);       // 前摇：黄
        else if (stateTimer <= activeEnd) Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.5f);  // 判定：红
        else Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.3f);                                // 后摇：青

        Gizmos.matrix = Matrix4x4.TRS(
            transform.TransformPoint(currentAttack.hitboxLocalOffset),
            transform.rotation,
            Vector3.one
        );
        Gizmos.DrawCube(Vector3.zero, currentAttack.hitboxFullSize);
        Gizmos.DrawWireCube(Vector3.zero, currentAttack.hitboxFullSize);
    }

    private void OnGUI()
    {
        if (!showDebugHUD) return;
        GUIStyle boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.UpperLeft };
        string phase = "—";
        string cancelFlag = "—";

        if (state == FighterState.Attack && currentAttack != null)
        {
            if (stateTimer < currentAttack.startupDuration) phase = "Startup (前摇)";
            else if (stateTimer <= currentAttack.startupDuration + currentAttack.activeDuration) phase = "ACTIVE (判定中)";
            else phase = "Recovery (后摇)";

            cancelFlag = $"Combo:{(stateTimer >= currentAttack.comboCancelStart ? "ON" : "OFF")} | Dodge:{(stateTimer >= currentAttack.dodgeCancelStart ? "ON" : "OFF")}";
        }

        string modeLabel = useTunedMode ? "TUNED (调优后)" : "RAW (调优前)";
        string info =
            $"[F1] Mode: {modeLabel}    [R] Reset\n" +
            $"State: {state}  |  Atk: {(currentAttack != null ? currentAttack.attackName : "None")}\n" +
            $"Phase: {phase}  ({stateTimer:F2}s)\n" +
            $"Cancel: {cancelFlag}\n" +
            $"Buffer Window: {CurrentBufferWindow:F2}s\n" +
            $"Last Event: {lastTriggerNote}";

        GUI.Box(new Rect(18, Screen.height - 158, 430, 140), info, boxStyle);
    }
}
