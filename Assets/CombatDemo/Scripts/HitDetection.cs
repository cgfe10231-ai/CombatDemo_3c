// Queries the attack box and records colliders hit per swing.
using System.Collections.Generic;
using UnityEngine;

internal sealed class HitDetection
{
    private readonly HashSet<DummyTarget> hitThisSwing = new HashSet<DummyTarget>();
    private readonly Collider[] overlapBuffer = new Collider[16];
    public void Clear() => hitThisSwing.Clear();
    public void Check(Transform transform, Vector3 attackerPosition, AttackData currentAttack, LayerMask enemyLayer,
        bool light, MoveSequence sequence, bool usesTunedDamage)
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
        bool brokeArmor = false;
        bool hitArmor = false;
        for (int i = 0; i < count; i++)
        {
            Collider col = overlapBuffer[i];
            if (!col) continue;
            DummyTarget target = col.GetComponentInParent<DummyTarget>();
            if (!target || target.Health <= 0 || !hitThisSwing.Add(target)) continue;
            float armorBefore = target.Armor;
            if (!target.ReceiveStrike(attackerPosition, center, currentAttack, light, sequence, usesTunedDamage))
                continue;
            hitNewTarget = true;
            brokeArmor |= armorBefore > 0f && target.Armor <= 0f;
            hitArmor |= armorBefore > 0f && target.Armor > 0f;
        }

        if (hitNewTarget && HitFeedback.Instance)
            HitFeedback.Instance.TriggerPlayerImpact(light, hitArmor, brokeArmor, usesTunedDamage, currentAttack);
    }
}
