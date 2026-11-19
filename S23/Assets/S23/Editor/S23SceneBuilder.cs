using System;
using System.IO;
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
    private const string PavilionModel = Root + "ThirdParty/Pavilion.FBX";
    private static Material wood, stone, canopyA, canopyB, vine, leaf, combined, toon, outline, vertexColor;

    [MenuItem("S23/Build all scenes")]
    public static void Build()
    {
        MakeTexture();
        MakeMaterials();
        MakeOrbMesh();
        BuildMainScene();
        BuildComparisonScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("S23 scenes built: spline extrude vines, textured bilinear leaves, double-sided pavilion canopy, and shader comparison.");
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
        leaf = MakeLit(paths[5], Color.white, 0f, 0.18f);
        leaf.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "S23_LeafVeins.png"));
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

    private static void MakeTexture()
    {
        const int w = 512, h = 256;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
            float halfWidth = 0.46f * Mathf.Pow(Mathf.Sin(Mathf.PI * u), 0.8f);
            float distance = Mathf.Abs(v - 0.5f);
            float alpha = Mathf.Clamp01((halfWidth - distance) * 24f);
            float vein = Mathf.Exp(-Mathf.Pow((v - 0.5f) * 80f, 2f));
            float sideVein = Mathf.Exp(-Mathf.Pow(Mathf.Sin((u * 13f + distance * 10f) * Mathf.PI) * 15f, 2f)) * 0.25f;
            float shade = 0.72f + 0.22f * (1f - distance) + 0.06f * Mathf.Sin(u * 28f);
            Color color = Color.Lerp(new Color(0.10f, 0.38f, 0.18f), new Color(0.40f, 0.72f, 0.29f), u);
            color *= shade + 0.42f * vein + sideVein;
            color.a = alpha;
            pixels[y * w + x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(Root + "S23_LeafVeins.png", texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(Root + "S23_LeafVeins.png", ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Root + "S23_LeafVeins.png");
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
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
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(PavilionModel);
        if (!source) throw new Exception("Missing Pavilion.FBX");
        var pavilion = (GameObject)PrefabUtility.InstantiatePrefab(source);
        pavilion.name = "Pavilion";
        Bounds initial = AllBounds(pavilion);
        float span = Mathf.Max(initial.size.x, initial.size.z);
        pavilion.transform.localScale *= 5.8f / span;
        Bounds bounds = AllBounds(pavilion);

        Transform roof = FindChild(pavilion.transform, "Pavilion_Roof");
        if (!roof) throw new Exception("Pavilion_Roof not found in FBX hierarchy");
        Bounds roofBounds = roof.GetComponent<Renderer>().bounds;
        roof.gameObject.SetActive(false);
        foreach (Renderer renderer in pavilion.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterial = renderer.name.Contains("Stair") ? stone : wood;

        float groundY = bounds.min.y - 0.04f;
        CreateGround(bounds.center, groundY, 14f);
        CreateCanopy(pavilion.transform, roofBounds);
        CreateVines(bounds, roofBounds);
        CreateOrb("Combined_ToonOutlineVertexColor", new Vector3(bounds.center.x, groundY + 0.92f, bounds.min.z - 1.35f), 1.25f, combined);
        CreateCylinder("Orb_Pedestal", new Vector3(bounds.center.x, groundY + 0.22f, bounds.min.z - 1.35f), new Vector3(0.9f, 0.22f, 0.9f), stone);
        CreateLighting();
        CreateCamera("Main Camera", bounds.center + new Vector3(8.2f, 5.7f, -10f), bounds.center + Vector3.up * bounds.extents.y * 0.7f, 5.4f);
        EditorSceneManager.SaveScene(scene, Root + "S23_PavilionVineCanopy.unity");

        Camera camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
        camera.transform.position = new Vector3(bounds.center.x - 0.9f, groundY + 1.65f, bounds.min.z - 4.5f);
        camera.transform.LookAt(new Vector3(bounds.center.x - 0.9f, groundY + 1.25f, bounds.min.z + 0.05f));
        camera.orthographicSize = 1.85f;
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
        float frontZ = pavilion.min.z - 0.14f;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = pavilion.center.x + side * pavilion.extents.x * 0.62f;
            var stem = new GameObject(side < 0 ? "Vine_Left_SplineExtrude" : "Vine_Right_SplineExtrude");
            var container = stem.AddComponent<SplineContainer>();
            var path = new Spline();
            float h = topY - baseY;
            path.Add(new float3(x, baseY, frontZ), TangentMode.AutoSmooth);
            path.Add(new float3(x + side * 0.11f, baseY + h * 0.32f, frontZ - 0.12f), TangentMode.AutoSmooth);
            path.Add(new float3(x - side * 0.10f, baseY + h * 0.63f, frontZ - 0.07f), TangentMode.AutoSmooth);
            path.Add(new float3(x + side * 0.07f, topY, frontZ - 0.14f), TangentMode.AutoSmooth);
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
                    Mathf.Lerp(baseY, topY, t), frontZ - 0.15f);
                int leafSide = i % 2 == 0 ? -side : side;
                float length = Mathf.Max(0.45f, pavilion.size.x * 0.095f);
                Vector3 tip = anchor + new Vector3(leafSide * length, 0.18f + 0.05f * i, -0.15f);
                Vector3 width = new Vector3(0.03f, 0.24f, 0.06f);
                MakePatch($"Leaf_{side}_{i}", stem.transform,
                    anchor - width * 0.5f, tip - width * 1.5f,
                    anchor + width * 0.5f, tip + width * 1.5f, leaf, 16, 8);
            }
        }
    }

    private static void MakePatch(string name, Transform parent, Vector3 p00, Vector3 p10,
        Vector3 p01, Vector3 p11, Material material, int uSegments, int vSegments)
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
