// Schedules combat states and owns scene configuration.
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class CombatController : MonoBehaviour
{
    public enum FighterState { Idle, Attack, Dodge, Stagger, Defeated }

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
    [SerializeField] private float dodgePeakSpeed = 20f;
    [SerializeField] private AnimationCurve dodgeCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("检测与视觉反馈")]
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private DummyTarget[] resetTargets;
    [SerializeField] private bool showDebugHUD = true;
    private bool recordingView;
    [Header("轻击 · 左键 / 左拳（秒）")]
    [SerializeField, Min(0)] private float lightStartup = 0.117f;
    [SerializeField, Min(0)] private float lightRecovery = 0.20f;
    [Header("重击 · 右键 / 右拳（秒）")]
    [SerializeField, Min(0)] private float heavyStartup = 0.126f;
    [SerializeField, Min(0)] private float heavyRecovery = 0.228f;
    [SerializeField, Range(0f, 1f), InspectorName("出拳时移动速度比例")] private float attackMoveScale = 0.8f;
    [Header("Tuned · 基础伤害")]
    [SerializeField, Min(0), InspectorName("轻击")] private float lightDamage = 13f;
    [SerializeField, Min(0), InspectorName("重击")] private float heavyDamage = 26f;
    [Header("Tuned · 按出招表顺序排列的末击伤害")]
    [SerializeField, Min(0), InspectorName("普通攻击 · 轻")] private float normalFinishDamage = 16f;
    [SerializeField, Min(0), InspectorName("特殊攻击 · 重")] private float armorBreakFinishDamage = 28f;
    [SerializeField, Min(0), InspectorName("击飞 · 轻")] private float launchFinishDamage = 20f;
    [SerializeField, Min(0), InspectorName("高伤慢速 · 重")] private float strongFinishDamage = 48f;
    [SerializeField, Min(0), InspectorName("交替出拳 · 重")] private float alternateFinishDamage = 26f;
    [SerializeField, Min(0), InspectorName("高位踢颅 · 轻键收尾")] private float kickFinishDamage = 28f;
    [Header("连招")]
    [SerializeField, Min(0)] private float comboGrace = 0.28f;
    [SerializeField, Min(1), InspectorName("高伤慢速招式 · 前后摇倍率")] private float slowMultiplier = 1.5f;
    [SerializeField] private DummyTarget boss;
    [SerializeField, InspectorName("Boss 血条显示距离（米）"), Min(0.1f)] private float encounterRadius = 5f;
    public bool InEncounter => boss && boss.Health > 0f &&
        (boss.transform.position - transform.position).sqrMagnitude <= encounterRadius * encounterRadius;
    internal Transform EncounterTarget => InEncounter ? boss.transform : null;
    [Header("出拳瞄准")]
    [SerializeField, Range(0f, 180f)] private float aimCone = 120f;
    [SerializeField, Range(0f, 30f)] private float assistAngle = 12f;
    [SerializeField, Min(0f)] private float assistDistance = 2.5f;
    private bool pendingStopTurn;
    private MoveSequence sequence;
    private AttackData strike;
    private float lastEnd = float.NegativeInfinity;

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
    private WeaponVisual visual;
    private float CurrentBufferWindow => useTunedMode ? tunedBufferWindow : 0f;
    private AttackData[] ActiveCombo => useTunedMode ? tunedCombo : rawCombo;

    [SerializeField, Min(1f)] private float maxPlayerHealth = 100f;
    private float playerHealth, staggerDuration, staggerSpeed;
    private Vector3 staggerDirection;
    internal bool CanFight => playerHealth > 0f;
    internal bool IsDodging => state == FighterState.Dodge;

    internal void ReceiveBossHit(float damage, Vector3 away, float lockTime, float speed)
    {
        if (!CanFight) return;
        playerHealth = Mathf.Max(0f, playerHealth - damage);
        if (lockTime <= 0f && CanFight) return;
        ClearPlayerAction();
        state = CanFight ? FighterState.Stagger : FighterState.Defeated;
        staggerDuration = lockTime;
        staggerSpeed = speed;
        staggerDirection = away;
        visual.PoseStagger(away, 1f, 0f);
    }

    private void ClearPlayerAction()
    {
        ForceReturnToIdle();
        sequence.Clear();
        input.ClearAttack();
        input.ClearDodge();
        pendingStopTurn = false;
    }

    private void UpdateStagger()
    {
        float dt = Time.deltaTime;
        float previous = Mathf.Clamp01(stateTimer / staggerDuration);
        stateTimer += dt;
        float progress = Mathf.Clamp01(stateTimer / staggerDuration);
        if (dt > 0f)
        {
            float distance = staggerSpeed * staggerDuration * (progress - previous) * (2f - previous - progress);
            motor.Move(staggerDirection * (distance / dt), gravity);
        }
        visual.PoseStagger(staggerDirection, 1f - progress, progress);
        if (stateTimer >= staggerDuration) ForceReturnToIdle();
    }

    private Transform strikeBone;
    private bool IsKick => state == FighterState.Attack && sequence.Name == "高位踢颅";

    private void OnEnable()
    {
        sequence = new MoveSequence(Resources.Load<TextAsset>("MoveList"));
        if (!strike) strike = ScriptableObject.CreateInstance<AttackData>();
        ForceReturnToIdle();
        input.ClearAttack();
        input.ClearDodge();
        if (!boss && resetTargets != null && resetTargets.Length > 0) boss = resetTargets[0];
        
        playerHealth = maxPlayerHealth;
        motor = new CharacterMotor(GetComponent<CharacterController>());
        if (boss)
        {
            boss.Track(this);
            motor.BindOpponent(boss);
        }
        reset = new DemoReset(transform);
        visual = new WeaponVisual(FighterView.Player(transform, weaponPivot));
    }

    private void Update()
    {
        // 热键：F1 切换 Raw/Tuned，R 键一键重置位置和木桩（录视频神器）
        HitFeedback feedback = HitFeedback.Instance;
        if (input.ToggleRecordingView) recordingView = !recordingView;
        if ((input.SwitchMode || input.Reset) && feedback) feedback.ReleaseStop();
        if (input.SwitchMode)
        {
            input.ClearAttack();
            input.ClearDodge();
            sequence.Clear();
            useTunedMode = !useTunedMode;
            if (CanFight && state != FighterState.Stagger) ForceReturnToIdle();
            lastTriggerNote = useTunedMode ? "Switched -> TUNED" : "Switched -> RAW";
        }
        if (input.Reset)
        {
            ResetDemoScene();
        }

        if (!CanFight) return;
        if (state == FighterState.Stagger)
        {
            UpdateStagger();
            return;
        }

        Vector3 moveInput = input.ReadMoveInput();
        if (feedback && feedback.Frozen)
        {
            if (input.TurnRequested) pendingStopTurn = true;
            if (feedback.AcceptsInput) input.Sample(true);
            return;
        }
        if (pendingStopTurn && state == FighterState.Attack && moveInput.sqrMagnitude > .01f)
            motor.Face(moveInput);
        pendingStopTurn = false;
        input.Sample();
        if (input.TurnRequested && state == FighterState.Attack) motor.Face(moveInput);
        Vector3 horizontalMotion = Vector3.zero;

        bool advancingAttack = state == FighterState.Attack;
        switch (state)
        {
            case FighterState.Idle:
                horizontalMotion = UpdateIdle(moveInput);
                break;
            case FighterState.Attack:
                horizontalMotion = moveInput * (moveSpeed * attackMoveScale);
                motor.Move(horizontalMotion, gravity);
                UpdateAttack(moveInput, horizontalMotion.magnitude);
                break;
            case FighterState.Dodge:
                horizontalMotion = UpdateDodge(moveInput);
                break;
        }
        if (!advancingAttack) motor.Move(horizontalMotion, gravity);
        visual.Pose(state, stateTimer, currentAttack, comboIndex, horizontalMotion.magnitude, IsKick, dodgeDuration);
    }
    private Vector3 UpdateIdle(Vector3 moveInput)
    {
        // 闪避优先级高于攻击
        if (input.HasDodge(CurrentBufferWindow))
        {
            input.ClearDodge();
            input.ClearAttack();
            StartDodge(moveInput);
            return UpdateDodge(moveInput);
        }
        if (input.HasAttack(CurrentBufferWindow))
        {
            if (Time.time - lastEnd > comboGrace) sequence.Clear();
            StartBufferedAttack(moveInput);
            return moveInput * (moveSpeed * attackMoveScale);
        }

        motor.Turn(moveInput);
        return moveInput * moveSpeed;
    }

    private void StartBufferedAttack(Vector3 moveInput)
    {
        bool heavy = input.ConsumeHeavy(out Vector3 cursor, out int clickDirectionVersion);
        bool keyboardWins = input.TurnRequested || clickDirectionVersion != input.DirectionVersion;
        if (keyboardWins && moveInput.sqrMagnitude > .01f) motor.Face(moveInput);
        StartAttack(heavy, cursor, !keyboardWins);
    }

    private void StartAttack(bool heavy, Vector3 cursor, bool useCursor)
    {
        AttackData[] combo = ActiveCombo;
        if (combo == null || combo.Length == 0) return;

        comboIndex = heavy ? AttackController.HeavyIndex : 0;
        if (comboIndex >= combo.Length || !combo[comboIndex]) return;
        sequence.Advance(heavy);
        var source = combo[comboIndex];
        strike.Configure(source, combo[0], heavy ? heavyStartup : lightStartup, heavy ? heavyRecovery : lightRecovery,
            sequence.Name == "高伤慢速" ? slowMultiplier : 1f);
        if (useTunedMode) strike.damage = TunedDamage(heavy);
        currentAttack = strike;
        lastTriggerNote = sequence.Keys + " " + sequence.Name;
        state = FighterState.Attack;
        strikeBone = visual.StrikeBone(heavy, IsKick);
        if (IsKick)
        {
            strike.hitboxLocalOffset = new Vector3(0f, 0f, .08f);
            strike.hitboxFullSize = new Vector3(.22f, .23f, .36f);
        }
        stateTimer = 0f;
        hits.Clear();

        if (useCursor) AimStrike(cursor);
    }

    private float TunedDamage(bool heavy)
    {
        switch (sequence.Name)
        {
            case "普通攻击": return normalFinishDamage;
            case "特殊攻击": return armorBreakFinishDamage;
            case "击飞": return launchFinishDamage;
            case "高伤慢速": return strongFinishDamage;
            case "交替出拳": return alternateFinishDamage;
            case "高位踢颅": return kickFinishDamage;
            default: return heavy ? heavyDamage : lightDamage;
        }
    }

    private void AimStrike(Vector3 cursor)
    {
        Camera camera = Camera.main;
        if (!camera || !camera.pixelRect.Contains(cursor)) return;
        Vector3 origin = transform.position + Vector3.up;
        Ray ray = camera.ScreenPointToRay(cursor);
        if (!new Plane(Vector3.up, origin).Raycast(ray, out float distance)) return;
        Vector3 aim = ray.GetPoint(distance) - origin;
        aim.y = 0f;
        if (aim.sqrMagnitude < .0001f || Vector3.Angle(transform.forward, aim) > aimCone * .5f) return;

        if (boss && boss.Health > 0f)
        {
            Vector3 toward = Vector3.ProjectOnPlane(boss.transform.position - transform.position, Vector3.up);
            if (toward.sqrMagnitude > .0001f && toward.sqrMagnitude <= assistDistance * assistDistance &&
                Vector3.Angle(transform.forward, toward) <= aimCone * .5f &&
                Vector3.Angle(aim, toward) <= assistAngle)
                aim = Vector3.Slerp(aim.normalized, toward.normalized, .5f);
        }
        motor.Face(aim);
    }

    private void UpdateAttack(Vector3 moveInput, float speed)
    {
        float previousTime = stateTimer;
        stateTimer += Time.deltaTime;
        float activeEnd = currentAttack.startupDuration + currentAttack.activeDuration;
        if (stateTimer >= currentAttack.startupDuration && previousTime <= activeEnd)
        {
            visual.Pose(state, Mathf.Min(stateTimer, activeEnd), currentAttack, comboIndex, speed, IsKick, dodgeDuration, false);
            Physics.SyncTransforms();
            hits.Check(strikeBone, transform.position, currentAttack, enemyLayer, comboIndex == 0, sequence,
                useTunedMode);
            if (HitFeedback.Instance && HitFeedback.Instance.Frozen) return;
        }
        // 2. 闪避 Cancel 窗口（优先级高于派生连击）
        if (sequence.Interruptible && AttackController.CanDodge(currentAttack, stateTimer) && input.HasDodge(CurrentBufferWindow))
        {
            input.ClearDodge();
            input.ClearAttack();
            lastTriggerNote = $"Dodge Cancel @ {stateTimer:F2}s";
            StartDodge(moveInput);
            return;
        }

        // 3. 下一段连击派生 Cancel 窗口

        if (input.HasAttack(CurrentBufferWindow) &&
            sequence.Keys.Length < 5 && stateTimer >= currentAttack.comboCancelStart)
        {
            StartBufferedAttack(moveInput);
            return;
        }

        // 4. 攻击自然结束
        if (stateTimer >= currentAttack.TotalDuration)
        {
            lastEnd = Time.time;
            ForceReturnToIdle();
            return;
        }

    }
    private void StartDodge(Vector3 moveInput)
    {
        // 离开攻击状态时立刻清理命中缓存，防止残留判定
        hits.Clear();
        currentAttack = null;
        comboIndex = -1;

        if (state != FighterState.Attack && Time.time - lastEnd > comboGrace) sequence.Clear();
        lastEnd = float.NegativeInfinity;
        state = FighterState.Dodge;
        stateTimer = 0f;
        motor.Face(dodge.Begin(moveInput, transform));
    }

    private Vector3 UpdateDodge(Vector3 moveInput)
    {
        if (input.HasAttack(CurrentBufferWindow))
        {
            // Inputs are consumed immediately during a dodge, before its timer advances.
            if (!DodgeController.CanContinueCombo(stateTimer, dodgeDuration)) sequence.Clear();
            StartBufferedAttack(moveInput);
            return moveInput * (moveSpeed * attackMoveScale);
        }
        float previous = stateTimer;
        stateTimer += Time.deltaTime;
        float dt = Time.deltaTime;
        float covered = Mathf.Min(stateTimer, dodgeDuration) - previous;
        Vector3 velocity = dt > 0f && covered > 0f
            ? dodge.Velocity(previous + covered * 0.5f, dodgeDuration, dodgePeakSpeed, dodgeCurve) * (covered / dt)
            : Vector3.zero;
        if (stateTimer >= dodgeDuration)
        {
            sequence.Clear();
            ForceReturnToIdle();
        }
        return velocity;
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
        sequence.Clear();
        playerHealth = maxPlayerHealth;
        reset.Restore(motor, resetTargets);
        if (boss) motor.BindOpponent(boss);
        input.ClearAttack();
        input.ClearDodge();
        lastTriggerNote = "Scene Reset";
    }
    private void OnDestroy() { if (strike) Destroy(strike); }
#if UNITY_EDITOR
    public static bool GameViewOwnsHud { get; set; }
#endif

    private void OnGUI()
    {
#if UNITY_EDITOR
        if (GameViewOwnsHud) return;
#endif
        DrawCombatHud(new Rect(0f, 0f, Screen.width, Screen.height));
    }

    public void DrawCombatHud(Rect area)
    {
        if (sequence == null || area.width < 80f || area.height < 80f) return;
        MoveListHUD.Draw(sequence.Display, area);
        BossBar.DrawPlayer(playerHealth, maxPlayerHealth, area);
        if (InEncounter) BossBar.Draw(boss, area);
        CombatDebugHUD.Draw(showDebugHUD && !recordingView, state, currentAttack, stateTimer, useTunedMode, CurrentBufferWindow,
            lastTriggerNote, sequence.Interruptible, sequence.Keys.Length < 5, area);
    }
    private void OnDrawGizmos()
    {
        if (!recordingView) CombatDebugGizmos.Draw(strikeBone, state, currentAttack, stateTimer);
    }
}
