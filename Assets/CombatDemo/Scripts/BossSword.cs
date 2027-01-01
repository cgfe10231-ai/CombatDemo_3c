// Runs the sword boss cycle and resolves its strikes against the player.
using UnityEngine;

[DefaultExecutionOrder(-20)]
public sealed class BossSword : MonoBehaviour
{
    private enum Move { Wait, Thrust, Sweep, Charge, Evade, Counter, Broken }
    [SerializeField, Min(.1f)] private float thrustDamage = 14f, sweepDamage = 18f, chargeDamage = 32f, counterDamage = 12f;
    [SerializeField, Min(.1f)] private float thrustSpeed = 6f, staggerSeconds = .48f, staggerSpeed = 3f;
    [SerializeField, Min(.1f)] private float swordReach = 1.85f, breakSeconds = 6f;
    [SerializeField, Range(0f, 1f)] private float evadeChance = .15f;
    [SerializeField, Range(0f, .95f)] private float healthToArmor = .30f;
    [SerializeField, Min(1f)] private float armoredWindup = 1.4f, armoredDamage = 1.5f;
    [SerializeField, Min(.1f)] private float approachSpeed = 2.6f;
    private DummyTarget boss;
    private CombatController player;
    private WeaponVisual visual;
    private BossSwordDisplay display;
    private Move move;
    private int next;
    private bool hit, powered;
    private float time;
    private Vector3 direction, evadeDirection;
    internal float ApproachSpeed { get; private set; }
    internal bool OwnsMotion => move != Move.Wait || ApproachSpeed > 0f;
    internal Quaternion Facing => Quaternion.LookRotation(-direction);

    internal void Bind(DummyTarget target, CombatController opponent, WeaponVisual pose)
    {
        boss = target;
        player = opponent;
        visual = pose;
        if (display == null) display = new BossSwordDisplay(transform, visual.StrikeBone(true, false));
        ResetCombat();
    }

    internal void ResetCombat()
    {
        next = 0;
        powered = false;
        direction = -transform.forward;
        display?.SetVisible(true);
        Stop();
    }

    internal void Stop()
    {
        Begin(Move.Wait);
        display?.Show(false, false);
    }

    internal void Defeat()
    {
        Stop();
        display?.SetVisible(false);
    }

    private void Begin(Move action)
    {
        move = action;
        time = 0f;
        hit = false;
        ApproachSpeed = 0f;
    }

    internal void ArmorBroken()
    {
        powered = false;
        Begin(Move.Broken);
    }

    internal bool TryEvade()
    {
        if (move == Move.Evade) return true;
        if (!player || !player.CanFight || move != Move.Wait || next != 3 || Random.value >= evadeChance)
            return false;
        Aim();
        evadeDirection = Quaternion.AngleAxis(Random.value < .5f ? -110f : 110f, Vector3.up) * direction;
        Begin(Move.Evade);
        next = 0;
        return true;
    }

    private void Aim()
    {
        Vector3 offset = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
        if (offset.sqrMagnitude > .0001f) direction = offset.normalized;
    }

    private void Update()
    {
        if (!boss || !player || boss.Health <= 0f || !player.CanFight || Time.deltaTime <= 0f) return;
        if (boss.IsAirborne && move != Move.Broken) return;
        float before = time;
        time += Time.deltaTime;
        switch (move)
        {
            case Move.Wait:
                ApproachSpeed = 0f;
                if (!player.InEncounter || Approach() || time < .75f) return;
                if (next == 3)
                {
                    if (time >= 2f) next = 0;
                    return;
                }
                Aim();
                Move action = (Move)((int)Move.Thrust + next++);
                if (action == Move.Charge && !powered)
                {
                    boss.ConvertHealthToArmor(healthToArmor);
                    powered = true;
                }
                Begin(action);
                break;
            case Move.Evade:
                transform.position += evadeDirection * (3.8f * (Mathf.Min(time, .24f) - before));
                if (time >= .24f) { Aim(); Begin(Move.Counter); }
                break;
            case Move.Broken:
                if (time >= breakSeconds) Begin(Move.Wait);
                break;
            default:
                TickStrike(before);
                break;
        }
    }

    private bool Approach()
    {
        Vector3 offset = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
        float threshold = next == 0 ? swordReach + 1.3f : swordReach * .85f;
        float gap = offset.magnitude - threshold;
        if (gap <= 0f) return false;
        Aim();
        ApproachSpeed = approachSpeed;
        transform.position += direction * Mathf.Min(gap, approachSpeed * Time.deltaTime);
        return true;
    }

