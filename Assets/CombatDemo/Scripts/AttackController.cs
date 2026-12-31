// Evaluates attack phases and cancel windows.


internal static class AttackController
{
    public static bool Active(AttackData currentAttack, float stateTimer)
    {
        float activeStart = currentAttack.startupDuration;
        float activeEnd = activeStart + currentAttack.activeDuration;
        return stateTimer >= activeStart && stateTimer <= activeEnd;
    }
    public static bool CanDodge(AttackData attack, float time) => time >= attack.dodgeCancelStart;
    // Slots 0 and 1 are light strikes. Slot 2 is reserved for explicit heavy input.
    public const int HeavyIndex = 2;
}
