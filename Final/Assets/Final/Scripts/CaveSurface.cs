using UnityEngine;

// [기말] ⑥ 곡면 메시: 동굴
// A profile curve (floor edge -> wall -> ceiling) is swept around the vertical axis (surface of revolution),
// then pushed in and out with layered sine bumps so the wall reads as rock. Normals face inward (we stand inside).
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CaveSurface : MonoBehaviour
{
    [Min(8)] public int aroundSegments = 40;     // steps around the axis
    [Min(4)] public int profileSegments = 16;    // steps along the profile curve
    public float radius = 9f;                    // floor radius
    public float height = 6.5f;                  // ceiling height
    [Range(0f, 1.5f)] public float bumpiness = 0.9f;
    public int seed = 7;
    [Tooltip("Low-poly look: every triangle gets its own vertices so each facet is flat.")]
    public bool flatShaded = true;

    void OnEnable() => Build();
    void OnValidate() => Build();

    // profile: t = 0 at the floor edge, t = 1 at the top of the dome.
    // A quarter-ellipse bent outward at the bottom so the wall leans in like a cave.
    Vector2 Profile(float t)
    {
        float a = t * Mathf.PI * 0.5f;
        float r = radius * Mathf.Cos(a) * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
        float y = height * Mathf.Sin(a);
        return new Vector2(r, y);
    }

    float Bump(float u, float t)
    {
        float s = seed * 0.37f;
        float b = Mathf.Sin(u * 7f + s) * 0.5f + Mathf.Sin(u * 13f + t * 9f + s * 2f) * 0.3f + Mathf.Sin(t * 11f - u * 5f) * 0.2f;
        return b * bumpiness * Mathf.Sin(t * Mathf.PI * 0.95f + 0.05f);   // calmer at the floor edge and the top
    }

    // point on the (smooth) surface in local space: u = angle around the axis, t = 0 floor edge .. 1 top
    public Vector3 SurfacePoint(float u, float t)
    {
        Vector2 p = Profile(t);
        float r = Mathf.Max(0.2f, p.x + Bump(u, t));
        return new Vector3(Mathf.Cos(u) * r, p.y + Bump(u + 1.3f, t) * 0.25f, Mathf.Sin(u) * r);
    }

    public void Build()
    {
        int w = aroundSegments + 1, h = profileSegments + 1;
        var v = new Vector3[w * h];
        var uv = new Vector2[w * h];
        for (int j = 0; j < h; j++)
        {
            float t = (float)j / profileSegments;
            Vector2 p = Profile(t);
            for (int i = 0; i < w; i++)
            {
                float u = (float)i / aroundSegments * Mathf.PI * 2f;
                float r = Mathf.Max(0.2f, p.x + Bump(u, t));
                v[j * w + i] = new Vector3(Mathf.Cos(u) * r, p.y + Bump(u + 1.3f, t) * 0.25f, Mathf.Sin(u) * r);
                uv[j * w + i] = new Vector2((float)i / aroundSegments * 8f, t * 4f);
            }
        }
        var tri = new int[aroundSegments * profileSegments * 6];
        int k = 0;
        for (int j = 0; j < profileSegments; j++)
        for (int i = 0; i < aroundSegments; i++)
        {
            int a = j * w + i, b = a + 1, c = a + w, d = c + 1;
            // winding chosen so the faces point toward the axis (visible from inside)
            tri[k++] = a; tri[k++] = b; tri[k++] = c;
            tri[k++] = b; tri[k++] = d; tri[k++] = c;
        }
        if (flatShaded)
        {
            var fv = new Vector3[tri.Length]; var fuv = new Vector2[tri.Length];
            for (int i = 0; i < tri.Length; i++) { fv[i] = v[tri[i]]; fuv[i] = uv[tri[i]]; tri[i] = i; }
            v = fv; uv = fuv;
        }
        var mf = GetComponent<MeshFilter>();
        var mesh = mf.sharedMesh != null && mf.sharedMesh.name == "CaveSurface" ? mf.sharedMesh : new Mesh { name = "CaveSurface" };
        mesh.Clear();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri;
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        mf.sharedMesh = mesh;
        var mc = GetComponent<MeshCollider>();
        if (mc) { mc.sharedMesh = null; mc.sharedMesh = mesh; }
    }
}
