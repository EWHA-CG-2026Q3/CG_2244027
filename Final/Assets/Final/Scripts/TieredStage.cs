using System.Collections.Generic;
using UnityEngine;

// [기말] 코드 메시: 층마다 줄어드는 DJ 무대 (자연스러운 바위 계단)
// Each tier is a rock slab, smaller than the one below. Its outline is a circle pushed in and out by layered sines
// (so it is not a regular polygon), its side flares slightly at the foot and rolls over into the top through a
// rounded bevel (rows along a quarter circle), and the top is a low dome with a little height noise.
// Each tier is its own vertex island (split from the other tiers). Inside a tier the side and the top have separate
// vertices along the rim so each can have its own UVs (side: arc length x height, top: planar); the normals of
// vertices at the same position are then averaged, so the rounded edge shades smoothly across those UV seams.
// tiers, sides, bevel and roughness are exposed in the Inspector; changing them rebuilds the shape.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TieredStage : MonoBehaviour
{
    [Range(1, 8)] public int tiers = 3;
    [Range(8, 96)] public int sides = 48;
    public float bottomRadius = 2.6f;
    [Range(0.4f, 0.95f)] public float shrink = 0.72f;    // radius ratio between tiers
    public float tierHeight = 0.28f;
    [Range(0f, 0.6f)] public float bevel = 0.4f;         // rounded edge size, as a share of the tier height
    [Range(2, 10)] public int bevelRows = 5;
    [Range(0f, 0.2f)] public float roughness = 0.07f;    // how far the outline wanders from a circle
    public float uvScale = 1.5f;                         // metres per texture repeat
    public int seed = 4;

    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<int> tri = new List<int>();

    void OnEnable() => Build();
    void OnValidate() => Build();

    float Outline(float a, int tier)
    {
        float s = seed * 1.3f + tier * 2.1f;
        return 1f + roughness * (Mathf.Sin(3f * a + s) * 0.55f + Mathf.Sin(7f * a + s * 1.7f) * 0.3f + Mathf.Sin(13f * a - s) * 0.15f);
    }

    float TopNoise(float x, float z) => 0.02f * (Mathf.Sin(x * 3.1f + seed) + Mathf.Sin(z * 2.7f - seed * 0.5f));

    public void Build()
    {
        v.Clear(); uv.Clear(); tri.Clear();
        float y0 = 0f, r = bottomRadius;
        int w = sides + 1;                                    // extra column: the side's UV wraps around
        for (int t = 0; t < tiers; t++)
        {
            float y1 = y0 + tierHeight;
            float straightTop = y1 - bevel * tierHeight;
            float bev = bevel * tierHeight * 1.6f;            // how far the rounded edge pulls in
            // side profile: (inset from the outline, height)
            var prof = new List<Vector2> { new Vector2(-0.03f, y0), new Vector2(0f, Mathf.Lerp(y0, straightTop, 0.5f)) };
            for (int k = 0; k <= bevelRows; k++)
            {
                float ang = k / (float)bevelRows * Mathf.PI * 0.5f;
                prof.Add(new Vector2(bev * (1f - Mathf.Cos(ang)), straightTop + (y1 - straightTop) * Mathf.Sin(ang)));
            }
            int sideStart = v.Count, last = prof.Count - 1;
            float arc = 2f * Mathf.PI * r;
            for (int k = 0; k <= last; k++)
                for (int i = 0; i < w; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    float rr = r * Outline(a, t) - prof[k].x;
                    var p = new Vector3(Mathf.Cos(a) * rr, prof[k].y, Mathf.Sin(a) * rr);
                    if (k == last) p.y += TopNoise(p.x, p.z);
                    v.Add(p);
                    uv.Add(new Vector2(i / (float)sides * arc / uvScale, prof[k].y / uvScale));
                }
            for (int k = 0; k < last; k++)
                for (int i = 0; i < sides; i++)
                {
                    int a = sideStart + k * w + i, b = a + 1, c = a + w, d = c + 1;
                    tri.Add(a); tri.Add(c); tri.Add(b);
                    tri.Add(b); tri.Add(c); tri.Add(d);
                }
            // top: rings from the rim (same positions as the side's last row) to the centre, a low dome
            const int topRings = 4;
            int topStart = v.Count, rimRow = sideStart + last * w;
            for (int k = 0; k <= topRings; k++)
            {
                float f = 1f - k / (float)topRings;           // 1 at the rim, 0 at the centre
                for (int i = 0; i < sides; i++)
                {
                    Vector3 rim = v[rimRow + i];
                    Vector3 p = k == 0 ? rim : new Vector3(rim.x * f, y1 + TopNoise(rim.x * f, rim.z * f) + 0.04f * (1f - f * f), rim.z * f);
                    v.Add(p);
                    uv.Add(new Vector2(p.x, p.z) / uvScale);
                }
            }
            for (int k = 0; k < topRings; k++)
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    int a = topStart + k * sides + i, b = topStart + k * sides + j, c = a + sides, d = b + sides;
                    tri.Add(a); tri.Add(c); tri.Add(b);
                    tri.Add(b); tri.Add(c); tri.Add(d);
                }
            y0 = y1;
            r *= shrink;
        }
        var mf = GetComponent<MeshFilter>();
        var mesh = mf.sharedMesh != null && mf.sharedMesh.name == "TieredStage" ? mf.sharedMesh : new Mesh { name = "TieredStage" };
        mesh.Clear();
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        SmoothSeams(mesh);
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        mf.sharedMesh = mesh;
        var mc = GetComponent<MeshCollider>();
        if (mc) { mc.sharedMesh = null; mc.sharedMesh = mesh; }
    }

    // vertices split only for UVs (side wrap column, side/top rim) sit at the same position: average their normals
    static void SmoothSeams(Mesh mesh)
    {
        var n = mesh.normals; var p = mesh.vertices;
        var sum = new Dictionary<Vector3Int, Vector3>();
        Vector3Int Key(Vector3 q) => new Vector3Int(Mathf.RoundToInt(q.x * 1000f), Mathf.RoundToInt(q.y * 1000f), Mathf.RoundToInt(q.z * 1000f));
        for (int i = 0; i < p.Length; i++) { var k = Key(p[i]); sum[k] = sum.TryGetValue(k, out var s) ? s + n[i] : n[i]; }
        for (int i = 0; i < p.Length; i++) n[i] = sum[Key(p[i])].normalized;
        mesh.normals = n;
    }

    public float TopHeight => tiers * tierHeight;
}
