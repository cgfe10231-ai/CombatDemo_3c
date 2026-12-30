// Applies player movement, rotation and gravity.
using UnityEngine;

internal sealed class CharacterMotor
{
    private CharacterController cc;
    private float verticalVel = 0f;
    private Transform transform => cc.transform;
    public CharacterMotor(CharacterController controller) => cc = controller;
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
        horizontalMotion.y = verticalVel;

        cc.Move(horizontalMotion * Time.deltaTime);
    }
    public void Restore(Vector3 spawnPos, Quaternion spawnRot)
    {
        cc.enabled = false;
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        cc.enabled = true;
        verticalVel = 0f;
    }
}
