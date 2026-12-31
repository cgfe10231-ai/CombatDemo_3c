// Migrates the demo scene to persistent character visuals when opened in Edit Mode.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class FighterSceneSetup
{
    private const string DemoPath = "Assets/CombatDemo/Scenes/CombatDemo.unity";

    static FighterSceneSetup()
    {
        EditorApplication.delayCall += Install;
        EditorSceneManager.sceneOpened += (scene, mode) => Queue(scene);
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += Install;
        };
    }

    private static void Queue(Scene scene)
    {
        if (scene.path == DemoPath) EditorApplication.delayCall += Install;
    }

    [MenuItem("CombatDemo/2. 装配人形外观")]
    private static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = SceneManager.GetSceneByPath(DemoPath);
        if (!scene.IsValid() || !scene.isLoaded) return;
        bool canSave = !scene.isDirty;
        bool changed = false;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform actor = root.transform;
            Transform model;
            if (root.TryGetComponent<CombatController>(out _) && !actor.Find("Striker"))
                model = FighterView.Player(actor, actor.Find("WeaponPivot"));
            else if (root.TryGetComponent<DummyTarget>(out _) && !actor.Find("Sentinel"))
                model = FighterView.Enemy(actor, actor.Find("Body")?.GetComponent<Renderer>());
            else
                continue;
            FighterView.PoseGuard(model);
            changed = true;
        }
        if (!changed) return;
        EditorSceneManager.MarkSceneDirty(scene);
        if (canSave) EditorSceneManager.SaveScene(scene);
    }
}
