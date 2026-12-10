using UnityEngine;

// Stalactites hanging from the cave ceiling (and a few stalagmites rising from the floor near the wall).
// Each one is a code mesh: a tapered prism with a few sides, built from rings that shrink toward the tip, with each
// ring pushed off-centre and given an uneven radius so it looks like dripped stone. Flat shaded (own vertices per
// triangle) to match the low-poly cave. Positions come from CaveSurface.SurfacePoint so they sit on the bumpy ceiling.
[ExecuteAlways]
public class StalactiteField : MonoBehaviour
{
    public CaveSurface cave;
    public Material material;
    [Range(0, 150)] public int stalactites = 70;
    [Range(0, 60)] public int stalagmites = 16;
    public Vector2 lengthRange = new Vector2(0.5f, 2.2f);
    [Range(0.05f, 0.6f)] public float thickness = 0.22f;   // base radius / length
    [Range(4, 9)] public int sides = 6;
    [Range(2, 8)] public int rings = 5;
    [Tooltip("Keep this much headroom: no stalactite tip lower than this height.")]
    public float minTipHeight = 3.2f;
    public int seed = 21;

    void OnEnable() { if (transform.childCount == 0) Rebuild(); }

    [ContextMenu("Rebuild stalactites")]
    public void Rebuild()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
        if (!cave) return;
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble();
        int made = 0;
        for (int n = 0; n < stalactites * 4 && made < stalactites; n++)
        {
            float u = R() * Mathf.PI * 2f, t = Mathf.Lerp(0.42f, 0.97f, Mathf.Sqrt(R()));
            Vector3 root = cave.transform.TransformPoint(cave.SurfacePoint(u, t));
            float len = Mathf.Lerp(lengthRange.x, lengthRange.y, R() * R());
            len = Mathf.Min(len, root.y - minTipHeight);
            if (len < 0.3f) continue;
            // small ones cluster next to a big one now and then
            Make($"Stalactite_{made}", root + Vector3.up * 0.35f, len + 0.35f, true, rng);
            made++;
            if (R() < 0.35f)
            {
                var off = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 0.7f;
                Make($"Stalactite_{made}", root + off + Vector3.up * 0.35f, len * (0.35f + R() * 0.3f) + 0.35f, true, rng);
                made++;
            }
        }
        for (int i = 0; i < stalagmites; i++)
        {
            float u = R() * Mathf.PI * 2f;
            if (Vector3.Angle(new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u)), Vector3.back) < 30f) continue;   // keep the entrance clear
            Vector3 edge = cave.transform.TransformPoint(cave.SurfacePoint(u, 0.05f));
            Vector3 p = new Vector3(edge.x, 0f, edge.z) * (0.78f + R() * 0.1f);
            Make($"Stalagmite_{i}", p + Vector3.down * 0.1f, Mathf.Lerp(0.6f, 1.8f, R()), false, rng);
        }
    }

    void Make(string name, Vector3 rootWorld, float length, bool hanging, System.Random rng)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.transform.position = rootWorld;
        go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        go.GetComponent<MeshFilter>().sharedMesh = SpikeMesh(length, hanging, rng);
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    Mesh SpikeMesh(float length, bool hanging, System.Random rng)
    {
        float R() => (float)rng.NextDouble();
        float dir = hanging ? -1f : 1f;
        float baseR = length * thickness * (0.7f + R() * 0.6f);
        // ring points (shared positions), then a tip
        var pts = new Vector3[rings, sides];
        Vector3 drift = Vector3.zero;
        for (int k = 0; k < rings; k++)
        {
            float h = (float)k / rings;                            // 0 at the root
            float rad = baseR * Mathf.Pow(1f - h, 1.4f);
            drift += new Vector3(R() - 0.5f, 0f, R() - 0.5f) * baseR * 0.25f;
            for (int i = 0; i < sides; i++)
            {
                float a = (i + R() * 0.3f) / sides * Mathf.PI * 2f;
                float rr = rad * (0.75f + R() * 0.5f);
                pts[k, i] = new Vector3(Mathf.Cos(a) * rr, dir * h * length, Mathf.Sin(a) * rr) + drift * h;
            }
        }
        Vector3 tip = new Vector3(drift.x, dir * length, drift.z);
        var v = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            // winding so faces point outward for both hanging and standing spikes
            if (hanging) { v.Add(a); v.Add(c); v.Add(b); } else { v.Add(a); v.Add(b); v.Add(c); }
            uv.Add(new Vector2(a.x + a.z, a.y)); uv.Add(new Vector2((hanging ? c : b).x + (hanging ? c : b).z, (hanging ? c : b).y));
            uv.Add(new Vector2((hanging ? b : c).x + (hanging ? b : c).z, (hanging ? b : c).y));
        }
        for (int k = 0; k < rings - 1; k++)
        for (int i = 0; i < sides; i++)
        {
            int j = (i + 1) % sides;
            Tri(pts[k, i], pts[k + 1, i], pts[k, j]);
            Tri(pts[k, j], pts[k + 1, i], pts[k + 1, j]);
        }
        for (int i = 0; i < sides; i++) Tri(pts[rings - 1, i], tip, pts[rings - 1, (i + 1) % sides]);
        var tri = new int[v.Count];
        for (int i = 0; i < tri.Length; i++) tri[i] = i;
        var m = new Mesh { name = hanging ? "Stalactite" : "Stalagmite" };
        m.SetVertices(v); m.SetUVs(0, uv); m.triangles = tri;
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }
}
