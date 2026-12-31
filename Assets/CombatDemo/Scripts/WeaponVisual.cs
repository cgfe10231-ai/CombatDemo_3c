// Converts combat state to live wrist and ankle goals on the ProceduralAnimation 19-bone rig.
using UnityEngine;

internal sealed class WeaponVisual
{
    private readonly Transform frame, pelvis, spine;
    private readonly TwoBoneDriver leftArm, rightArm, leftLeg, rightLeg;
    private float phase;

    public WeaponVisual(Transform model)
    {
        frame = model;
        pelvis = model.Find("root/pelvis");
        spine = pelvis.Find("spine");
        leftArm = Arm("L");
        rightArm = Arm("R");
        leftLeg = Leg("L");
        rightLeg = Leg("R");
    }

    public Transform StrikeBone(bool heavy, bool kick) => kick ? leftLeg.End : heavy ? rightArm.End : leftArm.End;

    private TwoBoneDriver Arm(string side) => new TwoBoneDriver(
        spine.Find("shoulder." + side + "/upper_arm." + side), "forearm." + side, "hand." + side);

    private TwoBoneDriver Leg(string side) => new TwoBoneDriver(
        pelvis.Find("thigh." + side), "shin." + side, "foot." + side);

    public void Pose(CombatController.FighterState state, float time, AttackData attack, int index, float speed, bool highKick = false, float dodgeDuration = .30f, bool advanceStride = true)
    {
        if (state == CombatController.FighterState.Dodge)
        {
            PoseDash(Mathf.Clamp01(time / Mathf.Max(dodgeDuration, .001f)));
            return;
        }
        if (highKick && attack != null)
        {
            PoseHighKick(attack, time);
            return;
        }
        bool moving = speed > 0.01f;
        if (advanceStride) phase = moving ? phase + speed * Time.deltaTime * 3.2f : 0f;
        float step = Mathf.Sin(phase);
        float extension = attack == null ? 0f : Extension(attack, time);
        bool heavy = index == AttackController.HeavyIndex;
        float side = heavy ? 1f : -1f;
        float load = attack != null && time < attack.startupDuration
            ? Mathf.Sin(Mathf.PI * time / Mathf.Max(.001f, attack.startupDuration)) : 0f;
        pelvis.localPosition = new Vector3(-side * .032f * extension,
            .85f - .035f * load - .025f * extension, .085f * extension);
        pelvis.localRotation = Quaternion.Euler(0f, side * (5f * load - 10f * extension), 0f);
        spine.localRotation = Quaternion.Euler(4f * load + 20f * extension,
            side * (7f * load - 19f * extension), side * 3f * extension);
        Punch(leftArm, -1f, index == 0 ? extension : 0f);
        Punch(rightArm, 1f, heavy ? extension : 0f);
        Step(leftLeg, -1f, step, moving ? Mathf.Max(0f, Mathf.Cos(phase)) : 0f);
        Step(rightLeg, 1f, -step, moving ? Mathf.Max(0f, -Mathf.Cos(phase)) : 0f);
    }

    private void PoseHighKick(AttackData attack, float time)
    {
        float preparation = Mathf.Clamp01(time / Mathf.Max(.001f, attack.startupDuration));
        float recovery = Mathf.Clamp01((time - attack.startupDuration - attack.activeDuration)
            / Mathf.Max(.001f, attack.recoveryDuration));
        float chamber = Mathf.SmoothStep(0f, 1f, preparation / .7f)
            * (1f - Mathf.SmoothStep(0f, 1f, (recovery - .35f) / .65f));
        float snap = Mathf.SmoothStep(0f, 1f, (preparation - .7f) / .3f)
            * (1f - Mathf.SmoothStep(0f, 1f, recovery / .35f));

        pelvis.localPosition = new Vector3(.09f * chamber, .85f + .065f * chamber, .04f * snap);
        pelvis.localRotation = Quaternion.Euler(0f, 48f * snap, -16f * chamber);
        spine.localRotation = Quaternion.Euler(-16f * snap, -28f * snap, -12f * chamber);
        rightLeg.Solve(frame, new Vector3(.14f, .07f, -.09f),
            new Vector3(.14f + .28f * chamber, .48f, .48f), Quaternion.Euler(0f, 70f * chamber, 0f));
        Vector3 ankle = Vector3.Lerp(new Vector3(-.14f, .07f, .09f),
            new Vector3(-.34f, .83f, .12f), chamber);
        ankle = Vector3.Lerp(ankle, new Vector3(-.07f, 1.52f, .56f), snap);
        leftLeg.Solve(frame, ankle, new Vector3(-.55f, 1.25f, .54f),
            Quaternion.Euler(-60f * snap, 35f * snap, -35f * chamber));
        Punch(rightArm, 1f, 0f);
        leftArm.Solve(frame, new Vector3(-.19f - .21f * snap, 1.40f - .24f * snap, .24f - .38f * snap),
            new Vector3(-.40f, 1.08f, -.40f), Quaternion.Euler(-90f, 0f, 0f));
    }

