// Imports articulated low-poly fighters from ordered cross sections.
using System.Collections.Generic;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

[ScriptedImporter(2, "fighter")]
public sealed class FighterImporter : ScriptedImporter
{
    [System.Serializable]
    private class Model
    {
        public string[] colors;
        public Part[] parts;
    }

    [System.Serializable]
    private class Part
    {
        public string name, parent;
        public Vector3 offset;
        public float angle;
        public Section[] sections;
    }

    [System.Serializable]
    private class Section
    {
        public int color, sides;
        public Ring[] rings;
    }

    [System.Serializable]
    private class Ring
    {
        public Vector3 center;
        public float width, depth;
    }

    public override void OnImportAsset(AssetImportContext context)
    {
        Model model = JsonUtility.FromJson<Model>(File.ReadAllText(context.assetPath));
        var root = new GameObject(Path.GetFileNameWithoutExtension(context.assetPath));
        context.AddObjectToAsset("root", root);
        var joints = new Dictionary<string, Transform> { [""] = root.transform };
        Material[] palette = CreatePalette(context, model.colors);
        foreach (Part part in model.parts)
        {
            var joint = new GameObject(part.name);
            joint.transform.SetParent(joints[part.parent], false);
            joint.transform.localPosition = part.offset;
            joint.transform.localRotation = Quaternion.Euler(part.angle, 0f, 0f);
            joints.Add(part.name, joint.transform);
            if (part.sections.Length > 0) BuildPart(context, joint, part, palette);
        }
        context.SetMainObject(root);
    }

    private static Material[] CreatePalette(AssetImportContext context, string[] colors)
    {
        Shader shader = Shader.Find(GraphicsSettings.currentRenderPipeline == null
            ? "Standard" : "Universal Render Pipeline/Lit");
        var materials = new Material[colors.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            ColorUtility.TryParseHtmlString("#" + colors[i], out Color color);
            materials[i] = new Material(shader) { name = "Armor" + i, color = color };
            context.AddObjectToAsset("material" + i, materials[i]);
        }
        return materials;
    }

    private static void BuildPart(AssetImportContext context, GameObject joint, Part part, Material[] palette)
    {
        var vertices = new List<Vector3>();
        var indices = new Dictionary<int, List<int>>();
        foreach (Section section in part.sections)
        {
            if (!indices.TryGetValue(section.color, out var triangles))
            {
                triangles = new List<int>();
                indices.Add(section.color, triangles);
            }
            AppendSection(section, vertices, triangles);
        }
        var mesh = new Mesh { name = part.name };
        mesh.SetVertices(vertices);
        mesh.subMeshCount = indices.Count;
        var materials = new List<Material>();
        foreach (var pair in indices)
        {
            mesh.SetTriangles(pair.Value, materials.Count);
            materials.Add(palette[pair.Key]);
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        context.AddObjectToAsset("mesh" + part.name, mesh);
        joint.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
    }

    private static void AppendSection(Section section, List<Vector3> vertices, List<int> indices)
    {
        int count = section.sides;
        int first = vertices.Count;
        foreach (Ring ring in section.rings)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2f * Mathf.PI / count;
                vertices.Add(ring.center + new Vector3(
                    Mathf.Sin(angle) * ring.width, 0f, Mathf.Cos(angle) * ring.depth));
            }
        }

        int last = vertices.Count - count;
        for (int row = first; row < last; row += count)
        {
            for (int i = 0; i < count; i++)
            {
                int a = row + i;
                int b = row + (i + 1) % count;
                indices.AddRange(new[] { a, b, b + count, a, b + count, a + count });
            }
        }
        for (int i = 1; i < count - 1; i++)
        {
            indices.AddRange(new[] { first, first + i + 1, first + i, last, last + i, last + i + 1 });
        }
    }
}
