using System;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;

public static class S23SceneBuilder
{
    private const string Root = "Assets/S23/";
    private const string SourceScene = Root + "PreviousS15/S15_Landscape.unity";
    private static Material wood, stone, vine, leaf, combined, toon, outline, vertexColor;

    [MenuItem("S23/Build all scenes")]
    public static void Build()
    {
        ConfigureLeafTexture();
        MakeMaterials();
        MakeOrbMesh();
        BuildMainScene();
        BuildComparisonScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("S23 scenes built: spline extrude vines, textured bilinear leaves, double-sided pavilion canopy, and shader comparison.");
    }

    // aitextured.com PBR set generated from the course leaf PNG (Base Color keeps the PNG alpha).
    private const string LeafBase = Root + "ThirdParty/MintLeaf/MintLeaf_BaseColor.png";
    private const string LeafNormal = Root + "ThirdParty/MintLeaf/MintLeaf_Normal.png";
    private const string LeafAO = Root + "ThirdParty/MintLeaf/MintLeaf_AO.png";

    private static void ConfigureLeafTexture()
    {
        Configure(LeafBase, i => { i.textureType = TextureImporterType.Default; i.sRGBTexture = true; i.alphaIsTransparency = true; });
        Configure(LeafNormal, i => { i.textureType = TextureImporterType.NormalMap; });
        Configure(LeafAO, i => { i.textureType = TextureImporterType.Default; i.sRGBTexture = false; });
    }

