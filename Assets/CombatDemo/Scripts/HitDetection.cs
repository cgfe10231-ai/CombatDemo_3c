// Queries the attack box and records colliders hit per swing.
using System.Collections.Generic;
using UnityEngine;

internal sealed class HitDetection
{
    private readonly HashSet<Collider> hitThisSwing = new HashSet<Collider>();
    private readonly Collider[] overlapBuffer = new Collider[16];
    public void Clear() => hitThisSwing.Clear();
    public void Check(Transform transform, AttackData currentAttack, LayerMask enemyLayer)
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
}
