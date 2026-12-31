// Fades only this opponent's Standard materials and restores its shared palette on reset.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class DefeatFade
{
    private readonly Renderer[] pieces;
    private readonly Material[][] originals;
    private readonly Dictionary<Material, Material> transparent = new Dictionary<Material, Material>();
    private bool hidden;

    public DefeatFade(Renderer[] pieces)
    {
        this.pieces = pieces;
        originals = new Material[pieces.Length][];
        for (int i = 0; i < pieces.Length; i++) originals[i] = pieces[i].sharedMaterials;
    }

    public void Begin()
    {
        for (int i = 0; i < pieces.Length; i++)
        {
            var slots = (Material[])originals[i].Clone();
            for (int j = 0; j < slots.Length; j++)
            {
                Material source = slots[j];
                if (!transparent.TryGetValue(source, out var copy))
                {
                    copy = new Material(source);
                    copy.SetOverrideTag("RenderType", "Transparent");
                    copy.SetFloat("_Mode", 2f);
                    copy.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    copy.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    copy.SetInt("_ZWrite", 0);
                    copy.EnableKeyword("_ALPHABLEND_ON");
                    copy.renderQueue = (int)RenderQueue.Transparent;
                    transparent.Add(source, copy);
                }
                slots[j] = copy;
            }
            pieces[i].sharedMaterials = slots;
        }
    }

    public void SetOpacity(float alpha)
    {
        if (hidden) return;
        foreach (var pair in transparent)
        {
            Color color = pair.Key.color;
            color.a *= alpha;
            pair.Value.color = color;
        }
        if (alpha > 0f) return;
        foreach (var piece in pieces) piece.enabled = false;
        hidden = true;
    }

    public void Restore()
    {
        if (transparent.Count == 0) return;
        for (int i = 0; i < pieces.Length; i++)
        {
            if (!pieces[i]) continue;
            pieces[i].sharedMaterials = originals[i];
            pieces[i].enabled = true;
        }
        foreach (var copy in transparent.Values) Object.Destroy(copy);
        transparent.Clear();
        hidden = false;
    }
}