    private float Windup()
    {
        float baseTime = move == Move.Charge ? 1.1f : move == Move.Sweep ? .55f : .42f;
        return baseTime * (powered ? armoredWindup : 1f);
    }

    private void TickStrike(float before)
    {
        float windup = Windup();
        float active = move == Move.Thrust ? .37f : .22f;
        float end = windup + active;
        if (move == Move.Thrust && time >= windup && before < end)
        {
            float travel = Mathf.Min(end, time) - Mathf.Max(windup, before);
            Vector3 offset = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
            float room = Mathf.Max(0f, Vector3.Dot(offset, direction) - .7f);
            transform.position += direction * Mathf.Min(room, thrustSpeed * travel);
        }
        if (!hit && time >= windup && before <= end && InBladeArc(before, windup, active))
        {
            hit = true;
            bool sweep = move == Move.Sweep;
            float damage = sweep ? sweepDamage : move == Move.Charge ? chargeDamage :
                move == Move.Counter ? counterDamage : thrustDamage;
            Vector3 away = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up).normalized;
            bool heavy = sweep || move == Move.Charge;
            player.ReceiveBossHit(damage * (powered ? armoredDamage : 1f), away,
                heavy ? staggerSeconds : .21f, heavy ? staggerSpeed + 1.3f : 2.1f);
            if (HitFeedback.Instance)
            {
                HitFeedback.Instance.TriggerHitStop(heavy ? .055f : .025f);
                HitFeedback.Instance.TriggerShake(heavy ? .17f : .07f, .115f);
            }
            if (!player.CanFight) { Stop(); return; }
        }
        if (time >= end + .46f) Begin(Move.Wait);
    }

    private bool InBladeArc(float before, float windup, float active)
    {
        if (player.IsDodging || Mathf.Abs(player.transform.position.y - transform.position.y) > 1f) return false;
        Vector3 offset = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
        if (offset.sqrMagnitude > swordReach * swordReach) return false;
        float angle = Vector3.SignedAngle(direction, offset, Vector3.up);
        if (move != Move.Sweep) return Mathf.Abs(angle) <= 28f;
        float from = SweepAngle(before, windup, active);
        float to = SweepAngle(time, windup, active);
        return angle >= from - 15f && angle <= to + 15f;
    }

    private static float SweepAngle(float at, float windup, float active) =>
        Mathf.Lerp(-100f, 100f, (at - windup) / active);

    internal void DrawPose()
    {
        if (display == null || !player) return;
        display.Show(move == Move.Counter, move == Move.Charge && time < Windup());
        if (move == Move.Broken)
        {
            visual.PoseRecoil(-direction, 24f);
            display.Aim(-direction + Vector3.down);
            return;
        }

        float windup = Windup();
        Vector3 bladeDirection = OwnsMotion ? direction : -transform.forward;
        float active = move == Move.Thrust ? .37f : .22f;
        float settle = Mathf.SmoothStep(0f, 1f, (time - windup - active) / .46f);
        // Arrive at the readable anticipation pose before the strike starts.
        float wind = Mathf.SmoothStep(0f, 1f, time / (windup * .65f));
        float load = wind * (1f - Mathf.Clamp01((time - windup) / .09f));
        float drive = Mathf.SmoothStep(0f, 1f, (time - windup) / .06f) * (1f - settle);
        float extension = .11f;
        float turn = 0f;
        Vector3 lift = Vector3.zero;
        if (move == Move.Sweep)
        {
            float angle = (time < windup ? -100f * wind : SweepAngle(time, windup, active)) * (1f - settle);
            bladeDirection = Quaternion.AngleAxis(angle, Vector3.up) * direction;
            extension += .21f * Mathf.Max(load, drive);
            turn = angle / 100f;
            lift = new Vector3(.10f, .10f, 0f) * load;
        }
        else if (move == Move.Thrust || move == Move.Counter || move == Move.Charge)
        {
            extension += .33f * drive - .38f * load;
            turn = .84f * load - .48f * drive;
            if (move == Move.Charge)
            {
                bladeDirection += Vector3.up * (2.7f * load);
                lift = new Vector3(.05f, .53f, -.18f) * load;
            }
        }
        if (move == Move.Evade)
        {
            load = Mathf.Sin(Mathf.PI * Mathf.Clamp01(time / .24f));
            turn = Vector3.Dot(Vector3.Cross(Vector3.up, direction), evadeDirection) * load;
            drive = 0f;
        }
        visual.DrawSwordArm(bladeDirection, extension, lift, turn, load, drive, move != Move.Wait);
        display.Aim(bladeDirection);
    }

    private void OnDestroy() => display?.Dispose();
}
