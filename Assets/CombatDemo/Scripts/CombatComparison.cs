// Runs deterministic input-buffer and camera comparisons with the shipped attack assets.
#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class CombatComparison
{
    [MenuItem("CombatDemo/测试/对比输入缓冲与命中镜头")]
    public static void Run()
    {
        float now = Time.unscaledTime;
        CheckStopWindow();
        Check(!DodgeController.CanContinueCombo(.149f, .30f), "dodge combo before halfway");
        Check(DodgeController.CanContinueCombo(.15f, .30f), "dodge combo opens at halfway");
        Check(DodgeController.CanContinueCombo(.299f, .30f), "dodge combo before end");
        Check(!DodgeController.CanContinueCombo(.30f, .30f), "dodge combo closes at end");
        foreach (bool tuned in new[] { false, true })
        {
            var mode = tuned ? "Tuned" : "Raw";
            float window = tuned ? .22f : 0f;
            var input = new CombatInput();
            input.Record(true, false, false, Vector3.zero, now - .12f);
            Check(input.HasAttack(window) == tuned, mode + " attack at 120ms");
            input.ClearAttack();
            input.Record(false, true, true, Vector3.zero, now - .25f);
            Check(!input.HasAttack(window) && !input.HasDodge(window), mode + " expired at 250ms");
            input.Record(true, false, false, Vector3.zero, float.PositiveInfinity);
            input.Record(false, true, false, Vector3.right, now);
            Check(input.HasAttack(window) && !input.ConsumeHeavy(out _, out _), mode + " reserved light");
            Check(input.HasAttack(window) && input.ConsumeHeavy(out Vector3 cursor, out _) && cursor == Vector3.right,
                mode + " queued heavy");
            Check(!input.HasAttack(window), mode + " queue consumed once");
            float light = Impact(mode, 1);
            float heavy = Impact(mode, 3);
            Check(tuned ? heavy > light && light > 0f : light == 0f && heavy == 0f, mode + " impact strength");
            Debug.Log($"CombatComparison {mode}: 120ms buffered={tuned}, 250ms expired, light={light:F3}m heavy={heavy:F3}m");
        }
        Debug.Log("CombatComparison PASS");
    }

    private static void CheckStopWindow()
    {
        var stop = new HitStop();
        float start = Time.unscaledTime;
        float previous = Time.timeScale;
        try
        {
            stop.Begin(.05f);
            Check(!stop.AcceptsInputAt(start + .024f), "before late input window");
            Check(stop.AcceptsInputAt(start + .025f), "late window opens");
            Check(stop.AcceptsInputAt(start + .049f), "late window still open");
            Check(!stop.AcceptsInputAt(start + .05f), "freeze ends");
        }
        finally { stop.Restore(); }
        Check(Time.timeScale == previous, "restore time scale");
    }

    private static float Impact(string mode, int slot)
    {
        var asset = AssetDatabase.LoadAssetAtPath<AttackData>($"Assets/CombatDemo/Data/ATK_{mode}_{slot}.asset");
        Check(asset, mode + " attack asset");
        var pivot = new GameObject("Impact comparison");
        try
        {
            var camera = new CameraShake();
            Vector3 rest = new Vector3(.1f, 2f, -3f);
            pivot.transform.localPosition = rest;
            camera.Capture(pivot.transform);
            camera.TriggerShake(pivot.transform, asset.shakeAmplitude, asset.shakeDuration);
            float distance = Vector3.Distance(rest, pivot.transform.localPosition);
            camera.TriggerShake(pivot.transform, asset.shakeAmplitude, asset.shakeDuration);
            Check(Mathf.Approximately(distance, Vector3.Distance(rest, pivot.transform.localPosition)), "repeated impact");
            camera.Restore(pivot.transform);
            Check(pivot.transform.localPosition == rest, "rest position");
            return distance;
        }
        finally { UnityEngine.Object.DestroyImmediate(pivot); }
    }

    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException("CombatComparison failed: " + name);
    }
}
#endif
