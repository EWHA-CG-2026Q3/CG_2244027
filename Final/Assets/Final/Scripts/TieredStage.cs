using System.Collections.Generic;
using UnityEngine;

// [기말] 코드 메시: 층마다 줄어드는 DJ 무대
// Each tier is an n-sided prism, smaller than the one below. Every face gets its own vertices (split vertices),
// so the edges stay sharp, and its own UVs, so Base / Normal / Occlusion maps lie flat on each face.
// tiers and sides are exposed in the Inspector; changing them rebuilds the shape.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TieredStage : MonoBehaviour
{
    [Range(1, 8)] public int tiers = 3;
    [Range(3, 24)] public int sides = 8;
    public float bottomRadius = 2.6f;
    [Range(0.4f, 0.95f)] public float shrink = 0.72f;    // radius ratio between tiers
    public float tierHeight = 0.28f;
    public float uvScale = 1.5f;                         // metres per texture repeat

    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<int> tri = new List<int>();

    void OnEnable() => Build();
    void OnValidate() => Build();

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        int s = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
        tri.Add(s); tri.Add(s + 2); tri.Add(s + 1);
        tri.Add(s); tri.Add(s + 3); tri.Add(s + 2);
    }

    public void Build()
    {
        v.Clear(); uv.Clear(); tri.Clear();
        float y0 = 0f, r = bottomRadius;
        for (int t = 0; t < tiers; t++)
        {
            float y1 = y0 + tierHeight;
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                ring[i] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            float edge = Vector3.Distance(ring[0], ring[1]);
            // side faces: one quad per side, own 4 vertices
            for (int i = 0; i < sides; i++)
            {
                Vector3 p = ring[i], q = ring[(i + 1) % sides];
                Quad(p + Vector3.up * y0, q + Vector3.up * y0, q + Vector3.up * y1, p + Vector3.up * y1,
                     new Vector2(0, 0), new Vector2(edge / uvScale, 0), new Vector2(edge / uvScale, tierHeight / uvScale), new Vector2(0, tierHeight / uvScale));
            }
            // top face: a fan, its own vertices, planar UV
            int c = v.Count;
            v.Add(Vector3.up * y1); uv.Add(Vector2.zero);
            for (int i = 0; i < sides; i++) { v.Add(ring[i] + Vector3.up * y1); uv.Add(new Vector2(ring[i].x, ring[i].z) / uvScale); }
            for (int i = 0; i < sides; i++) { tri.Add(c); tri.Add(c + 1 + (i + 1) % sides); tri.Add(c + 1 + i); }
            y0 = y1;
            r *= shrink;
        }
        var mf = GetComponent<MeshFilter>();
        var mesh = mf.sharedMesh != null && mf.sharedMesh.name == "TieredStage" ? mf.sharedMesh : new Mesh { name = "TieredStage" };
        mesh.Clear();
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        mf.sharedMesh = mesh;
        var mc = GetComponent<MeshCollider>();
        if (mc) { mc.sharedMesh = null; mc.sharedMesh = mesh; }
    }

    public float TopHeight => tiers * tierHeight;
}
