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
    private static Material wood, stone, canopyA, canopyB, vine, leaf, combined, toon, outline, vertexColor;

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

    private static void ConfigureLeafTexture()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Root + "ThirdParty/Leaf_Course.png");
        if (importer == null) throw new Exception("Imported course leaf PNG missing");
        if (importer.alphaIsTransparency) return;
        importer.alphaIsTransparency = true;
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
        canopyA = MakeLit(paths[2], new Color(0.94f, 0.82f, 0.56f), 0f, 0.17f);
        canopyB = MakeLit(paths[3], new Color(0.16f, 0.57f, 0.54f), 0f, 0.23f);
        vine = MakeLit(paths[4], new Color(0.11f, 0.31f, 0.20f));
        leaf = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = paths[5] };
        AssetDatabase.CreateAsset(leaf, Root + paths[5] + ".mat");
        leaf.SetColor("_BaseColor", Color.white);
        leaf.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "ThirdParty/Leaf_Course.png"));
        leaf.SetFloat("_AlphaClip", 1f);
        leaf.SetFloat("_Cutoff", 0.4f);
        leaf.SetFloat("_Cull", 0f);
        leaf.EnableKeyword("_ALPHATEST_ON");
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
        roof.gameObject.SetActive(false);
        float groundY = bounds.min.y - 0.04f;
        CreateCanopy(pavilion.transform, roofBounds);
        CreateVines(bounds, roofBounds);
        AddGardenFillLight(bounds);
        Camera walkerCamera = GameObject.Find("Main Camera").GetComponent<Camera>();
        walkerCamera.enabled = false;
        walkerCamera.tag = "Untagged";
        Camera camera = GameObject.Find("ShotCamera").GetComponent<Camera>();
        camera.enabled = true;
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.90f;
        camera.transform.position = bounds.center + new Vector3(bounds.extents.x * 1.45f, bounds.extents.y * 1.0f, -bounds.extents.z * 1.7f);
        camera.transform.LookAt(bounds.center + Vector3.up * bounds.extents.y * 0.42f);
        EditorSceneManager.SaveScene(scene, Root + "S23_PavilionVineCanopy.unity");

        camera.transform.position = new Vector3(bounds.center.x - bounds.extents.x * 0.35f,
            groundY + bounds.extents.y * 0.8f, bounds.min.z - bounds.extents.z * 0.85f);
        camera.transform.LookAt(new Vector3(bounds.center.x - bounds.extents.x * 0.35f,
            groundY + bounds.extents.y * 0.85f, bounds.min.z + 0.2f));
        camera.orthographicSize = Mathf.Max(1.3f, bounds.extents.y * 0.95f);
        EditorSceneManager.SaveScene(scene, Root + "S23_VineLeafCloseup.unity", true);

        camera.transform.position = new Vector3(roofBounds.center.x + roofBounds.extents.x * 0.3f,
            roofBounds.min.y - Mathf.Max(0.4f, roofBounds.size.y * 0.7f), roofBounds.center.z - roofBounds.extents.z * 0.25f);
        camera.transform.LookAt(roofBounds.center + Vector3.up * roofBounds.extents.y * 0.45f);
        camera.orthographicSize = Mathf.Max(roofBounds.extents.x, roofBounds.extents.z) * 1.15f;
        EditorSceneManager.SaveScene(scene, Root + "S23_CanopyUnderside.unity", true);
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

    private static void CreateCanopy(Transform pavilion, Bounds roofBounds)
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
                (ix + iz) % 2 == 0 ? canopyA : canopyB, 20, 20);
        }
        var finial = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        finial.name = "Canopy_CentreFinial";
        finial.transform.SetParent(group.transform, true);
        finial.transform.position = new Vector3(cx, peakY + 0.07f, cz);
        finial.transform.localScale = Vector3.one * Mathf.Max(0.15f, roofBounds.size.x * 0.045f);
        finial.GetComponent<Renderer>().sharedMaterial = wood;
    }

    private static Vector3 CanopyPoint(float x, float z, float cx, float cz, float edge, float shoulder, float peak)
    {
        int inner = (Mathf.Abs(x - cx) < 0.001f ? 1 : 0) + (Mathf.Abs(z - cz) < 0.001f ? 1 : 0);
        return new Vector3(x, inner == 2 ? peak : inner == 1 ? shoulder : edge, z);
    }

    private static void CreateVines(Bounds pavilion, Bounds roof)
    {
        float baseY = pavilion.min.y + 0.2f;
        float topY = roof.min.y - 0.12f;
        var group = new GameObject("S23_Vines_Around_Existing_Pavilion");
        for (int depth = -1; depth <= 1; depth += 2)
        for (int side = -1; side <= 1; side += 2)
        {
            float x = roof.center.x + side * roof.extents.x * 0.82f;
            float z = roof.center.z + depth * roof.extents.z * 0.88f;
            var stem = new GameObject($"Vine_{depth}_{side}_SplineExtrude");
            stem.transform.SetParent(group.transform, true);
            var container = stem.AddComponent<SplineContainer>();
            var path = new Spline();
            float h = topY - baseY;
            path.Add(new float3(x, baseY, z), TangentMode.AutoSmooth);
            path.Add(new float3(x + side * 0.11f, baseY + h * 0.32f, z + depth * 0.12f), TangentMode.AutoSmooth);
            path.Add(new float3(x - side * 0.10f, baseY + h * 0.63f, z + depth * 0.07f), TangentMode.AutoSmooth);
            path.Add(new float3(x + side * 0.07f, topY, z + depth * 0.14f), TangentMode.AutoSmooth);
            container.Spline = path;
            var extrude = stem.AddComponent<SplineExtrude>();
            extrude.Container = container;
            extrude.Radius = Mathf.Max(0.035f, pavilion.size.x * 0.008f);
            extrude.Sides = 10;
            extrude.SegmentsPerUnit = 8;
            stem.GetComponent<MeshRenderer>().sharedMaterial = vine;
            extrude.Rebuild();
            for (int i = 0; i < 7; i++)
            {
                float t = (i + 0.6f) / 7.6f;
                Vector3 anchor = new Vector3(x + side * Mathf.Sin(t * 10f) * 0.11f,
                    Mathf.Lerp(baseY, topY, t), z + depth * 0.15f);
                int leafSide = i % 2 == 0 ? -side : side;
                float length = Mathf.Max(0.45f, pavilion.size.x * 0.095f);
                Vector3 tip = anchor + new Vector3(leafSide * length, 0.18f + 0.05f * i, depth * 0.15f);
                Vector3 width = new Vector3(0.03f, 0.24f, 0.06f);
                MakePatch($"Leaf_{depth}_{side}_{i}", stem.transform,
                    anchor - width * 0.5f, tip - width * 1.5f,
                    anchor + width * 0.5f, tip + width * 1.5f, leaf, 16, 8, true);
            }
        }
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

    private static void AddGardenFillLight(Bounds pavilion)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var lightObject = new GameObject($"S23_Vine_Fill_Light_{side}", typeof(Light));
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.79f, 0.91f, 0.67f);
            light.intensity = 4f;
            light.range = Mathf.Max(5f, pavilion.extents.x * 1.9f);
            light.shadows = LightShadows.None;
            lightObject.transform.position = pavilion.center + new Vector3(side * pavilion.extents.x * 0.6f,
                pavilion.extents.y * 0.42f, -pavilion.extents.z * 0.9f);
        }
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
