using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.Rendering;
using PBMath = UnityEngine.ProBuilder.Math;

// S26 practice, reproduced step by step with the same ProBuilder operations the slides use:
// Collapse (MergeVertices), Extrude, Weld, per-face material, Bevel, Insert Edge Loop (Connect),
// Merge Objects (CombineMeshes), smoothing groups.
public static class S26Builder
{
    const string Root = "Assets/S26/";

    // The shapes sit on the pavilion table (front-left corner, clear of the fire bowl and props),
    // modelled at unit size with the slide's numbers, then scaled to table size (Transform scale stays 1).
    const float ShapeSize = 0.2f;

    [MenuItem("S26/Build ProBuilder practice scene")]
    public static void BuildPractice()
    {
        if (!File.Exists(Root + "S26_Landscape.unity")) BuildLandscape();
        var scene = EditorSceneManager.OpenScene(Root + "S26_Landscape.unity");
        EditorSceneManager.SaveScene(scene, Root + "S26_ProBuilder.unity", false);
        scene = EditorSceneManager.OpenScene(Root + "S26_ProBuilder.unity");
        Material wall = MakeLit("Mat_S26_Wall", new Color(0.52f, 0.34f, 0.20f));
        Material roof = MakeLit("Mat_S26_Roof", new Color(0.36f, 0.22f, 0.13f));
        Material stone = MakeLit("Mat_S26_Pyramid", new Color(0.62f, 0.62f, 0.64f));
        Material gem = MakeLit("Mat_S26_Diamond", new Color(0.35f, 0.70f, 0.92f), 0.2f, 0.85f);
        Material cup = MakeLit("Mat_S26_Cup", new Color(0.40f, 0.68f, 0.45f), 0f, 0.4f);

        float top = GameObject.Find("Tabletop").GetComponent<Collider>().bounds.max.y;
        var group = new GameObject("S26_ProBuilder_Shapes");
        Place(House(Vector3.zero, wall, roof), group, -1.08f, 1.78f, top, 20f);
        Place(Cup(Vector3.zero, cup), group, -0.76f, 1.80f, top, 0f);
        Place(Pyramid(Vector3.zero, stone), group, -1.08f, 2.14f, top, 15f);
        Place(Diamond(Vector3.zero, gem), group, -0.76f, 2.16f, top, 30f);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("S26 practice scene built on the pavilion table: PB_House, PB_Cup, PB_Pyramid, PB_Diamond");
    }

    static void Place(ProBuilderMesh pb, GameObject parent, float x, float z, float tableTop, float yaw)
    {
        var scaled = pb.positions.Select(p => p * ShapeSize).ToList();
        pb.positions = scaled;
        Finish(pb);
        pb.transform.SetParent(parent.transform, true);
        pb.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        pb.transform.position = new Vector3(x, 0f, z);
        float minY = pb.GetComponent<Renderer>().bounds.min.y;
        pb.transform.position = new Vector3(x, tableTop - minY + 0.001f, z);   // stands on the table
    }

    // ---------- shapes ----------

