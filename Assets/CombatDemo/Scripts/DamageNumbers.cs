// Draws short-lived damage values at the world position of confirmed hits.
using System.Collections.Generic;
using UnityEngine;

internal sealed class DamageNumbers
{
    private const float Lifetime = .65f;
    private readonly List<(Vector3 contact, string label, bool heavy, float start, int lane)> hits =
        new List<(Vector3, string, bool, float, int)>();
    private GUIStyle style;
    private int nextLane;

    public void Clear() { hits.Clear(); nextLane = 0; }

    public void Add(Vector3 contact, float damage, bool heavy)
    {
        if (damage <= 0f) return;
        hits.Add((contact, damage.ToString("0.##"), heavy, Time.unscaledTime, nextLane));
        nextLane = (nextLane + 1) % 3;
    }

    public void Draw()
    {
        if (hits.Count == 0 || Event.current.type != EventType.Repaint) return;
        Camera camera = Camera.main;
        if (!camera) return;
        if (style == null) style = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        Color saved = GUI.color;
        for (int i = hits.Count - 1; i >= 0; i--)
        {
            var hit = hits[i];
            float age = (Time.unscaledTime - hit.start) / Lifetime;
            if (age >= 1f) { hits.RemoveAt(i); continue; }
            Vector3 point = camera.WorldToScreenPoint(hit.contact);
            if (point.z <= 0f) continue;
            float scale = Mathf.Clamp(Screen.height / 900f, .7f, 1.6f);
            float x = point.x + (hit.lane - 1) * 23f * scale;
            float y = Screen.height - point.y - (32f + 46f * age) * scale;
            Rect rect = new Rect(x - 56f * scale, y - 20f * scale, 112f * scale, 40f * scale);
            style.fontSize = Mathf.RoundToInt((hit.heavy ? 29 : 23) * scale);
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, (age - .5f) * 2f);
            style.normal.textColor = Color.white;
            GUI.color = new Color(.06f, .04f, .04f, alpha);
            GUI.Label(new Rect(rect.x + 1, rect.y + 2, rect.width, rect.height), hit.label, style);
            GUI.color = hit.heavy ? new Color(1f, .77f, .32f, alpha) : new Color(1f, 1f, 1f, alpha);
            GUI.Label(rect, hit.label, style);
        }
        GUI.color = saved;
    }
}
