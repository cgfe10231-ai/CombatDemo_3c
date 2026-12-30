using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class CombatDemoAutoSetup
{
    private const string RootDir = "Assets/CombatDemo";
    private const string DataDir = RootDir + "/Data";
    private const string MatDir = RootDir + "/Materials";
    private const string SceneDir = RootDir + "/Scenes";
    private const string ScenePath = SceneDir + "/CombatDemo.unity";

    [MenuItem("CombatDemo/1. 一键搭建白盒场景与全部参数")]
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
        Texture2D gridTex = CreateOrLoadCheckerTexture(MatDir + "/GridTex.png");
        Material groundMat = CreateOrUpdateMaterial(MatDir + "/Mat_Ground.mat", new Color(0.88f, 0.88f, 0.88f), isURP, gridTex, new Vector2(25f, 25f));
        Material playerMat = CreateOrUpdateMaterial(MatDir + "/Mat_Player.mat", new Color(0.18f, 0.55f, 0.85f), isURP);
        Material visorMat = CreateOrUpdateMaterial(MatDir + "/Mat_Visor.mat", new Color(0.92f, 0.98f, 1.0f), isURP);
        Material bladeMat = CreateOrUpdateMaterial(MatDir + "/Mat_Blade.mat", new Color(0.98f, 0.72f, 0.22f), isURP);
        Material dummyMat = CreateOrUpdateMaterial(MatDir + "/Mat_Dummy.mat", new Color(0.82f, 0.28f, 0.28f), isURP);
        Material trailMat = CreateOrUpdateTrailMaterial(MatDir + "/Mat_Trail.mat");

        // 2. 创建/更新 6 个 AttackData 参数资产（Raw x3 + Tuned x3）
        AnimationCurve flatCurve = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        AnimationCurve easeOutCurve = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -2.2f),
            new Keyframe(0.35f, 0.45f, -1.0f, -1.0f),
            new Keyframe(1f, 0f, -0.2f, 0f)
        );

        AttackData[] rawAssets = new AttackData[3];
        rawAssets[0] = CreateOrUpdateAttack(DataDir + "/ATK_Raw_1.asset", "Raw_1", 0.250f, 0.100f, 0.380f, 0.700f, 0.730f, 0f, 0f, flatCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.5f, 1.2f, 1.9f), 0f, 0f, 0f, 0f, 20f);
        rawAssets[1] = CreateOrUpdateAttack(DataDir + "/ATK_Raw_2.asset", "Raw_2", 0.250f, 0.100f, 0.380f, 0.700f, 0.730f, 0f, 0f, flatCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.5f, 1.2f, 1.9f), 0f, 0f, 0f, 0f, 20f);
        rawAssets[2] = CreateOrUpdateAttack(DataDir + "/ATK_Raw_3.asset", "Raw_3", 0.250f, 0.100f, 0.380f, 0.700f, 0.730f, 0f, 0f, flatCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.5f, 1.2f, 1.9f), 0f, 0f, 0f, 0f, 20f);

        AttackData[] tunedAssets = new AttackData[3];
        tunedAssets[0] = CreateOrUpdateAttack(DataDir + "/ATK_Tuned_1.asset", "Light_1", 0.117f, 0.083f, 0.200f, 0.217f, 0.167f, 4.5f, 0.16f, easeOutCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.7f, 1.2f, 2.0f), 0.045f, 0.10f, 0.08f, 10f, 20f);
        tunedAssets[1] = CreateOrUpdateAttack(DataDir + "/ATK_Tuned_2.asset", "Light_2", 0.100f, 0.083f, 0.217f, 0.200f, 0.167f, 5.2f, 0.16f, easeOutCurve, new Vector3(0f, 1f, 1.25f), new Vector3(1.8f, 1.2f, 2.1f), 0.050f, 0.12f, 0.09f, 12f, 25f);
        tunedAssets[2] = CreateOrUpdateAttack(DataDir + "/ATK_Tuned_3.asset", "Heavy_3", 0.183f, 0.117f, 0.317f, 0.617f, 0.283f, 7.5f, 0.22f, easeOutCurve, new Vector3(0f, 1f, 1.45f), new Vector3(2.2f, 1.4f, 2.5f), 0.095f, 0.24f, 0.16f, 24f, 45f);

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
        DummyTarget dummy1 = CreateDummy("Dummy_1", new Vector3(0f, 0f, 2.2f), enemyLayer, dummyMat, colorProp);
        DummyTarget dummy2 = CreateDummy("Dummy_2", new Vector3(1.6f, 0f, 2.8f), enemyLayer, dummyMat, colorProp);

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

        // 挂载 CombatController 并自动接线
        CombatController combat = player.AddComponent<CombatController>();
        SerializedObject combatSo = new SerializedObject(combat);
        SetObjectArray(combatSo.FindProperty("rawCombo"), rawAssets);
        SetObjectArray(combatSo.FindProperty("tunedCombo"), tunedAssets);
        combatSo.FindProperty("useTunedMode").boolValue = true;
        combatSo.FindProperty("tunedBufferWindow").floatValue = 0.22f;
        combatSo.FindProperty("dodgeCurve").animationCurveValue = easeOutCurve;
        combatSo.FindProperty("enemyLayer").intValue = 1 << enemyLayer;
        combatSo.FindProperty("weaponPivot").objectReferenceValue = weaponPivot.transform;
        SetObjectArray(combatSo.FindProperty("resetTargets"), new Object[] { dummy1, dummy2 });
        combatSo.FindProperty("showDebugHUD").boolValue = true;
        combatSo.ApplyModifiedProperties();

        // 三层相机结构：CameraRig -> ShakePivot -> Main Camera
        GameObject camRig = new GameObject("CameraRig");
        camRig.transform.position = new Vector3(0f, 5.2f, -6.2f);
        CameraFollow camFollow = camRig.AddComponent<CameraFollow>();
        SerializedObject followSo = new SerializedObject(camFollow);
        followSo.FindProperty("target").objectReferenceValue = player.transform;
        followSo.FindProperty("offset").vector3Value = new Vector3(0f, 5.2f, -6.2f);
        followSo.FindProperty("smoothSpeed").floatValue = 10f;
        followSo.ApplyModifiedProperties();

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
        HitFeedback hf = gm.AddComponent<HitFeedback>();
        SerializedObject hfSo = new SerializedObject(hf);
        hfSo.FindProperty("shakePivot").objectReferenceValue = shakePivot.transform;
        hfSo.FindProperty("hitStopTimeScale").floatValue = 0.02f;
        hfSo.ApplyModifiedProperties();

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        EditorUtility.DisplayDialog(
            "搭建完成",
            "白盒场景与 6 个 AttackData 参数资产已生成：\n" + ScenePath + "\n\n" +
            "直接点击顶部 Play 按钮即可测试：\n" +
            "WASD 移动 | 鼠标左键 攻击 | 空格/Shift 闪避\n" +
            "F1 切换 RAW/TUNED | R 重置\n\n" +
            "提示：请点亮 Game 窗口右上角的 Gizmos 按钮以显示判定框！",
            "开测"
        );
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

    private static void SetObjectArray(SerializedProperty prop, Object[] items)
    {
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static AttackData CreateOrUpdateAttack(
        string path, string atkName,
        float startup, float active, float recovery,
        float comboCancel, float dodgeCancel,
        float fwdSpeed, float impulseDur, AnimationCurve curve,
        Vector3 boxOffset, Vector3 boxSize,
        float hitStop, float shakeAmp, float shakeDur,
        float tilt, float damage)
    {
        AttackData asset = AssetDatabase.LoadAssetAtPath<AttackData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<AttackData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.attackName = atkName;
        asset.startupDuration = startup;
        asset.activeDuration = active;
        asset.recoveryDuration = recovery;
        asset.comboCancelStart = comboCancel;
        asset.dodgeCancelStart = dodgeCancel;
        asset.forwardSpeed = fwdSpeed;
        asset.impulseDuration = impulseDur;
        asset.impulseCurve = curve;
        asset.hitboxLocalOffset = boxOffset;
        asset.hitboxFullSize = boxSize;
        asset.hitStopDuration = hitStop;
        asset.shakeAmplitude = shakeAmp;
        asset.shakeDuration = shakeDur;
        asset.knockbackTiltAngle = tilt;
        asset.damage = damage;

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static Texture2D CreateOrLoadCheckerTexture(string path)
    {
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        const int size = 256;
        const int half = size / 2;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color c1 = new Color(0.55f, 0.57f, 0.60f, 1f);
        Color c2 = new Color(0.42f, 0.44f, 0.47f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool light = ((x < half) == (y < half));
                tex.SetPixel(x, y, light ? c1 : c2);
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material CreateOrUpdateMaterial(string path, Color color, bool isURP, Texture2D tex = null, Vector2? tiling = null)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = isURP ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        string colorProp = isURP ? "_BaseColor" : "_Color";
        string texProp = isURP ? "_BaseMap" : "_MainTex";

        if (mat.HasProperty(colorProp)) mat.SetColor(colorProp, color);
        if (tex != null && mat.HasProperty(texProp))
        {
            mat.SetTexture(texProp, tex);
            if (tiling.HasValue) mat.SetTextureScale(texProp, tiling.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateTrailMaterial(string path)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
