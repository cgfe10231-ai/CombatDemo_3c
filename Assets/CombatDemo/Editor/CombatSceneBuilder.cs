// Builds the whitebox scene and its actors.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal static class CombatSceneBuilder
{
    private const string RootDir = "Assets/CombatDemo";
    private const string DataDir = RootDir + "/Data";
    private const string MatDir = RootDir + "/Materials";
    private const string SceneDir = RootDir + "/Scenes";
    private const string ScenePath = SceneDir + "/CombatDemo.unity";
    public static void BuildDemo()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(MatDir);
        Directory.CreateDirectory(SceneDir);
        AssetDatabase.Refresh();

        int enemyLayer = EnsureLayer("Enemy");
        bool isURP = GraphicsSettings.currentRenderPipeline != null;
        string colorProp = isURP ? "_BaseColor" : "_Color";

        // 1. 生成 1m x 1m 棋盘格贴图与材质（Plane 缩放 5 -> 50m，Tiling 25 -> 每格 1m）
        Texture2D gridTex = CombatMaterials.CreateOrLoadCheckerTexture(MatDir + "/GridTex.png");
        Material groundMat = CombatMaterials.CreateOrUpdateMaterial(MatDir + "/Mat_Ground.mat", new Color(0.88f, 0.88f, 0.88f), isURP, gridTex, new Vector2(25f, 25f));
        Material playerMat = CombatMaterials.CreateOrUpdateMaterial(MatDir + "/Mat_Player.mat", new Color(0.18f, 0.55f, 0.85f), isURP);
        Material visorMat = CombatMaterials.CreateOrUpdateMaterial(MatDir + "/Mat_Visor.mat", new Color(0.92f, 0.98f, 1.0f), isURP);
        Material bladeMat = CombatMaterials.CreateOrUpdateMaterial(MatDir + "/Mat_Blade.mat", new Color(0.98f, 0.72f, 0.22f), isURP);
        Material dummyMat = CombatMaterials.CreateOrUpdateMaterial(MatDir + "/Mat_Dummy.mat", new Color(0.82f, 0.28f, 0.28f), isURP);
        Material trailMat = CombatMaterials.CreateOrUpdateTrailMaterial(MatDir + "/Mat_Trail.mat");
        CombatAttackAssets.Load(out var rawAssets, out var tunedAssets, out var easeOutCurve);
        // 3. 新建干净场景
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 灯光
        GameObject lightGo = new GameObject("Directional Light");
        Light dirLight = lightGo.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.intensity = 1.2f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.52f);

        // 地面
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(5f, 1f, 5f);
        ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

        // 木桩 1 & 2（根节点在脚底 y=0，受击时从地面底座后仰）
        DummyTarget dummy1 = CreateDummy("Dummy_1", new Vector3(0f, 0f, 7f), enemyLayer, dummyMat, colorProp);

        // Player
        GameObject player = new GameObject("Player");
        player.transform.position = Vector3.zero;
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.radius = 0.4f;
        cc.height = 1.8f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        // 角色胶囊体外观（去掉自带 Collider 避免和 CC 冲突）
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Visual";
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        visual.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
        Object.DestroyImmediate(visual.GetComponent<CapsuleCollider>());
        visual.GetComponent<MeshRenderer>().sharedMaterial = playerMat;

        // 朝向条（白盒阶段一眼看出面向）
        GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visor.name = "Visor";
        visor.transform.SetParent(player.transform, false);
        visor.transform.localPosition = new Vector3(0f, 1.45f, 0.36f);
        visor.transform.localScale = new Vector3(0.42f, 0.14f, 0.18f);
        Object.DestroyImmediate(visor.GetComponent<BoxCollider>());
        visor.GetComponent<MeshRenderer>().sharedMaterial = visorMat;

        // 武器枢轴 + 刀身 + 刀光拖尾
        GameObject weaponPivot = new GameObject("WeaponPivot");
        weaponPivot.transform.SetParent(player.transform, false);
        weaponPivot.transform.localPosition = new Vector3(0f, 1.1f, 0.25f);

        GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blade.name = "Blade";
        blade.transform.SetParent(weaponPivot.transform, false);
        blade.transform.localPosition = new Vector3(0f, 0f, 0.85f);
        blade.transform.localScale = new Vector3(0.12f, 0.08f, 1.5f);
        Object.DestroyImmediate(blade.GetComponent<BoxCollider>());
        blade.GetComponent<MeshRenderer>().sharedMaterial = bladeMat;

        GameObject trailTip = new GameObject("TrailTip");
        trailTip.transform.SetParent(weaponPivot.transform, false);
        trailTip.transform.localPosition = new Vector3(0f, 0f, 1.55f);
        TrailRenderer trail = trailTip.AddComponent<TrailRenderer>();
        trail.time = 0.16f;
        trail.startWidth = 0.30f;
        trail.endWidth = 0.02f;
        trail.minVertexDistance = 0.04f;
        trail.sharedMaterial = trailMat;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.9f, 0.45f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.12f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        trail.colorGradient = g;

        CombatSceneWiring.Player(player, weaponPivot, dummy1, enemyLayer, rawAssets, tunedAssets, easeOutCurve);
        // 三层相机结构：CameraRig -> ShakePivot -> Main Camera
        GameObject camRig = new GameObject("CameraRig");
        camRig.transform.position = new Vector3(0f, 5.2f, -6.2f);
        CombatSceneWiring.Camera(camRig, player);
        GameObject shakePivot = new GameObject("ShakePivot");
        shakePivot.transform.SetParent(camRig.transform, false);
        shakePivot.transform.localPosition = Vector3.zero;

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(shakePivot.transform, false);
        camGo.transform.localPosition = Vector3.zero;
        camGo.transform.localEulerAngles = new Vector3(31f, 0f, 0f);
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.14f, 0.16f, 0.20f);
        camGo.AddComponent<AudioListener>();

        // GameManager -> HitFeedback
        GameObject gm = new GameObject("GameManager");
        CombatSceneWiring.Feedback(gm, shakePivot);
        FighterView.PoseGuard(FighterView.Player(player.transform, weaponPivot.transform));
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
    }
    private static DummyTarget CreateDummy(string name, Vector3 pos, int enemyLayer, Material mat, string colorProp)
    {
        GameObject root = new GameObject(name);
        root.transform.position = pos;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.layer = enemyLayer;
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);
        MeshRenderer mr = body.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;

        DummyTarget dt = root.AddComponent<DummyTarget>();
        SerializedObject so = new SerializedObject(dt);
        so.FindProperty("bodyRenderer").objectReferenceValue = mr;
        so.FindProperty("colorPropertyName").stringValue = colorProp;
        so.ApplyModifiedProperties();
        FighterView.PoseGuard(FighterView.Enemy(root.transform, mr));
        return dt;
    }

    private static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing != -1) return existing;

        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return 0;

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty sp = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        Debug.LogError("没有空余 Layer 槽位，请手动在 Project Settings -> Tags and Layers 添加 Enemy。");
        return 0;
    }
}
