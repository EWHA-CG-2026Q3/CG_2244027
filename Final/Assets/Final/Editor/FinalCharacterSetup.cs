using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Puts the user's Mid characters (Assets/Mid/Prefabs/*_Expressions, copied from the Mid project) into the club.
// "Final > Set up characters from Mid prefabs":
//  1. converts every Mid material to Final/FeltPlush (Built-in shaders are pink in URP),
//  2. wraps each character in a small prefab under Assets/Final/Prefabs/Characters: one shared scale so Chiikawa is
//     `mobHeight` tall (the others keep their size relative to her), turned so the face looks down +Z, feet at y = 0,
//  3. builds the mob: the Chiikawa model with the face parts hidden, a grey body and the acorn cap,
//  4. builds the DJ: Usagi with the acorn cap, scaled up so the head clears the DJ booth,
//  5. fills the scene slots: DJBooth.djPrefab (+ the acorn between the hands), CrowdPlacer mobs + friends, and saves.
// The Mid prefabs themselves are not changed (the wrappers hold nested instances).
public static class FinalCharacterSetup
{
    const string Scene = "Assets/Final/Scenes/Final_AcornClub.unity";
    const string MidPrefabs = "Assets/Mid/Prefabs/";
    const string Out = "Assets/Final/Prefabs/Characters/";
    const float mobHeight = 1.0f;
    static readonly string[] Friends = { "Chiikawa", "Hachiware", "Momonga", "Kurimanju", "Rakko", "Shisa", "Kani",
                                         "SuitPink", "SuitGreen", "SuitLavender", "SuitWhite" };
    static readonly string[] BodyParts = { "Body", "Head", "Arm", "Ear", "Foot" };   // kept on the faceless mob

