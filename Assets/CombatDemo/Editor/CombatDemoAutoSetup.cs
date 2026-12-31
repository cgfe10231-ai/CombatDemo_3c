// Exposes the original scene setup menu.
using UnityEditor;

public static class CombatDemoAutoSetup
{
    [MenuItem("CombatDemo/1. 一键搭建白盒场景与全部参数")]
    public static void BuildDemo()
    {
        CombatSceneBuilder.BuildDemo();
        const string ScenePath = "Assets/CombatDemo/Scenes/CombatDemo.unity";
        EditorUtility.DisplayDialog(
            "搭建完成",
            "白盒场景与 6 个 AttackData 参数资产已生成：\n" + ScenePath + "\n\n" +
            "直接点击顶部 Play 按钮即可测试：\n" +
            "WASD 移动 | 左键轻击 | 右键重击 | Shift 闪避\n" +
            "F1 切换 RAW/TUNED | R 重置\n\n" +
            "提示：请点亮 Game 窗口右上角的 Gizmos 按钮以显示判定框！",
            "开测"
        );
    }
}
