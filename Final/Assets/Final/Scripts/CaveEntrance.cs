using System.Collections.Generic;
using UnityEngine;

// Entrance to the club: a rock tunnel behind a hole in the cave's back wall (CaveSurface hole), closed at the far end,
// with a rock wall at the cave end that has a round-top doorway, and a wooden door (planks, a crossbar, a knob)
// hung on a hinge in it (CaveDoor opens it). The player starts at the far end of the tunnel facing the door.
// Meshes are built from one arch outline (straight sides + elliptical top): the tunnel is that outline swept along -Z,
// the wall is the ring between a big arch and the doorway arch, the door is the doorway arch filled and given thickness.
// Every surface is low-poly, flat shaded and two-sided, like the cave.
public class CaveEntrance : MonoBehaviour
{
    public float frontZ = -7.6f;              // the door wall (cave side end of the tunnel)
    public float length = 7f;                 // tunnel length, outward (-Z)
    public float width = 1.45f, height = 2.75f;           // tunnel half width, height
    public float doorWidth = 0.62f, doorHeight = 1.95f;   // doorway half width, height
    public float wallWidth = 2.6f, wallHeight = 4.3f;     // door wall half width, height (covers the cave hole)
    [Range(0f, 0.3f)] public float roughness = 0.14f;
    public int seed = 5;

    public Vector3 PlayerStart => new Vector3(0f, 1.05f, frontZ - length + 1.5f);

    // outline from (w, 0) up the right side, over the top, down to (-w, 0)
    public static List<Vector2> Arch(float w, float h, int sideSteps, int topSteps)
    {
        float topH = Mathf.Min(h, w * 1.1f), ys = h - topH;
        var pts = new List<Vector2>();
        for (int i = 0; i < sideSteps; i++) pts.Add(new Vector2(w, ys * i / sideSteps));
        for (int i = 0; i <= topSteps; i++) { float a = Mathf.PI * i / topSteps; pts.Add(new Vector2(Mathf.Cos(a) * w, ys + Mathf.Sin(a) * topH)); }
        for (int i = sideSteps - 1; i >= 0; i--) pts.Add(new Vector2(-w, ys * i / sideSteps));
        return pts;
    }

    // height of an arch at x (for the door battens)
    public static float ArchTop(float w, float h, float x)
    {
        float topH = Mathf.Min(h, w * 1.1f), ys = h - topH;
        float k = Mathf.Clamp01(Mathf.Abs(x) / w);
        return ys + topH * Mathf.Sqrt(1f - k * k);
    }

