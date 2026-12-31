// Captures the spawn pose and restores the scene actors.
using UnityEngine;

internal sealed class DemoReset
{
    private Vector3 spawnPos;
    private Quaternion spawnRot;
    public DemoReset(Transform transform)
    {
        spawnPos = transform.position;
        spawnRot = transform.rotation;
    }
    public void Restore(CharacterMotor motor, DummyTarget[] resetTargets)
    {
        motor.Restore(spawnPos, spawnRot);
        if (resetTargets != null)
        {
            foreach (var d in resetTargets)
                if (d != null) d.ResetDummy();
        }
    }
}
