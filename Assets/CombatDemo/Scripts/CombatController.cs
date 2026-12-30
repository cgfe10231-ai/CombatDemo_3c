// Schedules combat states and owns scene configuration.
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
    private FighterState state = FighterState.Idle;
    private AttackData currentAttack;
    private int comboIndex = -1;
    private float stateTimer = 0f;
    private string lastTriggerNote = "None";
    private readonly CombatInput input = new CombatInput();
    private readonly HitDetection hits = new HitDetection();
    private readonly DodgeController dodge = new DodgeController();
    private CharacterMotor motor;
    private DemoReset reset;
    private float CurrentBufferWindow => useTunedMode ? tunedBufferWindow : 0f;
    private AttackData[] ActiveCombo => useTunedMode ? tunedCombo : rawCombo;

    private void Awake()
    {
        motor = new CharacterMotor(GetComponent<CharacterController>());
        reset = new DemoReset(transform);
    }

    private void Update()
    {
        // 热键：F1 切换 Raw/Tuned，R 键一键重置位置和木桩（录视频神器）
        if (input.SwitchMode)
        {
            useTunedMode = !useTunedMode;
            ForceReturnToIdle();
            lastTriggerNote = useTunedMode ? "Switched -> TUNED" : "Switched -> RAW";
        }
        if (input.Reset)
        {
            ResetDemoScene();
        }

        input.Sample();
        Vector3 moveInput = input.ReadMoveInput();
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
        motor.Move(horizontalMotion, gravity);
    }
    private Vector3 UpdateIdle(Vector3 moveInput)
    {
        // 闪避优先级高于攻击
        if (input.HasDodge(CurrentBufferWindow))
        {
            input.ClearDodge();
            StartDodge(moveInput);
            return Vector3.zero;
        }
        if (input.HasAttack(CurrentBufferWindow))
        {
            input.ClearAttack();
            StartAttack(0, moveInput);
            return Vector3.zero;
        }

        motor.Turn(moveInput);
        WeaponVisual.Relax(weaponPivot);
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
        hits.Clear();

        if (moveInput.sqrMagnitude > 0.01f)
            motor.Face(moveInput);
    }

    private Vector3 UpdateAttack(Vector3 moveInput)
    {
        stateTimer += Time.deltaTime;

        if (AttackController.Active(currentAttack, stateTimer))
            hits.Check(transform, currentAttack, enemyLayer);
        WeaponVisual.Swing(weaponPivot, currentAttack, stateTimer, comboIndex);
        // 2. 闪避 Cancel 窗口（优先级高于派生连击）
        if (AttackController.CanDodge(currentAttack, stateTimer) && input.HasDodge(CurrentBufferWindow))
        {
            input.ClearDodge();
            input.ClearAttack();
            lastTriggerNote = $"Dodge Cancel @ {stateTimer:F2}s";
            StartDodge(moveInput);
            return Vector3.zero;
        }

        // 3. 下一段连击派生 Cancel 窗口
        if (AttackController.CanChain(currentAttack, stateTimer, comboIndex, ActiveCombo.Length) && input.HasAttack(CurrentBufferWindow))
        {
            input.ClearAttack();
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

        return AttackController.Impulse(transform, currentAttack, stateTimer);
    }
    private void StartDodge(Vector3 moveInput)
    {
        // 离开攻击状态时立刻清理命中缓存，防止残留判定
        hits.Clear();
        currentAttack = null;
        comboIndex = -1;

        state = FighterState.Dodge;
        stateTimer = 0f;
        motor.Face(dodge.Begin(moveInput, transform));
    }

    private Vector3 UpdateDodge()
    {
        stateTimer += Time.deltaTime;
        if (stateTimer >= dodgeDuration)
        {
            ForceReturnToIdle();
            return Vector3.zero;
        }
        return dodge.Velocity(stateTimer, dodgeDuration, dodgePeakSpeed, dodgeCurve);
    }
    private void ForceReturnToIdle()
    {
        state = FighterState.Idle;
        currentAttack = null;
        comboIndex = -1;
        stateTimer = 0f;
        hits.Clear();
    }

    private void ResetDemoScene()
    {
        ForceReturnToIdle();
        reset.Restore(motor, resetTargets);
        input.ClearAttack();
        input.ClearDodge();
        lastTriggerNote = "Scene Reset";
    }
    private void OnGUI() => CombatDebugHUD.Draw(showDebugHUD, state, currentAttack, stateTimer, useTunedMode, CurrentBufferWindow, lastTriggerNote);
    private void OnDrawGizmos() => CombatDebugGizmos.Draw(transform, state, currentAttack, stateTimer);
}
