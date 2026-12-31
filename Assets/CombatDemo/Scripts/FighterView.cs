// Installs one articulated visual per actor while keeping the original collision hierarchy.
using UnityEngine;

public static class FighterView
{
    public static Transform Player(Transform actor, Transform weapon)
    {
        Transform model = Mount(actor, "Striker", 0f);
        actor.Find("Visual")?.gameObject.SetActive(false);
        actor.Find("Visor")?.gameObject.SetActive(false);
        if (weapon != null) weapon.gameObject.SetActive(false);
        return model;
    }

    public static Transform Enemy(Transform actor, Renderer body)
    {
        Transform model = Mount(actor, "Sentinel", 180f);
        if (body != null) body.enabled = false;
        return model;
    }

    public static void PoseGuard(Transform model)
    {
        new WeaponVisual(model).Pose(CombatController.FighterState.Idle, 0f, null, -1, 0f);
    }

    private static Transform Mount(Transform actor, string name, float yaw)
    {
        Transform existing = actor.Find(name);
        if (existing != null) return existing;

        GameObject prefab = Resources.Load<GameObject>(name);
        GameObject instance = Object.Instantiate(prefab, actor, false);
        instance.name = name;
        instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return instance.transform;
    }
}