    public void PoseRecoil(Vector3 awayWorld, float degrees)
    {
        Vector3 away = frame.InverseTransformDirection(awayWorld);
        spine.localRotation = Quaternion.Euler(degrees * away.z, degrees * away.x * .4f, -degrees * away.x);
        float brace = Mathf.Clamp01(degrees / 32f);
        PoseGuard(leftArm, -1f, brace);
        PoseGuard(rightArm, 1f, brace);
    }

    private void PoseGuard(TwoBoneDriver arm, float side, float brace)
    {
        arm.Solve(frame, new Vector3(side * (.19f + .08f * brace), 1.40f + .09f * brace, .24f - .18f * brace),
            new Vector3(side * .39f, 1.06f, -.40f), Quaternion.Euler(-90f, 0f, 0f));
    }

    private void PoseDash(float t)
    {
        pelvis.localRotation = Quaternion.identity;
        float drive = 1f - Mathf.SmoothStep(0f, 1f, t);
        float stride = Mathf.Sin(t * Mathf.PI);
        pelvis.localPosition = new Vector3(0f, .85f - .21f * drive, .10f * drive);
        spine.localRotation = Quaternion.Euler(36f * drive, -10f * drive, 0f);
        leftLeg.Solve(frame, new Vector3(-.14f, .07f + .15f * stride, .09f + .28f * drive),
            new Vector3(-.14f, .50f, .68f), Quaternion.identity);
        rightLeg.Solve(frame, new Vector3(.14f, .07f + .10f * drive, -.09f - .27f * drive),
            new Vector3(.14f, .40f, .32f), Quaternion.Euler(22f * drive, 0f, 0f));
        leftArm.Solve(frame, new Vector3(-.19f, 1.40f - .26f * drive, .24f - .38f * drive),
            new Vector3(-.34f, 1.05f, -.4f), Quaternion.Euler(-90f, 0f, 0f));
        rightArm.Solve(frame, new Vector3(.19f, 1.40f - .14f * drive, .24f + .12f * drive),
            new Vector3(.34f, 1.05f, -.4f), Quaternion.Euler(-90f, 0f, 0f));
    }

    private void Punch(TwoBoneDriver arm, float side, float t)
    {
        Vector3 wrist = Vector3.Lerp(new Vector3(side * 0.19f, 1.40f, 0.24f),
            new Vector3(side * 0.10f, 1.44f, 0.67f), t);
        arm.Solve(frame, wrist, new Vector3(side * 0.34f, 1.07f, -0.40f), Quaternion.Euler(-90f, 0f, 0f));
    }

    private void Step(TwoBoneDriver leg, float side, float step, float lift)
    {
        leg.Solve(frame, new Vector3(side * 0.14f, 0.07f + lift * 0.065f, step * 0.18f - side * 0.09f),
            new Vector3(side * 0.14f, 0.47f, 0.48f), Quaternion.identity);
    }

    internal static float Extension(AttackData attack, float time)
    {
        if (time < attack.startupDuration)
            return Mathf.SmoothStep(0f, 1f, time / attack.startupDuration);
        return Mathf.SmoothStep(1f, 0f, (time - attack.startupDuration - attack.activeDuration)
            / Mathf.Max(attack.recoveryDuration, 0.001f));
    }
}