    private static void Configure(string path, Action<TextureImporter> setup)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new Exception("Missing leaf texture " + path);
        setup(importer);
        importer.mipmapEnabled = true;
        importer.npotScale = TextureImporterNPOTScale.None;   // keep the PNG's own 1347x2100 proportions
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();
    }

    private static Material MakeLit(string filename, Color color, float metallic = 0f, float smoothness = 0.25f)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = filename;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, Root + filename + ".mat");
        return material;
    }

    private static Material MakeShaderMaterial(string filename, string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
        if (!shader) throw new Exception("Missing shader: " + shaderName);
        var material = new Material(shader) { name = filename };
        AssetDatabase.CreateAsset(material, Root + filename + ".mat");
        return material;
    }

    private static void MakeMaterials()
    {
        string[] paths = {
            "Mat_S23_PavilionWood", "Mat_S23_PavilionStone", "Mat_S23_CanopyCream", "Mat_S23_CanopyTeal",
            "Mat_S23_Vine", "Mat_S23_Leaf", "Mat_S23_ToonOutlineVertexColor", "Mat_S23_ToonReference",
            "Mat_S23_OutlineReference", "Mat_S23_VertexColorReference"
        };
        foreach (string filename in paths) AssetDatabase.DeleteAsset(Root + filename + ".mat");
        wood = MakeLit(paths[0], new Color(0.43f, 0.27f, 0.16f));
        stone = MakeLit(paths[1], new Color(0.43f, 0.48f, 0.46f));
        vine = MakeLit(paths[4], new Color(0.07f, 0.22f, 0.13f), 0f, 0.72f);
        leaf = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = paths[5] };
        AssetDatabase.CreateAsset(leaf, Root + paths[5] + ".mat");
        leaf.SetColor("_BaseColor", Color.white);
        leaf.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LeafBase));        // Base Map
        leaf.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LeafNormal));      // Normal Map
        leaf.SetFloat("_BumpScale", 1f);
        leaf.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LeafAO));     // Occlusion Map
        leaf.SetFloat("_OcclusionStrength", 1f);
        leaf.SetFloat("_Smoothness", 0.35f);
        leaf.SetFloat("_Metallic", 0f);
        leaf.SetFloat("_AlphaClip", 1f);
        leaf.SetFloat("_Cutoff", 0.4f);
        leaf.SetFloat("_Cull", 2f);              // Render Face: Front - the bilinear mesh already has its own back-side triangles
        leaf.EnableKeyword("_ALPHATEST_ON");
        leaf.EnableKeyword("_NORMALMAP");
        leaf.EnableKeyword("_OCCLUSIONMAP");
        leaf.SetOverrideTag("RenderType", "TransparentCutout");
        leaf.renderQueue = (int)RenderQueue.AlphaTest;
        leaf.doubleSidedGI = true;
        EditorUtility.SetDirty(leaf);
        combined = MakeShaderMaterial(paths[6], "CG/S23_ToonOutlineVertexColor");
        combined.SetColor("_BaseColor", new Color(1f, 0.98f, 0.91f));
        combined.SetColor("_OutlineColor", new Color(0.035f, 0.14f, 0.17f));
        combined.SetFloat("_OutlineWidth", 0.055f);
        combined.SetFloat("_ToonSteps", 3f);
        toon = MakeShaderMaterial(paths[7], "CG/S20_Toon_Finish");
        outline = MakeShaderMaterial(paths[8], "CG/S20_Outline_Finish");
        vertexColor = MakeShaderMaterial(paths[9], "CG/S20_VertexColor_Finish");
        toon.SetColor("_BaseColor", new Color(0.78f, 0.63f, 0.30f));
        outline.SetColor("_OutlineColor", new Color(0.04f, 0.12f, 0.14f));
        outline.SetFloat("_OutlineWidth", 0.055f);
        vertexColor.SetColor("_BaseColor", Color.white);
    }

    private static Mesh MakeOrbMesh()
    {
        AssetDatabase.DeleteAsset(Root + "S23_VertexColorOrb.asset");
        var source = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh mesh = UnityEngine.Object.Instantiate(source.GetComponent<MeshFilter>().sharedMesh);
        mesh.name = "S23_VertexColorOrb";
        var colors = new Color[mesh.vertexCount];
        for (int i = 0; i < mesh.vertexCount; i++)
        {
            Vector3 p = mesh.vertices[i];
            float t = Mathf.Clamp01(p.y + 0.5f);
            colors[i] = Color.Lerp(new Color(0.05f, 0.59f, 0.65f), new Color(0.97f, 0.65f, 0.19f), t);
        }
        mesh.colors = colors;
        UnityEngine.Object.DestroyImmediate(source);
        AssetDatabase.CreateAsset(mesh, Root + "S23_VertexColorOrb.asset");
        return mesh;
    }

    private static Bounds AllBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void BuildMainScene()
    {
        Scene scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        var pavilion = GameObject.Find("Pavilion");
        if (!pavilion) throw new Exception("Pavilion missing from the copied S15_Landscape scene");
        Bounds bounds = AllBounds(pavilion);

        Transform roof = FindChild(pavilion.transform, "Pavilion_Roof");
        if (!roof) throw new Exception("Pavilion_Roof not found in FBX hierarchy");
        Bounds roofBounds = roof.GetComponent<Renderer>().bounds;
        // The canopy reuses the original roof's own material (same shingle texture/colour as the S15 pavilion),
        // tiled at the same texels-per-metre as the original roof mesh.
        Material roofMaterial = MakeCanopyRoofMaterial(roof);
        roof.gameObject.SetActive(false);
        CreateCanopy(pavilion.transform, roofBounds, roofMaterial);
        CreateVines(bounds, roofBounds);
        // Keep the S15 first-person SceneWalker (WASD + mouse) as the camera so the scene can be walked in.
        Camera walkerCamera = GameObject.Find("SceneWalker").GetComponentInChildren<Camera>(true);
        walkerCamera.enabled = true;
        walkerCamera.tag = "MainCamera";
        Camera shot = GameObject.Find("ShotCamera").GetComponent<Camera>();
        shot.enabled = false;
        shot.tag = "Untagged";
        shot.orthographic = false;
        shot.fieldOfView = 45f;
        shot.transform.position = new Vector3(bounds.center.x + 6.5f, roofBounds.max.y + 4.2f, bounds.center.z - 7.5f);
        shot.transform.LookAt(new Vector3(roofBounds.center.x, roofBounds.center.y - 1.0f, roofBounds.center.z - 0.8f));
        EditorSceneManager.SaveScene(scene, Root + "S23_PavilionVineCanopy.unity");
        // The copied scene still pointed at S15's LightingData (probes/ambient baked for the S15 scene file),
        // which Unity does not apply to a different scene -> wrong red/magenta ambient when S23 is opened alone.
        // Generate S23's own lighting data with the same S15 lighting settings.
        Lightmapping.lightingDataAsset = null;
        bool baked = Lightmapping.Bake();
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"S23 lighting generated for its own scene: {baked}, data = {AssetDatabase.GetAssetPath(Lightmapping.lightingDataAsset)}");
        Debug.Log($"S23 Pavilion bounds {bounds}, original roof {roofBounds}; original roof disabled and four double-sided bilinear panels installed.");
    }

    private static Transform FindChild(Transform parent, string target)
    {
        if (parent.name == target) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindChild(child, target);
            if (found) return found;
        }
        return null;
    }

    private static Material MakeCanopyRoofMaterial(Transform roof)
    {
        const string path = Root + "Mat_S23_CanopyRoof.mat";
        AssetDatabase.DeleteAsset(path);
        Material source = roof.GetComponent<Renderer>().sharedMaterial;
        var material = new Material(source) { name = "Mat_S23_CanopyRoof" };
        Mesh mesh = roof.GetComponent<MeshFilter>().sharedMesh;
        Vector2 uvMin = new Vector2(float.MaxValue, float.MaxValue), uvMax = new Vector2(float.MinValue, float.MinValue);
        foreach (Vector2 uv in mesh.uv) { uvMin = Vector2.Min(uvMin, uv); uvMax = Vector2.Max(uvMax, uv); }
        Bounds b = roof.GetComponent<Renderer>().bounds;
        // one canopy patch spans half the roof in x and z
        Vector2 tiling = new Vector2((uvMax.x - uvMin.x) * 0.5f, (uvMax.y - uvMin.y) * 0.5f);
        tiling = Vector2.Max(tiling, Vector2.one);
        if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", tiling);
        if (material.HasProperty("_MainTex")) material.SetTextureScale("_MainTex", tiling);
        AssetDatabase.CreateAsset(material, path);
        Debug.Log($"S23 canopy uses roof material '{source.name}' ({source.shader.name}), roof uv span {uvMax - uvMin}, tiling {tiling}, roof size {b.size}");
        return material;
    }

    private static void CreateCanopy(Transform pavilion, Bounds roofBounds, Material roofMaterial)
    {
        var group = new GameObject("Roof_Canopy_Bilinear");
        group.transform.SetParent(pavilion, true);
        float cx = roofBounds.center.x, cz = roofBounds.center.z;
        float ex = roofBounds.extents.x * 1.03f, ez = roofBounds.extents.z * 1.03f;
        float edgeY = roofBounds.min.y - 0.05f;
        float shoulderY = edgeY + 0.24f;
        float peakY = edgeY + 0.8f;
        for (int ix = 0; ix < 2; ix++)
        for (int iz = 0; iz < 2; iz++)
        {
            float x0 = cx + (ix == 0 ? -ex : 0f), x1 = cx + (ix == 0 ? 0f : ex);
            float z0 = cz + (iz == 0 ? -ez : 0f), z1 = cz + (iz == 0 ? 0f : ez);
            Vector3 p00 = CanopyPoint(x0, z0, cx, cz, edgeY, shoulderY, peakY);
            Vector3 p10 = CanopyPoint(x1, z0, cx, cz, edgeY, shoulderY, peakY);
            Vector3 p01 = CanopyPoint(x0, z1, cx, cz, edgeY, shoulderY, peakY);
            Vector3 p11 = CanopyPoint(x1, z1, cx, cz, edgeY, shoulderY, peakY);
            MakePatch($"Canopy_Patch_{ix}_{iz}", group.transform, p00, p10, p01, p11,
                roofMaterial, 20, 20);
        }
        var finial = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        finial.name = "Canopy_CentreFinial";
        finial.transform.SetParent(group.transform, true);
        finial.transform.position = new Vector3(cx, peakY + 0.07f, cz);
        finial.transform.localScale = Vector3.one * Mathf.Max(0.15f, roofBounds.size.x * 0.045f);
        finial.GetComponent<Renderer>().sharedMaterial = roofMaterial;
    }

    private static Vector3 CanopyPoint(float x, float z, float cx, float cz, float edge, float shoulder, float peak)
    {
        int inner = (Mathf.Abs(x - cx) < 0.001f ? 1 : 0) + (Mathf.Abs(z - cz) < 0.001f ? 1 : 0);
        return new Vector3(x, inner == 2 ? peak : inner == 1 ? shoulder : edge, z);
    }

    // Real-world sizes (metres): a mature climbing stem ~5 cm thick, broad leaves ~35-40 cm long.
    private const float StemRadius = 0.024f;
    private const float LeafLength = 0.38f;     // petiole base to leaf tip
    private const float LeafSpacing = 0.42f;    // distance between leaves along a strand

    private static void CreateVines(Bounds pavilion, Bounds roof)
    {
        ((TextureImporter)AssetImporter.GetAtPath(LeafBase)).GetSourceTextureWidthAndHeight(out int texW, out int texH);
        float aspect = (float)texW / texH;   // source PNG 1347 x 2100 = 0.641
        Debug.Log($"S23 leaf PNG {texW}x{texH}, patch width:height = {aspect:F3}");
        Physics.SyncTransforms();
        float topY = roof.min.y - 0.06f;
        var group = new GameObject("S23_Vines_Around_Existing_Pavilion");
        var centre = new Vector3(roof.center.x, 0f, roof.center.z);
        int vineIndex = 0;
        for (int depth = -1; depth <= 1; depth += 2)
        for (int side = -1; side <= 1; side += 2)
        {
            float px = roof.center.x + side * roof.extents.x * 0.82f;
            float pz = roof.center.z + depth * roof.extents.z * 0.88f;
            Vector3 outward = new Vector3(px - centre.x, 0f, pz - centre.z).normalized;
            Vector3 lateral = Vector3.Cross(Vector3.up, outward).normalized;
            Vector3 root = new Vector3(px, 0f, pz) + outward * 0.28f;   // stands free in front of the post/lattice
            // Leaves turn toward where people look from: the entrance side (-z) for the front vines, outward for the back ones.
            Vector3 facing = depth < 0 ? (Vector3.back * 0.8f + outward * 0.2f).normalized : outward;
            float baseY = pavilion.min.y;
            if (Physics.Raycast(root + Vector3.up * (topY - 0.3f), Vector3.down, out RaycastHit hit, 6f)) baseY = hit.point.y;
            float h = topY - baseY;

            var stem = new GameObject($"Vine_{depth}_{side}_SplineExtrude");
            stem.transform.SetParent(group.transform, true);
            var container = stem.AddComponent<SplineContainer>();
            // Two strands share the lower trunk, then fork into a Y and sweep up to the top beam (S-curves).
            Vector3 P(float along, float up, float outOff) => root + lateral * along + outward * outOff + Vector3.up * (baseY + h * up);
            var strands = new[]
            {
                new[] { P(0f, 0f, 0f), P(0.10f, 0.16f, 0.04f), P(-0.04f, 0.34f, 0.07f), P(-0.30f, 0.54f, 0.06f), P(-0.62f, 0.76f, 0.02f), P(-0.78f, 1f, -0.06f) },
                new[] { P(0f, 0f, 0f), P(0.10f, 0.16f, 0.04f), P(-0.04f, 0.34f, 0.07f), P(0.16f, 0.55f, 0.09f), P(0.14f, 0.78f, 0.04f), P(0.34f, 1f, -0.05f) },
            };
            var splines = new System.Collections.Generic.List<Spline>();
            foreach (Vector3[] knots in strands)
            {
                var path = new Spline();
                foreach (Vector3 k in knots) path.Add(new float3(k.x, k.y, k.z), TangentMode.AutoSmooth);
                splines.Add(path);
            }
            container.Spline = splines[0];
            container.AddSpline(splines[1]);
            var extrude = stem.AddComponent<SplineExtrude>();
            extrude.Container = container;
            extrude.Radius = StemRadius;
            extrude.Sides = 14;
            extrude.SegmentsPerUnit = 12;
            stem.GetComponent<MeshRenderer>().sharedMaterial = vine;
            extrude.Rebuild();

            // A warm garden lantern beside each vine so the lit PBR leaves read at night.
            var lampObject = new GameObject($"S23_VineLantern_{depth}_{side}", typeof(Light));
            lampObject.transform.SetParent(group.transform, true);
            lampObject.transform.position = root + facing * 0.55f + Vector3.up * (baseY + h * 0.5f);
            var lamp = lampObject.GetComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.65f, 0.36f);   // same warm tone as the S15 pavilion lamps
            lamp.intensity = 1.1f;
            lamp.range = 1.6f;
            lamp.shadows = LightShadows.None;

            var rng = new System.Random(23 + vineIndex++);
            for (int sIndex = 0; sIndex < splines.Count; sIndex++)
            {
                Spline path = splines[sIndex];
                float length = path.GetLength();
                // strand 0 carries leaves on the shared trunk too; strand 1 only above the fork
                float startAt = sIndex == 0 ? 0.55f : h * 0.5f;
                int leafNo = 0;
                for (float dist = startAt; dist < length - 0.25f; dist += LeafSpacing * (0.85f + 0.3f * (float)rng.NextDouble()))
                {
                    float t = dist / length;
                    SplineUtility.Evaluate(path, t, out float3 pos, out float3 tan, out float3 _);
                    Vector3 p = pos;
                    Vector3 tangent = ((Vector3)tan).normalized;
                    float alt = (leafNo + sIndex) % 2 == 0 ? 1f : -1f;
                    float r = (float)rng.NextDouble();
                    // leaves reach sideways and out from the stem, roughly level, tips slightly drooping
                    Vector3 across = Vector3.Cross(Vector3.up, facing).normalized;
                    Vector3 dir = (across * alt * (0.85f + 0.2f * r) + facing * (0.25f + 0.2f * r) + Vector3.up * (-0.05f + 0.25f * r)).normalized;
                    Vector3 anchor = p + Vector3.ProjectOnPlane(dir, tangent).normalized * StemRadius * 0.8f;
                    float leafLength = LeafLength * (0.85f + 0.3f * (float)rng.NextDouble());
                    // blade stands roughly upright and faces outward (toward a visitor), like a hanging climber leaf
                    Vector3 widthAxis = Vector3.Cross(dir, facing);
                    if (widthAxis.sqrMagnitude < 1e-4f) widthAxis = Vector3.up;
                    widthAxis.Normalize();
                    if (widthAxis.y > 0f) widthAxis = -widthAxis;   // blade hangs below its midrib
                    MakeLeaf($"Leaf_{depth}_{side}_{sIndex}_{leafNo++}", stem.transform, anchor, dir, widthAxis, facing, leafLength, aspect);
                }
            }
        }
    }

    // The course PNG keeps the petiole at its bottom-left corner and the tip at its top-right corner,
    // so the leaf axis is the rectangle's diagonal. The patch keeps width:height = PNG width:height,
    // and the diagonal is laid along the growth direction so nothing in the texture is stretched.
    // The two empty corners are pushed to opposite sides of the blade, so the bilinear surface twists
    // into a gently curved leaf instead of a flat card.
    private static void MakeLeaf(string name, Transform parent, Vector3 anchor, Vector3 dir, Vector3 widthAxis,
        Vector3 facing, float leafLength, float aspect)
    {
        float angle = Mathf.Atan(aspect);
        float height = leafLength * Mathf.Cos(angle);
        float width = height * aspect;
        Vector3 xAxis = Mathf.Sin(angle) * dir + Mathf.Cos(angle) * widthAxis;
        Vector3 yAxis = Mathf.Cos(angle) * dir - Mathf.Sin(angle) * widthAxis;
        Vector3 normal = Vector3.Cross(xAxis, yAxis).normalized;
        if (Vector3.Dot(normal, facing) < 0f) normal = -normal;    // front face looks outward
        float twist = width * 0.22f;
        Vector3 droop = Vector3.down * leafLength * 0.10f;
        MakePatch(name, parent, anchor,
            anchor + xAxis * width - normal * twist,
            anchor + yAxis * height + normal * twist,
            anchor + xAxis * width + yAxis * height + droop, leaf, 12, 18);
    }

    private static void MakePatch(string name, Transform parent, Vector3 p00, Vector3 p10,
        Vector3 p01, Vector3 p11, Material material, int uSegments, int vSegments, bool rotateTexture = false)
    {
        var patch = new GameObject(name);
        patch.transform.SetParent(parent, true);
        Transform c00 = Corner("Corner00", patch.transform, p00);
        Transform c10 = Corner("Corner10", patch.transform, p10);
        Transform c01 = Corner("Corner01", patch.transform, p01);
        Transform c11 = Corner("Corner11", patch.transform, p11);
        var component = patch.AddComponent<S23_BilinearPatch>();
        component.corner00 = c00; component.corner10 = c10;
        component.corner01 = c01; component.corner11 = c11;
        component.uSegments = uSegments; component.vSegments = vSegments;
        component.doubleSided = true;
        component.rotateTexture90 = rotateTexture;
        patch.GetComponent<MeshRenderer>().sharedMaterial = material;
        component.Rebuild();
    }

    private static Transform Corner(string name, Transform parent, Vector3 position)
    {
        var marker = new GameObject(name);
        marker.transform.SetParent(parent, true);
        marker.transform.position = position;
        return marker.transform;
    }

    private static void CreateGround(Vector3 center, float y, float size)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.position = new Vector3(center.x, y - 0.08f, center.z);
        ground.transform.localScale = new Vector3(size, 0.12f, size);
        ground.GetComponent<Renderer>().sharedMaterial = stone;
    }

    private static void CreateCylinder(string name, Vector3 position, Vector3 scale, Material material)
    {
        var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.position = position;
        cylinder.transform.localScale = scale;
        cylinder.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void CreateOrb(string name, Vector3 position, float scale, Material material)
    {
        var orb = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        orb.transform.position = position;
        orb.transform.localScale = Vector3.one * scale;
        orb.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "S23_VertexColorOrb.asset");
        orb.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void CreateLighting()
    {
        var lightObject = new GameObject("Directional Light", typeof(Light));
        var light = lightObject.GetComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.91f, 0.73f);
        light.intensity = 1.55f;
        light.shadows = LightShadows.Soft;
        lightObject.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
        RenderSettings.ambientLight = new Color(0.43f, 0.51f, 0.51f);
    }

    private static void CreateCamera(string name, Vector3 position, Vector3 lookAt, float size)
    {
        var cameraObject = new GameObject(name, typeof(Camera));
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = size;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.75f, 0.85f, 0.84f);
        cameraObject.transform.position = position;
        cameraObject.transform.LookAt(lookAt);
    }

    private static void BuildComparisonScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateGround(Vector3.zero, -0.63f, 8f);
        CreateLighting();
        CreateOrb("Three_Separate_Materials_On_One_Mesh", new Vector3(-1.35f, 0.1f, 0f), 1.8f, toon);
        GameObject.Find("Three_Separate_Materials_On_One_Mesh").GetComponent<MeshRenderer>().sharedMaterials =
            new[] { toon, outline, vertexColor };
        CreateOrb("One_Material_Two_Passes", new Vector3(1.35f, 0.1f, 0f), 1.8f, combined);
        CreateCamera("Main Camera", new Vector3(0f, 2.2f, -7.4f), new Vector3(0f, 0.1f, 0f), 2.45f);
        EditorSceneManager.SaveScene(scene, Root + "S23_ShaderComparison.unity");
        Debug.Log("S23 shader comparison: left has three material slots on one-submesh orb; right has one combined two-pass material.");
    }
}
