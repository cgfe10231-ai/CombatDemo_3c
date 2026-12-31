// Applies player movement, rotation and gravity.
using UnityEngine;

internal sealed class CharacterMotor
{
    private CharacterController cc;
    private float verticalVel = 0f;
    private Transform transform => cc.transform;
    public CharacterMotor(CharacterController controller) => cc = controller;
    private DummyTarget opponent;
    private CapsuleCollider opponentBody;

    public void BindOpponent(DummyTarget target)
    {
        opponent = target;
        opponentBody = target.GetComponentInChildren<CapsuleCollider>();
        if (opponentBody) Physics.IgnoreCollision(cc, opponentBody, true);
    }

    // Actor-to-actor contact slides in the ground plane; world contacts still use cc.Move.
    private Vector3 SlidePastOpponent(Vector3 delta)
    {
        if (!opponentBody || !opponentBody.enabled || !opponent || opponent.Health <= 0f ||
            cc.bounds.min.y >= opponentBody.bounds.max.y || cc.bounds.max.y <= opponentBody.bounds.min.y) return delta;
        Vector3 offset = Vector3.ProjectOnPlane(cc.bounds.center - opponentBody.bounds.center, Vector3.up);
        float radius = cc.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z)
            + opponentBody.radius * Mathf.Max(opponentBody.transform.lossyScale.x, opponentBody.transform.lossyScale.z);
        float length = delta.magnitude;
        if (length <= .00001f) return delta;
        Vector3 dir = delta / length;
        float projection = Vector3.Dot(offset, dir);
        if (projection >= 0f) return delta;
        float discriminant = projection * projection - (offset.sqrMagnitude - radius * radius);
        if (discriminant <= 0f) return delta;
        float travel = Mathf.Max(0f, -projection - Mathf.Sqrt(discriminant));
        if (travel >= length) return delta;
        Vector3 normal = (offset + dir * travel).normalized;
        return dir * travel + Vector3.ProjectOnPlane(dir * (length - travel), normal);
    }

    public void Face(Vector3 direction) => transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    public void Turn(Vector3 moveInput)
    {
        if (moveInput.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveInput, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }
    }
    public void Move(Vector3 horizontalMotion, float gravity)
    {
        if (cc.isGrounded && verticalVel < 0f) verticalVel = -2f;
        verticalVel += gravity * Time.deltaTime;
        Vector3 delta = SlidePastOpponent(horizontalMotion * Time.deltaTime);
        delta.y = verticalVel * Time.deltaTime;
        cc.Move(delta);
    }
    public void Restore(Vector3 spawnPos, Quaternion spawnRot)
    {
        cc.enabled = false;
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        cc.enabled = true;
        verticalVel = 0f;
    }
}
