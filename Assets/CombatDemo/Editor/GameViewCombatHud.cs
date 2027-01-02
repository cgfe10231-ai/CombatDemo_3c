// Anchors the combat HUD to the editor Game tab, in window coordinates.
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

[InitializeOnLoad]
internal static class GameViewCombatHud
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Type GameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
    private static readonly PropertyInfo ContentRect = GameViewType?.GetProperty("viewInWindow", Flags | BindingFlags.Instance);
    private static readonly MethodInfo MainView = GameViewType?.BaseType?.GetMethod("GetMainPlayModeView", Flags | BindingFlags.Static);
    private static EditorWindow window;
    private static CombatController combat;
    private static IMGUIContainer surface;
    private static double nextLookup;

    static GameViewCombatHud()
    {
        EditorApplication.update += Update;
        AssemblyReloadEvents.beforeAssemblyReload += Detach;
    }

    private static void Update()
    {
        if (!EditorApplication.isPlaying)
        {
            if (surface != null) Detach();
            return;
        }

        if (EditorApplication.timeSinceStartup >= nextLookup)
        {
            nextLookup = EditorApplication.timeSinceStartup + .2;
            EditorWindow active = MainView?.Invoke(null, null) as EditorWindow;
            if (active != window || (surface != null && surface.parent == null)) Detach();
            if (active && active.GetType() == GameViewType && surface == null) Attach(active);
            if (!combat || !combat.isActiveAndEnabled)
                combat = UnityEngine.Object.FindFirstObjectByType<CombatController>();
        }

        if (!window || surface == null) return;
        if (!(ContentRect?.GetValue(window) is Rect rect) || rect.width < 80f || rect.height < 80f)
        {
            CombatController.GameViewOwnsHud = false;
            surface.style.display = DisplayStyle.None;
            return;
        }

        surface.style.display = DisplayStyle.Flex;
        surface.style.left = rect.xMin;
        surface.style.top = rect.yMin;
        surface.style.width = rect.width;
        surface.style.height = rect.height;
        CombatController.GameViewOwnsHud = surface.panel != null && combat && combat.isActiveAndEnabled;
        surface.MarkDirtyRepaint();
    }

    private static void Attach(EditorWindow target)
    {
        window = target;
        surface = new IMGUIContainer(Draw) { pickingMode = PickingMode.Ignore, focusable = false };
        surface.style.position = Position.Absolute;
        window.rootVisualElement.Add(surface);
        surface.BringToFront();
    }

    private static void Draw()
    {
        if (Event.current.type != EventType.Repaint || !CombatController.GameViewOwnsHud || !combat) return;
        combat.DrawCombatHud(new Rect(Vector2.zero, surface.contentRect.size));
    }

    private static void Detach()
    {
        CombatController.GameViewOwnsHud = false;
        surface?.RemoveFromHierarchy();
        surface = null;
        window = null;
        combat = null;
        nextLookup = 0;
    }
}
