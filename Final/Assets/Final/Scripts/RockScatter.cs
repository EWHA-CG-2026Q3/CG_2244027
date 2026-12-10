using System.Collections.Generic;
using UnityEngine;

// Random low-poly boulders along the bottom of the cave wall (more at the back).
// Each rock is generated in code: an icosahedron subdivided once, every vertex pushed in or out at random,
// then flat shaded (each triangle gets its own three vertices) with box-projected UVs, so the stone texture
// sits on every facet. Rebuild from the context menu or by changing a value.
[ExecuteAlways]
public class RockScatter : MonoBehaviour
{
    public Material rockMaterial;
    [Range(0, 120)] public int count = 64;
    public float innerRadius = 7.0f, outerRadius = 8.4f;
    public Vector2 sizeRange = new Vector2(0.7f, 2.8f);
    [Range(0f, 0.6f)] public float roughness = 0.32f;
    [Tooltip("Direction with fewer rocks (the entrance / walker start).")]
    public Vector3 openDirection = Vector3.back;
    [Range(0f, 90f)] public float openHalfAngle = 28f;
    public int seed = 11;

    void OnEnable() { if (transform.childCount == 0) Rebuild(); }
    void OnValidate() { if (isActiveAndEnabled) UnityEditor_Delay(); }

    void UnityEditor_Delay()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () => { if (this) Rebuild(); };
#endif
    }

    [ContextMenu("Rebuild rocks")]
    public void Rebuild()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
        var rng = new System.Random(seed);
        float R01() => (float)rng.NextDouble();
        Vector3 open = new Vector3(openDirection.x, 0f, openDirection.z).normalized;
        int placed = 0, guard = 0;
        while (placed < count && guard++ < count * 10)
        {
            float a = R01() * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            if (Vector3.Angle(dir, open) < 16f) continue;                              // the doorway path stays clear
            if (Vector3.Angle(dir, open) < openHalfAngle && R01() < 0.85f) continue;   // keep the entrance mostly clear
            float back = Mathf.Clamp01(Vector3.Dot(dir, -open) * 0.5f + 0.5f);       // 1 at the back wall
            float r = Mathf.Lerp(innerRadius, outerRadius, Mathf.Sqrt(R01()));
            float size = Mathf.Lerp(sizeRange.x, sizeRange.y, R01() * (0.55f + 0.45f * back));
            var go = new GameObject($"Rock_{placed}", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = dir * r + Vector3.up * size * 0.25f;
            go.transform.localRotation = Quaternion.Euler(R01() * 30f - 15f, R01() * 360f, R01() * 30f - 15f);
            go.transform.localScale = new Vector3(size * (0.8f + R01() * 0.6f), size * (0.55f + R01() * 0.45f), size * (0.8f + R01() * 0.6f));
            var mesh = RockMesh(rng.Next());
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = rockMaterial;
            placed++;
        }
    }

    Mesh RockMesh(int s)
    {
        var rng = new System.Random(s);
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var v = new List<Vector3> {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
        var f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        // subdivide once (midpoints shared through a cache)
        var cache = new Dictionary<long, int>();
        int Mid(int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int m)) return m;
            v.Add((v[a] + v[b]) * 0.5f); cache[key] = v.Count - 1; return v.Count - 1;
        }
        var f2 = new List<int>();
        for (int i = 0; i < f.Count; i += 3)
        {
            int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
            f2.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
        // random push in / out, flatter bottom so rocks sit on the floor
        for (int i = 0; i < v.Count; i++)
        {
            Vector3 p = v[i].normalized * (1f + ((float)rng.NextDouble() * 2f - 1f) * roughness);
            if (p.y < -0.35f) p.y = -0.35f - (p.y + 0.35f) * 0.15f;
            v[i] = p * 0.5f;
        }
        // flat shading: own vertices per triangle, UV projected on the facet's dominant axis
        var fv = new Vector3[f2.Count]; var uv = new Vector2[f2.Count]; var tri = new int[f2.Count];
        for (int i = 0; i < f2.Count; i += 3)
        {
            Vector3 a = v[f2[i]], b = v[f2[i + 1]], c = v[f2[i + 2]];
            Vector3 n = Vector3.Cross(b - a, c - a); n = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = k == 0 ? a : k == 1 ? b : c;
                fv[i + k] = p;
                uv[i + k] = n.x >= n.y && n.x >= n.z ? new Vector2(p.z, p.y) : n.y >= n.z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
                tri[i + k] = i + (2 - k);     // reverse winding so faces point outward
            }
        }
        var mesh = new Mesh { name = "Rock" };
        mesh.vertices = fv; mesh.uv = uv; mesh.triangles = tri;
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        return mesh;
    }
}