    // flat-shaded, two-sided triangle soup
    class Buf
    {
        public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>();
        readonly System.Func<Vector3, Vector2> map;
        public Buf(System.Func<Vector3, Vector2> map) { this.map = map; }
        void One(Vector3 a, Vector3 b, Vector3 c) { v.Add(a); v.Add(b); v.Add(c); uv.Add(map(a)); uv.Add(map(b)); uv.Add(map(c)); }
        public void Tri(Vector3 a, Vector3 b, Vector3 c) { One(a, b, c); One(a, c, b); }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }
        public Mesh Mesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv);
            var t = new int[v.Count]; for (int i = 0; i < t.Length; i++) t[i] = i;
            m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }
    }

    float Noise(float a, float b) => Mathf.Sin(a * 3.1f + seed) * 0.5f + Mathf.Sin(b * 2.3f + a * 1.7f + seed * 2f) * 0.35f + Mathf.Sin(a * 7.3f - b * 4.1f) * 0.15f;

    GameObject Part(string name, Mesh mesh, Material mat, bool collider)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    public CaveDoor Build(Material rock, Material floor, Material wood, Material batten, Material metal)
    {
        for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject);

        // tunnel: the arch swept from the door wall outward, rough except right at the wall, capped at the far end
        var arch = Arch(width, height, 3, 10);
        int rings = 12;
        var ring = new Vector3[rings + 1, arch.Count];
        for (int k = 0; k <= rings; k++)
        {
            float z = frontZ + 0.05f - (length + 0.05f) * k / rings;
            float fade = Mathf.Clamp01(k / 2f);
            for (int i = 0; i < arch.Count; i++)
            {
                Vector2 p = arch[i];
                Vector2 outDir = new Vector2(p.x, p.y * 0.6f).normalized;
                if (p.y < 0.01f) outDir = new Vector2(Mathf.Sign(p.x), 0f);
                float n = roughness * fade * Noise(i * 0.7f, z);
                Vector2 q = p + outDir * n;
                if (p.y < 0.01f) q.y = 0f;                                    // keep the bottom edge on the floor
                ring[k, i] = new Vector3(q.x, q.y, z);
            }
        }
        var tube = new Buf(p => new Vector2(p.x + p.z, p.y) * 0.35f);
        for (int k = 0; k < rings; k++)
        for (int i = 0; i < arch.Count - 1; i++)
            tube.Quad(ring[k, i], ring[k, i + 1], ring[k + 1, i + 1], ring[k + 1, i]);
        Vector3 capC = new Vector3(0f, height * 0.4f, frontZ - length - 0.3f);           // far end bulges out a little
        for (int i = 0; i < arch.Count - 1; i++) tube.Tri(ring[rings, i], ring[rings, i + 1], capC);
        tube.Tri(ring[rings, arch.Count - 1], ring[rings, 0], capC);
        Part("Tunnel", tube.Mesh("Tunnel"), rock, true);

        // floor of the tunnel (and a box under it to walk on)
        var fl = new Buf(p => new Vector2(p.x, p.z) * 0.5f);
        float z0 = frontZ + 0.3f, z1 = frontZ - length;
        fl.Quad(new Vector3(-width, 0.003f, z0), new Vector3(width, 0.003f, z0), new Vector3(width, 0.003f, z1), new Vector3(-width, 0.003f, z1));
        var floorGo = Part("Tunnel_Floor", fl.Mesh("TunnelFloor"), floor, false);
        var box = floorGo.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, -0.25f, (z0 + z1) * 0.5f); box.size = new Vector3(width * 2f + 0.4f, 0.5f, z0 - z1);

        // door wall: ring between a big rough arch and the doorway
        var outer = Arch(wallWidth, wallHeight, 3, 12);
        var inner = Arch(doorWidth + 0.03f, doorHeight + 0.03f, 3, 12);
        var wall = new Buf(p => new Vector2(p.x, p.y) * 0.35f);
        Vector3 O(int i)
        {
            Vector2 p = outer[i];
            float n = roughness * 2f * Noise(i * 1.3f, 0.7f);
            return new Vector3(p.x * (1f + n * 0.3f), p.y < 0.01f ? 0f : p.y + n, frontZ + n * 0.4f);
        }
        Vector3 I(int i) => new Vector3(inner[i].x, inner[i].y, frontZ);
        for (int i = 0; i < outer.Count - 1; i++) wall.Quad(O(i), O(i + 1), I(i + 1), I(i));
        // the doorway's reveal: a short rock lining through the wall's thickness
        for (int i = 0; i < inner.Count - 1; i++)
            wall.Quad(I(i), I(i + 1), I(i + 1) + Vector3.forward * 0.25f, I(i) + Vector3.forward * 0.25f);
        Part("Door_Wall", wall.Mesh("DoorWall"), rock, true);

        // door: hinge on the right (+x) edge, knob on the left, as in the reference
        var hinge = new GameObject("Cave_Door");
        hinge.transform.SetParent(transform, false);
        hinge.transform.localPosition = new Vector3(doorWidth, 0f, frontZ + 0.04f);
        float t = 0.07f, w2 = doorWidth * 2f;
        var outline = Arch(doorWidth, doorHeight, 3, 12);
        var door = new Buf(p => new Vector2(p.x * 0.7f, p.y * 0.25f));
        Vector3 F(int i, float z) => new Vector3(outline[i].x - doorWidth, outline[i].y, z);
        Vector3 cf = new Vector3(-doorWidth, doorHeight * 0.45f, -t / 2f), cb = new Vector3(-doorWidth, doorHeight * 0.45f, t / 2f);
        for (int i = 0; i < outline.Count - 1; i++)
        {
            door.Tri(F(i, -t / 2f), F(i + 1, -t / 2f), cf);
            door.Tri(F(i, t / 2f), F(i + 1, t / 2f), cb);
            door.Quad(F(i, -t / 2f), F(i + 1, -t / 2f), F(i + 1, t / 2f), F(i, t / 2f));
        }
        door.Tri(F(outline.Count - 1, -t / 2f), F(0, -t / 2f), cf);
        door.Tri(F(outline.Count - 1, t / 2f), F(0, t / 2f), cb);
        door.Quad(F(outline.Count - 1, -t / 2f), F(0, -t / 2f), F(0, t / 2f), F(outline.Count - 1, t / 2f));
        var panel = new GameObject("Door_Panel", typeof(MeshFilter), typeof(MeshRenderer));
        panel.transform.SetParent(hinge.transform, false);
        panel.GetComponent<MeshFilter>().sharedMesh = door.Mesh("DoorPanel");
        panel.GetComponent<MeshRenderer>().sharedMaterial = wood;
        // planks: two vertical battens and a crossbar on both faces, and a knob on the tunnel side
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float fx in new[] { 0.36f, 0.64f })
            {
                float x = -w2 * fx, top = ArchTop(doorWidth, doorHeight, x + doorWidth) - 0.07f;
                Cube($"Batten_{fx}_{side}", hinge.transform, new Vector3(x, top * 0.5f + 0.02f, side * (t / 2f + 0.012f)), new Vector3(0.05f, top - 0.04f, 0.025f), batten);
            }
            Cube($"Crossbar_{side}", hinge.transform, new Vector3(-doorWidth, 0.85f, side * (t / 2f + 0.024f)), new Vector3(w2 * 0.92f, 0.08f, 0.025f), batten);
        }
        var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        knob.name = "Door_Knob"; DestroyImmediate(knob.GetComponent<Collider>());
        knob.transform.SetParent(hinge.transform, false);
        knob.transform.localPosition = new Vector3(-w2 + 0.14f, 0.95f, -t / 2f - 0.04f);
        knob.transform.localScale = Vector3.one * 0.1f;
        knob.GetComponent<Renderer>().sharedMaterial = metal;
        var col = hinge.AddComponent<BoxCollider>();
        col.center = new Vector3(-doorWidth, doorHeight * 0.5f, 0f); col.size = new Vector3(w2, doorHeight, 0.12f);
        return hinge.AddComponent<CaveDoor>();
    }

    static void Cube(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name; DestroyImmediate(c.GetComponent<Collider>());
        c.transform.SetParent(parent, false);
        c.transform.localPosition = pos; c.transform.localScale = size;
        c.GetComponent<Renderer>().sharedMaterial = mat;
    }
}