    [MenuItem("Final/Set up characters from Mid prefabs")]
    public static void Setup()
    {
        // 1. materials
        int converted = 0;
        var felt = Shader.Find("Final/FeltPlush");
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Mid" }))
            converted += FinalMaterialTools.ConvertOne(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)), felt);
        AssetDatabase.SaveAssets();
        if (!AssetDatabase.IsValidFolder("Assets/Final/Prefabs/Characters")) AssetDatabase.CreateFolder("Assets/Final/Prefabs", "Characters");

        var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        var booth = Object.FindFirstObjectByType<DJBooth>();
        var crowd = Object.FindFirstObjectByType<CrowdPlacer>();

        // 2. one size for everyone: each character is scaled so the top of its head is at the same height,
        //    15% taller than their average size so far (Chiikawa = 1 m overall)
        var chiSrc = Load("Chiikawa");
        var probe = (GameObject)PrefabUtility.InstantiatePrefab(chiSrc);
        float s0 = mobHeight / Mathf.Max(0.01f, Bounds(probe).size.y);
        Object.DestroyImmediate(probe);
        var names = Friends.Concat(new[] { "Usagi" }).Where(n => Load(n)).ToArray();
        var headTop = names.ToDictionary(n => n, n => HeadTop(Load(n)));
        float target = 1.15f * 1.2f * names.Average(n => headTop[n] * s0);   // +15%, then x1.2
        float ScaleOf(string n) => target / Mathf.Max(0.01f, headTop[n]);

        var made = new Dictionary<string, GameObject>();
        foreach (var n in Friends)
            if (Load(n)) made[n] = Wrap(Load(n), "Final_" + n, ScaleOf(n), null);
        // these friends stand side by side; the rest are placed on their own
        var pairNames = new[] { ("Momonga", "Kani"), ("Hachiware", "Chiikawa") };
        var pairs = pairNames.Where(pn => made.ContainsKey(pn.Item1) && made.ContainsKey(pn.Item2))
            .Select(pn => new CrowdPlacer.Pair { a = made[pn.Item1], b = made[pn.Item2] }).ToArray();
        var friends = made.Where(kv => !pairNames.Any(pn => pn.Item1 == kv.Key || pn.Item2 == kv.Key)).Select(kv => kv.Value).ToList();

        // 3. mob
        var grey = MobMaterial();
        var cap = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Final/Prefabs/Final_AcornCap.prefab");
        var mob = Wrap(chiSrc, "Final_AcornMob", ScaleOf("Chiikawa"), root =>
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (BodyParts.Any(p => r.name.StartsWith(p))) r.sharedMaterial = grey;
                else r.gameObject.SetActive(false);                    // eyes, glints, blush, brows, mouth, nose
            }
            AddCap(root, cap, 0.68f);
        });

        // 4. DJ: Usagi sitting on the stool, acorn cap, a grass leaf in one paw
        var dj = Wrap(Load("Usagi"), "Final_DJ_Usagi", ScaleOf("Usagi"), root => { SitDown(root); AddCap(root, cap, 0.68f); AddLeaf(root); SeatedDancer(root); });

        // 5. scene slots: the acorn is held in the other paw
        booth.djPrefab = dj;
        var djProbe = (GameObject)PrefabUtility.InstantiatePrefab(dj);
        djProbe.transform.SetPositionAndRotation(booth.standPoint.position, booth.standPoint.rotation);
        var head = PartBounds(djProbe, "Head");
        Vector3 paw = PawTip(djProbe, false);
        Object.DestroyImmediate(djProbe);
        var acornT = booth.acorn;
        booth.holdTilt = new Vector3(0f, 0f, -70f);
        acornT.rotation = booth.standPoint.rotation * Quaternion.Euler(booth.holdTilt);
        acornT.localScale = Vector3.one;
        var ab = Bounds(acornT.gameObject);
        acornT.localScale = Vector3.one * (head.size.x * AcornWidth / Mathf.Max(0.01f, Mathf.Max(ab.size.x, ab.size.z)));
        ab = Bounds(acornT.gameObject);
        // the acorn's centre sits just in front of the left paw (same spot AddLeaf aims the leaf at)
        Vector3 pivotOffset = booth.standPoint.InverseTransformVector(acornT.position - ab.center);
        Vector3 local = AcornCentre(booth.standPoint.InverseTransformPoint(paw), head.size.x) + pivotOffset;
        booth.handsCentre = local;
        EditorUtility.SetDirty(booth); EditorUtility.SetDirty(acornT);
        float djScale = ScaleOf("Usagi"), scale = ScaleOf("Chiikawa");

        crowd.crowdPrefabs = new[] { mob };
        crowd.featuredPrefabs = friends.ToArray();
        crowd.pairs = pairs;
        crowd.layout = CrowdPlacer.Layout.Scatter;
        crowd.scaleJitter = 0f;                                       // everyone exactly the same size
        crowd.minGap = 1.25f; crowd.scatterCount = 27;                // bigger characters: a little more room
        crowd.Rebuild();
        EditorUtility.SetDirty(crowd);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[FinalCharacters] {converted} materials converted, scale {scale:0.000}, DJ scale {djScale:0.000}, " +
                  $"{friends.Count} friends + mob, crowd {crowd.transform.childCount}, hands {local}");
    }

    // the DJ sits and rubs the acorn with the leaf: the head nods, the feet tap, the leaf arm sweeps on the beat
    const float AcornWidth = 0.6f;                                    // acorn width as a share of the DJ head width
    static void SeatedDancer(GameObject root)
    {
        var d = root.GetComponent<BeatDancer>();
        d.moveRoot = false; d.rubLeaf = true; d.nod = 16f; d.step = 0.02f; d.kick = 15f;
    }

    static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(MidPrefabs + name + "_Expressions.prefab");

    // root (feet at 0, facing +Z) -> nested instance of the Mid prefab
    static GameObject Wrap(GameObject src, string name, float scale, System.Action<GameObject> extra)
    {
        var root = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
        model.transform.SetParent(root.transform, false);
        model.transform.localScale = src.transform.localScale * scale;
        AlignHead(model);
        // face direction: from the body centre toward the eyes, flattened
        var b = Bounds(model);
        Vector3? eye = EyeCentre(model);
        if (eye.HasValue)
        {
            Vector3 e = eye.Value;
            Vector3 d = e - b.center; d.y = 0f;
            if (d.sqrMagnitude > 1e-6f) model.transform.rotation = Quaternion.FromToRotation(d.normalized, Vector3.forward) * model.transform.rotation;
        }
        AlignHead(model);                                             // again in the new facing (only moves if needed)
        b = Bounds(model);
        var body = PartBounds(model, "Body");
        model.transform.position += new Vector3(-body.center.x, -b.min.y, -body.center.z);   // stand on the body's centre
        root.AddComponent<BeatDancer>();                              // dances to ClubMusic
        extra?.Invoke(root);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Out + name + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // the heads lean forward from the bodies ("turtle neck"): slide the neck pivot (head, ears, face) so the
    // head's centre sits straight above the body's centre
    static void AlignHead(GameObject model)
    {
        var neck = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "NeckPivot");
        if (!neck) return;
        var head = PartBounds(model, "Head"); var body = PartBounds(model, "Body");
        neck.position += new Vector3(body.center.x - head.center.x, 0f, body.center.z - head.center.z);
    }

    // height of the top of the head (ears excluded) for the unscaled prefab
    static float HeadTop(GameObject src)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(src);
        float h = PartBounds(g, "Head").max.y - Bounds(g).min.y;
        Object.DestroyImmediate(g);
        return h;
    }

    // sitting: the feet swing forward (rotated about their top, like a plush sitting with its legs out) and the
    // whole model is lifted so the bottom of the body rests on the stool top (DJBooth.SeatHeight)
    static void SitDown(GameObject root)
    {
        foreach (var f in root.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Foot")))
        {
            var b = f.bounds;
            f.transform.RotateAround(new Vector3(b.center.x, b.max.y, b.center.z), Vector3.right, -80f);
        }
        var model = root.transform.GetChild(0);
        var body = PartBounds(root, "Body");
        model.position += Vector3.up * (DJBooth.SeatHeight - body.min.y - 0.03f);
    }

    // tip of a paw in world space: right = the arm on +x (the DJ's left as seen by the crowd)
    static Vector3 PawTip(GameObject go, bool right)
    {
        var arms = go.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Arm")).ToArray();
        var body = PartBounds(go, "Body");
        var arm = right ? arms.OrderByDescending(r => go.transform.InverseTransformPoint(r.bounds.center).x).First()
                        : arms.OrderBy(r => go.transform.InverseTransformPoint(r.bounds.center).x).First();
        var b = arm.bounds;
        Vector3 outward = (b.center - body.center); outward.y = 0f; outward.Normalize();
        return b.center + outward * b.extents.magnitude * 0.45f + Vector3.down * b.extents.y * 0.4f;
    }

    // centre of the held acorn in the DJ's own space (facing +Z), from the left paw tip
    // pulled in toward the body's centre line (x = 0) so it sits across the tummy, lying on its side
    static Vector3 AcornCentre(Vector3 leftPaw, float headWidth)
        => new Vector3(leftPaw.x * 0.45f, leftPaw.y, leftPaw.z) + Vector3.forward * headWidth * AcornWidth * 0.5f;

    // a grass leaf in the DJ's right paw, laid over the acorn in the left paw so the arm's sweep rubs it
    static void AddLeaf(GameObject root)
    {
        var arms = root.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Arm")).ToArray();
        if (arms.Length < 2) return;
        var head = PartBounds(root, "Head");
        Vector3 paw = PawTip(root, true);
        float ar = head.size.x * AcornWidth * 0.5f;
        Vector3 acorn = AcornCentre(PawTip(root, false), head.size.x);
        Vector3 target = acorn + Vector3.up * ar * 0.55f + Vector3.forward * ar * 0.3f;   // top front of the acorn
        Vector3 d = (target - paw).normalized;
        float len = Vector3.Distance(paw, target) * 1.2f;
        Vector3 f = (Vector3.up + Vector3.forward).normalized;        // leaf face: up and toward the crowd
        f = (f - Vector3.Dot(f, d) * d).normalized;
        var leaf = new GameObject("Leaf", typeof(MeshFilter), typeof(MeshRenderer));
        leaf.transform.SetParent(root.transform, false);
        leaf.GetComponent<MeshFilter>().sharedMesh = LeafMesh();
        leaf.GetComponent<MeshRenderer>().sharedMaterial = LeafMaterial();
        leaf.transform.localScale = new Vector3(len, len * 0.55f, len * 0.42f);
        leaf.transform.rotation = Quaternion.LookRotation(Vector3.Cross(d, f), f);   // local x -> d, local y -> f
        leaf.transform.position = paw + d * len * 0.42f;
    }

    static Mesh LeafMesh()
    {
        const string p = Out + "Final_Leaf.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if (m) return m;
        // unit leaf: length 1 along x, width 1 along z; edge follows sin(pi*u), the halves rise toward the rim
        const int nu = 16, nv = 6;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= nu; i++)
            for (int j = 0; j <= nv; j++)
            {
                float u = i / (float)nu, w = j / (float)nv * 2f - 1f;       // w: -1 .. 1 across
                float half = 0.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * u)), 0.8f) * (1f - 0.25f * u);
                float x = u - 0.5f, z = w * half;
                float y = 0.06f * w * w + 0.04f * Mathf.Sin(Mathf.PI * u) - 0.05f * Mathf.Abs(x) * 2f * Mathf.Abs(x);
                v.Add(new Vector3(x, y, z)); uv.Add(new Vector2(u, (w + 1f) * 0.5f));
            }
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                int k = i * (nv + 1) + j;
                tri.AddRange(new[] { k, k + 1, k + nv + 1, k + 1, k + nv + 2, k + nv + 1 });
            }
        m = new Mesh { name = "Final_Leaf" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    static Material LeafMaterial()
    {
        const string p = Out + "Final_Leaf.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(Shader.Find("Final/FeltPlush")) { name = "Final_Leaf" }; AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_Color", new Color(0.42f, 0.68f, 0.3f));
        m.SetFloat("_Cull", 0f);                                      // both sides
        EditorUtility.SetDirty(m);
        return m;
    }

    // centre of the eye meshes (their transforms are not at the eyes, so use the renderer bounds)
    static Vector3? EyeCentre(GameObject go)
    {
        var eyes = go.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Eye") && r.gameObject.activeInHierarchy).ToArray();
        if (eyes.Length == 0) return null;
        return eyes.Aggregate(Vector3.zero, (a, r) => a + r.bounds.center) / eyes.Length;
    }

    // acorn cap sitting on the head, as wide as the head
    static void AddCap(GameObject root, GameObject cap, float widthFactor)
    {
        if (!cap) return;
        var head = PartBounds(root, "Head");
        var c = (GameObject)PrefabUtility.InstantiatePrefab(cap);
        c.name = "AcornCap";
        c.transform.SetParent(root.transform, false);
        var cb = Bounds(c);
        float s = Mathf.Min(head.size.x, head.size.z) * widthFactor / Mathf.Max(0.01f, Mathf.Max(cb.size.x, cb.size.z));
        c.transform.localScale *= s;
        cb = Bounds(c);
        c.transform.position += new Vector3(head.center.x - cb.center.x, head.max.y - head.size.y * 0.07f - cb.min.y, head.center.z - cb.center.z);
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Bounds PartBounds(GameObject go, string part)
    {
        var r = go.GetComponentsInChildren<Renderer>().FirstOrDefault(x => x.name == part);
        return r ? r.bounds : Bounds(go);
    }

    static Material MobMaterial()
    {
        const string p = Out + "Final_MobGrey.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(Shader.Find("Final/FeltPlush")) { name = "Final_MobGrey" }; AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_Color", new Color(0.66f, 0.67f, 0.7f));
        m.SetFloat("_RimStrength", 0.8f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
