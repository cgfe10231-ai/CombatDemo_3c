// Creates scene materials and checker texture.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal static class CombatMaterials
{
    internal static Texture2D CreateOrLoadCheckerTexture(string path)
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

    internal static Material CreateOrUpdateMaterial(string path, Color color, bool isURP, Texture2D tex = null, Vector2? tiling = null)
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

    internal static Material CreateOrUpdateTrailMaterial(string path)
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
