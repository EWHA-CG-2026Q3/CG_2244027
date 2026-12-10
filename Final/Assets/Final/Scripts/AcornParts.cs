using UnityEngine;

// Acorn props built in code: the cap (a ridged dome with a short stem) and the nut.
// Both are surfaces of revolution: a profile curve swept around the y axis.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class AcornParts : MonoBehaviour
{
    public enum Part { Cap, Nut }
    public Part part = Part.Cap;
    [Min(8)] public int around = 32;
    [Min(4)] public int rings = 18;
    public float radius = 0.5f;
    [Range(0, 8)] public int ridges = 4;        // horizontal grooves on the cap
    [Range(0f, 0.15f)] public float ridgeDepth = 0.05f;

    void OnEnable() => Build();
    void OnValidate() => Build();

    // returns (r, y) for t in [0,1]
    Vector2 Profile(float t)
    {
        if (part == Part.Cap)
        {
            // stem (t > 0.9), dome, flared rim at t = 0
            if (t > 0.9f) { float s = (t - 0.9f) / 0.1f; return new Vector2(radius * 0.09f * (1f - 0.3f * s), radius * (0.62f + 0.22f * s)); }
            float d = t / 0.9f;
            float a = d * Mathf.PI * 0.5f;
            float r = radius * (1.05f * Mathf.Cos(a) + 0.09f * Mathf.Max(0f, 1f - d * 6f));
            float groove = ridges > 0 ? Mathf.Pow(Mathf.Abs(Mathf.Sin(d * ridges * Mathf.PI)), 6f) * ridgeDepth * radius : 0f;
            r = Mathf.Max(radius * 0.09f, r - groove);
            return new Vector2(r, radius * 0.62f * Mathf.Sin(a));
        }
        else
        {
            // egg-shaped nut, fuller at the bottom, slight point at the top
            float a = t * Mathf.PI;
            float r = radius * Mathf.Sin(a) * (1f - 0.18f * t);
            float y = -radius * Mathf.Cos(a) * 1.08f;
            return new Vector2(r, y);
        }
    }

    public void Build()
    {
        int w = around + 1, h = rings + 1;
        var v = new Vector3[w * h]; var uv = new Vector2[w * h];
        for (int j = 0; j < h; j++)
        {
            Vector2 p = Profile((float)j / rings);
            for (int i = 0; i < w; i++)
            {
                float u = (float)i / around * Mathf.PI * 2f;
                v[j * w + i] = new Vector3(Mathf.Cos(u) * p.x, p.y, Mathf.Sin(u) * p.x);
                uv[j * w + i] = new Vector2((float)i / around, (float)j / rings);
            }
        }
        var tri = new System.Collections.Generic.List<int>();
        for (int j = 0; j < rings; j++)
        for (int i = 0; i < around; i++)
        {
            int a = j * w + i, b = a + 1, c = a + w, d = c + 1;
            tri.Add(a); tri.Add(c); tri.Add(b);
            tri.Add(b); tri.Add(c); tri.Add(d);
        }
        if (part == Part.Cap)
        {
            // underside of the rim so the cap looks solid from below
            int s = v.Length;
            var list = new System.Collections.Generic.List<Vector3>(v); var uvl = new System.Collections.Generic.List<Vector2>(uv);
            list.Add(new Vector3(0f, radius * 0.05f, 0f)); uvl.Add(new Vector2(0.5f, 0f));
            for (int i = 0; i < w; i++) { list.Add(v[i]); uvl.Add(uv[i]); }
            for (int i = 0; i < around; i++) { tri.Add(s); tri.Add(s + 1 + i); tri.Add(s + 2 + i); }
            v = list.ToArray(); uv = uvl.ToArray();
        }
        var mf = GetComponent<MeshFilter>();
        string n = "Acorn" + part;
        var mesh = mf.sharedMesh != null && mf.sharedMesh.name == n ? mf.sharedMesh : new Mesh { name = n };
        mesh.Clear();
        mesh.vertices = v; mesh.uv = uv; mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        mf.sharedMesh = mesh;
    }
}
