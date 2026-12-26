using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared skidmark mesh. A ring buffer of quads; each wheel appends segments while sliding.
/// One renderer exists per material so all cars batch into a single draw call.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TireMarksRenderer : MonoBehaviour
{
    static readonly Dictionary<Material, TireMarksRenderer> renderers = new Dictionary<Material, TireMarksRenderer>();
    static Material defaultMaterial;

    int maxMarks = 1024;
    TireMarkMode mode = TireMarkMode.Fading;
    float fadeTime = 12f;

    Vector3[] vertices;
    Vector3[] normals;
    Color32[] colors;
    Vector2[] uvs;
    int[] triangles;
    float[] birthTime;
    byte[] baseAlpha;
    int next;
    bool dirty;
    Mesh mesh;

    public static TireMarksRenderer Get(Material material, int maxMarks, TireMarkMode mode)
    {
        if (material == null)
        {
            if (defaultMaterial == null)
            {
                defaultMaterial = new Material(Shader.Find("Sprites/Default")) { name = "TireMarks (default)" };
                defaultMaterial.color = new Color(0.08f, 0.08f, 0.08f, 1f);
            }
            material = defaultMaterial;
        }
        if (renderers.TryGetValue(material, out var r) && r != null) return r;

        var go = new GameObject("TireMarks_" + material.name);
        r = go.AddComponent<TireMarksRenderer>();
        r.Init(material, Mathf.Max(64, maxMarks), mode);
        renderers[material] = r;
        return r;
    }

    void Init(Material material, int count, TireMarkMode m)
    {
        maxMarks = count;
        mode = m;
        vertices = new Vector3[maxMarks * 4];
        normals = new Vector3[maxMarks * 4];
        colors = new Color32[maxMarks * 4];
        uvs = new Vector2[maxMarks * 4];
        triangles = new int[maxMarks * 6];
        birthTime = new float[maxMarks];
        baseAlpha = new byte[maxMarks];
        for (int i = 0; i < maxMarks; i++)
        {
            int v = i * 4, t = i * 6;
            triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
            triangles[t + 3] = v + 2; triangles[t + 4] = v + 3; triangles[t + 5] = v + 1;
            uvs[v] = new Vector2(0, 0); uvs[v + 1] = new Vector2(1, 0);
            uvs[v + 2] = new Vector2(0, 1); uvs[v + 3] = new Vector2(1, 1);
        }
        mesh = new Mesh { name = "TireMarks" };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.colors32 = colors;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
        GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = GetComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    /// <summary>
    /// Adds a quad from the previous point to the new one.
    /// Returns the new left/right edge to be passed in as "previous" next time.
    /// </summary>
    public void AddSegment(Vector3 fromLeft, Vector3 fromRight, Vector3 toPoint, Vector3 normal,
        Vector3 sideDir, float width, float intensity, out Vector3 newLeft, out Vector3 newRight)
    {
        Vector3 half = sideDir.normalized * (width * 0.5f);
        newLeft = toPoint - half;
        newRight = toPoint + half;

        int i = next;
        next = (next + 1) % maxMarks;
        int v = i * 4;
        vertices[v] = fromLeft;
        vertices[v + 1] = fromRight;
        vertices[v + 2] = newLeft;
        vertices[v + 3] = newRight;
        normals[v] = normals[v + 1] = normals[v + 2] = normals[v + 3] = normal;
        byte a = (byte)(Mathf.Clamp01(intensity) * 255f);
        var c = new Color32(255, 255, 255, a);
        colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;
        birthTime[i] = Time.time;
        baseAlpha[i] = a;
        dirty = true;
    }

    void LateUpdate()
    {
        if (mode == TireMarkMode.Fading)
        {
            float now = Time.time;
            for (int i = 0; i < maxMarks; i++)
            {
                if (baseAlpha[i] == 0) continue;
                float k = 1f - (now - birthTime[i]) / fadeTime;
                if (k <= 0f)
                {
                    baseAlpha[i] = 0;
                    int v0 = i * 4;
                    vertices[v0] = vertices[v0 + 1] = vertices[v0 + 2] = vertices[v0 + 3] = Vector3.zero;
                    colors[v0] = colors[v0 + 1] = colors[v0 + 2] = colors[v0 + 3] = new Color32(0, 0, 0, 0);
                    dirty = true;
                    continue;
                }
                byte a = (byte)(baseAlpha[i] * k);
                int v = i * 4;
                if (colors[v].a != a)
                {
                    var c = new Color32(255, 255, 255, a);
                    colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;
                    dirty = true;
                }
            }
        }

        if (!dirty) return;
        dirty = false;
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.colors32 = colors;
    }

    void OnDestroy()
    {
        var keys = new List<Material>();
        foreach (var kv in renderers) if (kv.Value == this) keys.Add(kv.Key);
        foreach (var k in keys) renderers.Remove(k);
        if (mesh != null) Destroy(mesh);
    }
}