    static ProBuilderMesh Pyramid(Vector3 pos, Material mat)
    {
        var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, Vector3.one);
        Setup(pb, "PB_Pyramid", pos, mat);
        // Vertex mode: the 4 top vertices -> Collapse Vertices (all to their average point)
        pb.MergeVertices(VertsAtY(pb, 0.5f).ToArray());
        Finish(pb);
        return pb;
    }

    static ProBuilderMesh Diamond(Vector3 pos, Material mat)
    {
        var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, Vector3.one);
        Setup(pb, "PB_Diamond", pos, mat);
        // top face down 0.8 (no Shift: plain move) -> 0.2 thick slab
        pb.TranslateVertices(CapFace(pb, true).distinctIndexes, Vector3.down * 0.8f);
        Finish(pb);
        // Shift+move = Extrude top up 0.5, then Collapse its 4 vertices
        Face top = CapFace(pb, true);
        pb.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, 0.5f);
        Finish(pb);
        pb.MergeVertices(CapFace(pb, true).distinctIndexes.ToArray());
        Finish(pb);
        // bottom: Extrude down 0.8, Collapse
        Face bottom = CapFace(pb, false);
        pb.Extrude(new[] { bottom }, ExtrudeMethod.FaceNormal, 0.8f);
        Finish(pb);
        pb.MergeVertices(CapFace(pb, false).distinctIndexes.ToArray());
        Finish(pb);
        return pb;
    }

    static ProBuilderMesh House(Vector3 pos, Material wall, Material roof)
    {
        var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, Vector3.one);
        Setup(pb, "PB_House", pos, wall);
        Face top = CapFace(pb, true);
        pb.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, 0.6f);     // roof height
        Finish(pb);
        // scale the new top face's X almost to 0
        foreach (int i in CapFace(pb, true).distinctIndexes.ToArray())
        {
            Vector3 p = pb.positions[i];
            pb.TranslateVertices(new[] { i }, new Vector3(-p.x * 0.98f, 0f, 0f));
        }
        Finish(pb);
        // Weld Vertices with Weld Distance 0.05: pairs merge -> ridge with 2 points
        pb.WeldVertices(VertsAtY(pb, 1.1f), 0.05f);
        Finish(pb);
        // per-face material: the two sloped roof faces
        var roofFaces = pb.faces.Where(f => { var n = PBMath.Normal(pb, f); return n.y > 0.2f && Mathf.Abs(n.x) > 0.2f; }).ToList();
        pb.SetMaterial(pb.faces, wall);
        pb.SetMaterial(roofFaces, roof);
        Finish(pb);
        Debug.Log($"S26 house: roof faces {roofFaces.Count}, submeshes {pb.GetComponent<MeshFilter>().sharedMesh.subMeshCount}");
        return pb;
    }

    static ProBuilderMesh Cup(Vector3 pos, Material mat)
    {
        // thin-walled, smooth cup like the class example: more sides + height cuts so the curve reads smooth
        const float R = 0.46f, H = 1f;
        var pb = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 32, R, H, 4);
        Setup(pb, "PB_Cup", pos, mat);
        BowlFromCylinder(pb, R, H, rimInset: 0.92f, depth: 0.9f, bevel: 0.02f, footInset: 0.8f, footHeight: 0f);
        // rounded base: the wall pulls in faster near the bottom (inner and outer walls together)
        Taper(pb, 0.62f, 0.5f);
        // smoothing: outer body 1, inner wall 2, rim / bevel / bottom none
        ApplySmoothing(pb, R * 0.92f);
        Finish(pb);
        return pb;
    }

    // Cup-style bowl shared by the cup and the fire bowl.
    static void BowlFromCylinder(ProBuilderMesh pb, float R, float H, float rimInset, float depth, float bevel, float footInset, float footHeight)
    {
        float topY = H * 0.5f;
        // Face mode, top: Shift + scale inward -> small face (rim)
        var top = Caps(pb, true);
        pb.Extrude(top, ExtrudeMethod.FaceNormal, 0f);
        ScaleRadial(pb, Caps(pb, true), rimInset);
        Finish(pb);
        // small face Shift + move down -> inside of the cup (keep floor thickness)
        var inner = Caps(pb, true).Where(f => FaceRadius(pb, f) < R * rimInset + 1e-3f).ToList();
        pb.Extrude(inner, ExtrudeMethod.FaceNormal, -depth);
        Finish(pb);
        // inner walls must face the axis; Flip Face Normals where they don't
        foreach (Face f in pb.faces)
        {
            Vector3 n = PBMath.Normal(pb, f), c = Center(pb, f);
            Vector3 radial = new Vector3(c.x, 0f, c.z);
            if (Mathf.Abs(n.y) < 0.5f && radial.magnitude < R * rimInset + 1e-3f && Vector3.Dot(n, radial) > 0f) f.Reverse();
        }
        Finish(pb);
        // foot: bottom Shift + scale a bit smaller, Shift + move down a little
        if (footHeight > 0f)
        {
        var bottom = Caps(pb, false);
        pb.Extrude(bottom, ExtrudeMethod.FaceNormal, 0f);
        ScaleRadial(pb, Caps(pb, false), footInset);
        Finish(pb);
        pb.Extrude(Caps(pb, false), ExtrudeMethod.FaceNormal, footHeight);
        Finish(pb);
        }
        // Edge mode: rim outer loop -> Bevel Edges
        var rimOuter = EdgesAt(pb, topY, R);
        if (rimOuter.Count > 0) Bevel.BevelEdges(pb, rimOuter, bevel);
        Finish(pb);
        Debug.Log($"S26 bowl {pb.name}: bevelled rim loop of {rimOuter.Count} edges, faces {pb.faceCount}, vertices {pb.vertexCount}");
    }

    static float s_topY;
    static void ApplySmoothing(ProBuilderMesh pb, float innerRadius)
    {
        s_topY = pb.positions.Max(p => p.y);
        foreach (Face f in pb.faces)
        {
            Vector3 n = PBMath.Normal(pb, f), c = Center(pb, f);
            float r = new Vector2(c.x, c.z).magnitude;
            f.smoothingGroup = 0;   // no smoothing group
            if (Mathf.Abs(n.y) > 0.5f)
            {
                // rim top + bevel ring: its own group, smooth around the ring but separate from the walls
                if (n.y > 0.5f && c.y > s_topY - 0.06f) f.smoothingGroup = 3;
                continue;                                                // floors stay angular
            }
            // outer body faces point away from the axis, inner wall faces point toward it
            f.smoothingGroup = Vector3.Dot(n, new Vector3(c.x, 0f, c.z)) > 0f ? 1 : 2;
        }
    }

    // ---------- fire bowl mission (S26_Landscape) ----------

    [MenuItem("S26/Build Landscape with ProBuilder fire bowl")]
    public static void BuildLandscape()
    {
        var scene = EditorSceneManager.OpenScene("Assets/S23/S23_PavilionVineCanopy.unity");
        EditorSceneManager.SaveScene(scene, Root + "S26_Landscape.unity", false);   // Save As
        scene = EditorSceneManager.OpenScene(Root + "S26_Landscape.unity");

        GameObject old = GameObject.Find("FireBowl");
        Renderer oldBody = old.transform.Find("FireBowl_Body").GetComponent<Renderer>();
        Material metal = oldBody.sharedMaterial;
        Material inside = MakeLit("Mat_S26_FireBowl_Inside", new Color(0.07f, 0.05f, 0.045f), 0f, 0.15f);
        float tableTop = oldBody.bounds.min.y;

        const float R = 0.16f, H = 0.12f, legH = 0.06f;
        var pb = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 20, R, H, 0);
        pb.gameObject.name = "PB_FireBowl";
        pb.transform.position = new Vector3(old.transform.position.x, tableTop + legH + H * 0.5f, old.transform.position.z);
        pb.transform.localScale = Vector3.one;                         // scale (1,1,1): sizes come from the shape
        pb.GetComponent<MeshRenderer>().sharedMaterial = metal;

        // bowl + rim, same as the cup
        BowlFromCylinder(pb, R, H, rimInset: 0.82f, depth: 0.075f, bevel: 0.006f, footInset: 0.9f, footHeight: 0.0f);
        // Insert Edge Loop on the outer wall, then scale the loop ~1.1x -> bulging body
        var vertical = OuterVerticalEdges(pb, R);
        var loop = pb.Connect(vertical);
        Finish(pb);
        var loopVerts = new HashSet<int>();
        foreach (Face f in pb.faces) foreach (int i in f.distinctIndexes)
        {
            Vector3 p = pb.positions[i];
            if (Mathf.Abs(p.y - 0f) < 0.012f && new Vector2(p.x, p.z).magnitude > R * 0.95f) loopVerts.Add(i);
        }
        // pick one index per distinct loop point first, then move (coincident copies follow)
        var movedPoints = new Dictionary<string, int>();
        foreach (int i in loopVerts) { string k = pb.positions[i].ToString("F4"); if (!movedPoints.ContainsKey(k)) movedPoints[k] = i; }
        foreach (int i in movedPoints.Values.ToArray())
        {
            Vector3 p = pb.positions[i];
            pb.TranslateVertices(new[] { i }, new Vector3(p.x, 0f, p.z) * 0.1f);
        }
        Debug.Log($"S26 fire bowl: edge loop from {vertical.Count} vertical edges, {movedPoints.Count} loop points bulged x1.1");

        // legs: three small cubes under the bowl -> Merge Objects
        var parts = new List<ProBuilderMesh> { pb };
        for (int k = 0; k < 3; k++)
        {
            float a = k * Mathf.PI * 2f / 3f + 0.5f;
            var leg = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.026f, legH + 0.01f, 0.026f));
            leg.transform.position = pb.transform.position + new Vector3(Mathf.Cos(a) * R * 0.62f, -H * 0.5f - legH * 0.5f + 0.005f, Mathf.Sin(a) * R * 0.62f);
            leg.GetComponent<MeshRenderer>().sharedMaterial = metal;
            leg.SetMaterial(leg.faces, metal);
            Finish(leg);
            parts.Add(leg);
        }
        CombineMeshes.Combine(parts, pb);
        foreach (var leg in parts.Skip(1)) Object.DestroyImmediate(leg.gameObject);
        Finish(pb);

        // per-face material: inside faces dark, rest the old metal
        float rIn = R * 0.82f;
        var insideFaces = pb.faces.Where(f =>
        {
            Vector3 c = Center(pb, f), n = PBMath.Normal(pb, f);
            bool innerWall = new Vector2(c.x, c.z).magnitude < rIn + 0.004f && c.y < H * 0.5f - 0.002f && c.y > -H * 0.5f;
            return innerWall;
        }).ToList();
        pb.SetMaterial(pb.faces, metal);
        pb.SetMaterial(insideFaces, inside);
        ApplySmoothing(pb, rIn);
        Finish(pb);
        pb.gameObject.AddComponent<MeshCollider>();

        // move the old bowl's children (coals, light, smoke, lava) to the new bowl, then switch the old bowl off
        float innerFloor = pb.transform.position.y + H * 0.5f - 0.075f;
        float shift = innerFloor - (oldBody.bounds.max.y - 0.01f);
        foreach (Transform child in old.transform.Cast<Transform>().ToList())
        {
            if (child.name == "FireBowl_Body") continue;
            child.SetParent(pb.transform, true);
            child.position += Vector3.up * shift;
            if (child.name.StartsWith("Coal_"))   // pull the coals inside the new, slimmer inner wall
                child.localPosition = new Vector3(child.localPosition.x * 0.62f, child.localPosition.y, child.localPosition.z * 0.62f);
            if (child.name == "Lava_Flow_Quad") { child.localScale = new Vector3(rIn * 1.35f, rIn * 1.35f, 1f); child.position = new Vector3(child.position.x, innerFloor + 0.006f, child.position.z); }
        }
        old.SetActive(false);
        Debug.Log($"S26 fire bowl: inside faces {insideFaces.Count}, submeshes {pb.GetComponent<MeshFilter>().sharedMesh.subMeshCount}, faces {pb.faceCount}, vertices {pb.vertexCount}, children moved by {shift:F3}");

        // Game camera: the walker standing in the pavilion, looking at the fire bowl on the table
        var walker = GameObject.Find("SceneWalker");
        EditorSceneManager.SaveScene(scene);
    }

    // ---------- capture ----------

    public static void BuildAndCapture()
    {
        BuildLandscape();
        BuildPractice();
        BuildAndCaptureGameOnly();
        CaptureGameObjects();
        // close-up check of the cup
        Camera eye = GameObject.Find("SceneWalker").GetComponentInChildren<Camera>(true);
        Bounds cb = GameObject.Find("PB_Cup").GetComponent<Renderer>().bounds;
        eye.fieldOfView = 40f;
        eye.transform.position = cb.center + new Vector3(0.05f, 0.22f, -0.42f);
        eye.transform.rotation = Quaternion.LookRotation(cb.center - eye.transform.position, Vector3.up);
        CaptureCamera(eye, Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", "S26_Cup_Preview.png")));
    }

    public static void BuildAndCaptureGameOnly()
    {
        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings"));
        Directory.CreateDirectory(outDir);

        // Game view: the scene's own Main Camera (first-person walker eye), placed in the pavilion facing the bowl
        var scene = EditorSceneManager.OpenScene(Root + "S26_Landscape.unity");
        GameObject bowl = GameObject.Find("PB_FireBowl");
        Camera eye = GameObject.Find("SceneWalker").GetComponentInChildren<Camera>(true);
        Vector3 b = bowl.transform.position;
        eye.transform.position = b + new Vector3(0.75f, 0.42f, -0.62f);
        eye.transform.rotation = Quaternion.LookRotation(b + Vector3.up * 0.02f - eye.transform.position, Vector3.up);
        CaptureCamera(eye, Path.Combine(outDir, "S26_GameView_FireBowl.png"));
        eye.transform.position = b + new Vector3(1.9f, 0.75f, -1.7f);
        eye.transform.rotation = Quaternion.LookRotation(b + Vector3.up * 0.05f - eye.transform.position, Vector3.up);
        CaptureCamera(eye, Path.Combine(outDir, "S26_GameView_FireBowl_Wide.png"));
    }

    // Game view for submission: the table in S26_ProBuilder with every ProBuilder object (house, cup, pyramid,
    // diamond and the PB fire bowl), seen through the scene's own walker camera.
    public static void CaptureGameObjects()
    {
        EditorSceneManager.OpenScene(Root + "S26_ProBuilder.unity");
        Camera eye = GameObject.Find("SceneWalker").GetComponentInChildren<Camera>(true);
        var rs = GameObject.Find("S26_ProBuilder_Shapes").GetComponentsInChildren<Renderer>().ToList();
        rs.Add(GameObject.Find("PB_FireBowl").GetComponent<Renderer>());
        Bounds bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        eye.fieldOfView = 55f;
        eye.transform.position = bb.center + new Vector3(0.15f, 0.42f, -1.05f);
        eye.transform.rotation = Quaternion.LookRotation(bb.center + Vector3.down * 0.03f - eye.transform.position, Vector3.up);
        CaptureCamera(eye, Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", "S26_GameView_ProBuilderObjects.png")));
    }

    public static void CaptureCamera(Camera camera, string path)
    {
        const int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prev = camera.targetTexture;
        camera.targetTexture = rt;
        camera.aspect = (float)w / h;
        camera.Render();
        camera.Render();   // warm-up frame first (URP first frame after a scene load has stale lighting)
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        camera.targetTexture = prev;
        camera.ResetAspect();
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Debug.Log("S26 saved " + path);
    }

    // ---------- helpers ----------

    static Material MakeLit(string name, Color color, float metallic = 0f, float smoothness = 0.3f)
    {
        string path = Root + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void Setup(ProBuilderMesh pb, string name, Vector3 pos, Material mat)
    {
        pb.gameObject.name = name;
        pb.transform.position = pos;
        pb.GetComponent<MeshRenderer>().sharedMaterial = mat;
        pb.SetMaterial(pb.faces, mat);
        Finish(pb);
    }

    static void Finish(ProBuilderMesh pb)
    {
        pb.ToMesh();
        pb.Refresh();
        EditorUtility.SetDirty(pb);
    }

    static List<int> VertsAtY(ProBuilderMesh pb, float y)
    {
        var list = new List<int>();
        var pos = pb.positions;
        for (int i = 0; i < pos.Count; i++) if (Mathf.Abs(pos[i].y - y) < 1e-3f) list.Add(i);
        return list;
    }

    static Face CapFace(ProBuilderMesh pb, bool top)
    {
        return pb.faces.Where(f => PBMath.Normal(pb, f).y * (top ? 1f : -1f) > 0.9f)
                       .OrderBy(f => Center(pb, f).y * (top ? -1f : 1f)).First();
    }

    // all faces of the top (or bottom) cap: facing up (down) at the extreme height
    static List<Face> Caps(ProBuilderMesh pb, bool top)
    {
        var caps = pb.faces.Where(f => PBMath.Normal(pb, f).y * (top ? 1f : -1f) > 0.9f).ToList();
        float extreme = top ? caps.Max(f => Center(pb, f).y) : caps.Min(f => Center(pb, f).y);
        return caps.Where(f => Mathf.Abs(Center(pb, f).y - extreme) < 1e-3f).ToList();
    }

    static Vector3 Center(ProBuilderMesh pb, Face f)
    {
        Vector3 s = Vector3.zero;
        foreach (int i in f.distinctIndexes) s += pb.positions[i];
        return s / f.distinctIndexes.Count;
    }

    static void Taper(ProBuilderMesh pb, float bottomScale, float curve = 1f)
    {
        float min = pb.positions.Min(p => p.y), max = pb.positions.Max(p => p.y);
        pb.positions = pb.positions.Select(p =>
        {
            float t = Mathf.Pow((p.y - min) / (max - min), curve);   // curve < 1: rounded base
            float k = Mathf.Lerp(bottomScale, 1f, t);
            return new Vector3(p.x * k, p.y, p.z * k);
        }).ToList();
        Finish(pb);
    }

    // one vertex index per distinct position of the given faces (coincident copies move together)
    static List<int> DistinctPoints(ProBuilderMesh pb, IEnumerable<Face> faces)
    {
        var seen = new Dictionary<string, int>();
        foreach (Face f in faces) foreach (int i in f.distinctIndexes)
        {
            string k = pb.positions[i].ToString("F4");
            if (!seen.ContainsKey(k)) seen[k] = i;
        }
        return seen.Values.ToList();
    }

    static float FaceRadius(ProBuilderMesh pb, Face f) => f.distinctIndexes.Max(i => new Vector2(pb.positions[i].x, pb.positions[i].z).magnitude);

    static void ScaleRadial(ProBuilderMesh pb, List<Face> faces, float s)
    {
        var done = new HashSet<Vector3>();
        foreach (Face f in faces)
        foreach (int i in f.distinctIndexes)
        {
            Vector3 p = pb.positions[i];
            if (!done.Add(p)) continue;
            pb.TranslateVertices(new[] { i }, new Vector3(p.x * (s - 1f), 0f, p.z * (s - 1f)));
        }
    }

    // edges lying at height y on radius r (the rim's outer loop)
    static List<Edge> EdgesAt(ProBuilderMesh pb, float y, float r)
    {
        var result = new List<Edge>();
        var seen = new HashSet<string>();
        foreach (Face f in pb.faces)
        {
            Vector3 n = PBMath.Normal(pb, f);
            if (Mathf.Abs(n.y) > 0.5f) continue;     // take the edge from the outer wall face
            foreach (Edge e in f.edges)
            {
                Vector3 a = pb.positions[e.a], b = pb.positions[e.b];
                bool onLoop = Mathf.Abs(a.y - y) < 1e-3f && Mathf.Abs(b.y - y) < 1e-3f
                           && Mathf.Abs(new Vector2(a.x, a.z).magnitude - r) < 2e-3f && Mathf.Abs(new Vector2(b.x, b.z).magnitude - r) < 2e-3f;
                if (!onLoop) continue;
                string key = Key(a, b);
                if (seen.Add(key)) result.Add(e);
            }
        }
        return result;
    }

    static List<Edge> OuterVerticalEdges(ProBuilderMesh pb, float r)
    {
        var result = new List<Edge>();
        var seen = new HashSet<string>();
        foreach (Face f in pb.faces)
        foreach (Edge e in f.edges)
        {
            Vector3 a = pb.positions[e.a], b = pb.positions[e.b];
            bool vertical = Mathf.Abs(a.x - b.x) < 1e-4f && Mathf.Abs(a.z - b.z) < 1e-4f && Mathf.Abs(a.y - b.y) > 0.05f;
            bool outer = Mathf.Abs(new Vector2(a.x, a.z).magnitude - r) < 2e-3f;
            if (!vertical || !outer) continue;
            if (seen.Add(Key(a, b))) result.Add(e);
        }
        return result;
    }

    static string Key(Vector3 a, Vector3 b)
    {
        string ka = a.ToString("F4"), kb = b.ToString("F4");
        return string.CompareOrdinal(ka, kb) < 0 ? ka + kb : kb + ka;
    }
}
