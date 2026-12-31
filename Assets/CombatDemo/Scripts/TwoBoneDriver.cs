// Solves the ProceduralAnimation hand/foot target and pole contracts on the Unity skeleton.
using UnityEngine;

internal sealed class TwoBoneDriver
{
    private readonly Transform upper, lower, end;
    public Transform End => end;
    private readonly float firstLength, secondLength;

    public TwoBoneDriver(Transform upper, string lowerName, string endName)
    {
        this.upper = upper;
        lower = upper.Find(lowerName);
        end = lower.Find(endName);
        firstLength = lower.localPosition.magnitude;
        secondLength = end.localPosition.magnitude;
    }

    public void Solve(Transform frame, Vector3 localGoal, Vector3 localPole, Quaternion rotation)
    {
        Vector3 origin = upper.position;
        Vector3 toGoal = frame.TransformPoint(localGoal) - origin;
        Vector3 axis = toGoal.sqrMagnitude > 1e-8f ? toGoal.normalized : frame.forward;
        float scale = Mathf.Abs(frame.lossyScale.x);
        float a = firstLength * scale, b = secondLength * scale;
        float reach = Mathf.Clamp(toGoal.magnitude, Mathf.Abs(a - b) + 0.0001f, a + b - 0.0001f);
        Vector3 bend = Vector3.ProjectOnPlane(frame.TransformPoint(localPole) - origin, axis);
        if (bend.sqrMagnitude < 1e-8f)
            bend = Vector3.ProjectOnPlane(Mathf.Abs(Vector3.Dot(axis, frame.up)) < 0.9f ? frame.up : frame.right, axis);
        float along = (a * a - b * b + reach * reach) / (2f * reach);
        Vector3 joint = origin + axis * along + bend.normalized * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Aim(upper, frame.rotation, joint - origin);
        Aim(lower, frame.rotation, origin + axis * reach - joint);
        end.rotation = frame.rotation * rotation;
    }

    private static void Aim(Transform bone, Quaternion basis, Vector3 direction)
    {
        bone.rotation = Quaternion.FromToRotation(basis * Vector3.down, direction) * basis;
    }
}
