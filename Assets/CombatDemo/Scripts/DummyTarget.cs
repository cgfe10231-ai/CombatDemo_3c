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

    [Header("生命与护甲")]
    [SerializeField, Min(1)] private float maxHealth = 500f;
    [SerializeField, Min(0)] private float maxArmor = 100f;
    [SerializeField, Range(0,1)] private float chipRatio = 0.1f;
    [SerializeField, Min(1)] private float armorBreak = 100f;
    [Header("五击效果")]
    [SerializeField, Min(1)] private float strongDamageMultiplier = 2f;
    [SerializeField, Min(1)] private int markLayers = 5;
    [SerializeField, Min(0)] private float markDamage = 7f;
    [SerializeField, Min(0)] private float launchHeight = 0.8f;
    [SerializeField, Min(0f), InspectorName("击飞后退距离（米）")] private float launchDistance = 1.35f;
    [Header("横移")]
    [SerializeField, Min(0)] private float patrolRadius = 0.5f;
    [SerializeField, Min(0)] private float patrolSpeed = 0.7f;
    public float Health { get; private set; }
    public float Armor { get; private set; }
    public float ConvertedArmor { get; private set; }
    public int Stacks { get; private set; }
    public float MaxHealth => maxHealth;
    public float MaxArmor { get; private set; }
    private BossSword sword;

    internal void ConvertHealthToArmor(float ratio)
    {
        float amount = Health * ratio;
        Health -= amount;
        Armor += amount;
        ConvertedArmor += amount;
        MaxArmor = Armor;
    }
    [Header("倒地消失")]
    [SerializeField, Min(.05f)] private float fallDuration = .32f;
    [SerializeField, Min(.05f)] private float fadeDuration = 1.1f;
    private readonly DamageNumbers numbers = new DamageNumbers();
    private void OnGUI() => numbers.Draw();
    private float deathTime;
    private Quaternion fallStart, fallEnd;
    private float fallStartY;
    private CapsuleCollider hurtBody;
    private DefeatFade fade;
    private CombatController opponent;
    private const float LaunchDuration = .5f;
    private float airTime;
    private Vector3 launchDirection;
    internal bool IsAirborne => airTime > 0f;
    private Quaternion facing;
    public void Track(CombatController player)
    {
        opponent = player;
        if (visual != null) BindSword();
    }

    private void BindSword()
    {
        if (!sword) sword = GetComponent<BossSword>();
        if (!sword) sword = gameObject.AddComponent<BossSword>();
        sword.Bind(this, opponent, visual);
    }
    private WeaponVisual visual;
    private MaterialPropertyBlock mpb;
    private int colorPropId;
    private Renderer[] armor;
    [SerializeField, InspectorName("受击回正时间（秒）"), Min(.01f)] private float recoilDuration = .18f;
    [SerializeField, InspectorName("轻击受击角度"), Range(0f, 50f)] private float lightRecoil = 12f;
    [SerializeField, InspectorName("重击受击角度"), Range(0f, 50f)] private float heavyRecoil = 26f;
    [SerializeField, InspectorName("高踢受击角度"), Range(0f, 60f)] private float kickRecoil = 38f;
    private Vector3 recoilDirection;
    private float recoilAngle, recoilRemaining;
    private float flashTimer = 0f;

    private Quaternion initialLocalRot;
    private Vector3 initialPos;

    private void Awake()
    {
        initialLocalRot = transform.localRotation;
        initialPos = transform.position;
        RestoreVitals();
    }

    private void OnEnable()
    {
        Transform model = FighterView.Enemy(transform, bodyRenderer);
        visual = new WeaponVisual(model);
        visual.Pose(CombatController.FighterState.Idle, 0f, null, -1, 0f);
        armor = model.GetComponentsInChildren<Renderer>();
        hurtBody = GetComponentInChildren<CapsuleCollider>();
        fade = new DefeatFade(armor);
        mpb = new MaterialPropertyBlock();
        colorPropId = Shader.PropertyToID(colorPropertyName);
        if (Health <= 0f) fade.Begin();
        if (opponent) BindSword();
    }

    internal bool ReceiveStrike(Vector3 attacker, Vector3 contact, AttackData attack, bool light,
        MoveSequence sequence, bool usesTunedDamage)
    {
        if (Health <= 0f || (sword && sword.TryEvade())) return false;
        bool hadArmor = Armor > 0f;
        if (sequence.BreaksArmor)
        {
            Armor = Mathf.Max(0f, Armor - armorBreak);
            ConvertedArmor = Mathf.Max(0f, ConvertedArmor - armorBreak);
        }
        float damage = attack.damage * (!usesTunedDamage && sequence.Name == "高伤慢速" ? strongDamageMultiplier : 1f);
        damage *= Armor > 0f ? chipRatio : 1f;
        if (light && Stacks > 0)
        {
            Stacks--;
            damage += markDamage;
        }
        float before = Health;
        Health = Mathf.Max(0f, before - damage);
        numbers.Add(contact, before - Health, !light);
        if (sequence.Name == "交替出拳") Stacks = markLayers;
        if (Health <= 0f)
        {
            if (sword) sword.Defeat();
            BeginDefeat(attacker);
            return true;
        }
        OnHit(attacker, attack.knockbackTiltAngle, sequence.Name == "高位踢颅" ? kickRecoil : light ? lightRecoil : heavyRecoil);
        if (sequence.Name == "击飞" && Armor <= 0f)
        {
            launchDirection = recoilDirection;
            if (!IsAirborne) airTime = LaunchDuration;
        }
        if (hadArmor && Armor <= 0f && sword) sword.ArmorBroken();
        return true;
    }

    private void BeginDefeat(Vector3 attacker)
    {
        Vector3 away = Vector3.ProjectOnPlane(transform.position - attacker, Vector3.up).normalized;
        if (away.sqrMagnitude < .01f) away = transform.forward;
        fallStart = transform.rotation;
        fallEnd = Quaternion.AngleAxis(87f, Vector3.Cross(Vector3.up, away)) * facing;
        fallStartY = transform.position.y;
        deathTime = 0f;
        Flash(false);
        if (hurtBody) hurtBody.enabled = false;
        fade.Begin();
    }

    private void TickDefeat()
    {
        deathTime += Time.deltaTime;
        float fall = Mathf.SmoothStep(0f, 1f, deathTime / fallDuration);
        transform.rotation = Quaternion.Slerp(fallStart, fallEnd, fall);
        var position = transform.position;
        position.y = Mathf.Lerp(fallStartY, initialPos.y + .13f, fall);
        transform.position = position;
        fade.SetOpacity(1f - Mathf.Clamp01((deathTime - fallDuration) / fadeDuration));
    }

    private void OnDisable() => fade?.Restore();

    private void RestoreVitals()
    {
        numbers.Clear();
        Health = maxHealth;
        Armor = MaxArmor = maxArmor;
        ConvertedArmor = 0f;
        if (sword) sword.ResetCombat();
        Stacks = 0;
        facing = initialLocalRot;
        airTime = 0f;
    }

    private void TickMovement()
    {
        bool walking = (!sword || !sword.OwnsMotion) && Health > 0f && patrolRadius > 0f && patrolSpeed > 0f && airTime <= 0f;
        Vector3 position = transform.position;
        if (walking)
        {
            Vector3 centre = opponent && opponent.InEncounter ? opponent.transform.position : initialPos;
            Vector3 radial = position - centre;
            radial.y = 0f;
            float distance = radial.magnitude;
            Vector3 outward = distance > 0.001f ? radial / distance : Vector3.right;
            float radius = opponent && opponent.InEncounter ? 1.45f : patrolRadius;
            Vector3 tangent = Vector3.Cross(Vector3.up, outward);
            Vector3 direction = (tangent + outward * Mathf.Clamp((radius - distance) * 3f, -3f, 3f)).normalized;
            position += direction * (patrolSpeed * Time.deltaTime);
            // The model faces local -Z in the imported enemy hierarchy.
            facing = Quaternion.LookRotation(opponent && opponent.InEncounter ? outward : -direction);
        }
        float before = airTime;
        airTime = Mathf.Max(0f, airTime - Time.deltaTime);
        position += launchDirection * (launchDistance * (before - airTime) / LaunchDuration);
        float t = airTime / LaunchDuration;
        position.y = initialPos.y + 4f * t * (1f - t) * launchHeight;
        transform.position = position;
        float speed = before > 0f ? 0f : walking ? patrolSpeed : sword ? sword.ApproachSpeed : 0f;
        visual.Pose(CombatController.FighterState.Idle, 0f, null, -1, speed);
    }

    private void OnHit(Vector3 attackerPos, float tiltAngle, float boneAngle)
    {
        flashTimer = flashDuration;
        Flash(true);

        Vector3 pushDir = (transform.position - attackerPos);
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude < 0.0001f) pushDir = transform.forward;
        pushDir.Normalize();
        recoilDirection = pushDir;
        recoilRemaining = recoilDuration;
        recoilAngle = boneAngle;
        visual.PoseRecoil(recoilDirection, recoilAngle);

        Vector3 tiltAxis = Vector3.Cross(Vector3.up, pushDir);
        transform.localRotation = Quaternion.AngleAxis(tiltAngle, tiltAxis) * facing;
    }

    public void ResetDummy()
    {
        fade.Restore();
        if (hurtBody) hurtBody.enabled = true;
        RestoreVitals();
        transform.position = initialPos;
        transform.localRotation = initialLocalRot;
        recoilRemaining = 0f;
        visual.Pose(CombatController.FighterState.Idle, 0f, null, -1, 0f);
        flashTimer = 0f;
        Flash(false);
    }

    private void Update()
    {
        if (Health <= 0f)
        {
            TickDefeat();
            return;
        }
        TickMovement();
        recoilRemaining = Mathf.Max(0f, recoilRemaining - Time.deltaTime);
        if (recoilRemaining > 0f)
            visual.PoseRecoil(recoilDirection, recoilAngle * Mathf.SmoothStep(0f, 1f, recoilRemaining / recoilDuration));
        if (flashTimer > 0f)
        {
            flashTimer -= Time.unscaledDeltaTime;
            if (flashTimer <= 0f)
                Flash(false);
        }

        if (sword && sword.OwnsMotion) facing = sword.Facing;
        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            facing,
            1f - Mathf.Exp(-tiltRecoverSpeed * Time.deltaTime)
        );
        if (sword) sword.DrawPose();
    }

    private void Flash(bool active)
    {
        mpb.SetColor(colorPropId, hitColor);
        foreach (Renderer piece in armor)
            piece.SetPropertyBlock(active ? mpb : null);
    }
}
