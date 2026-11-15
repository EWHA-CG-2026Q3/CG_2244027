using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class S20AbsSceneBuilder
{
    private const string Root = "Assets/S20_Abs";
    private const string ScenePath = Root + "/S20_MyToonRimAbs.unity";

    [MenuItem("S20 Abs/Build scene")]
    public static void Build()
    {
        AssetDatabase.Refresh();
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/S20_MyToonRimAbs.shader");
        if (shader == null || !shader.isSupported)
            throw new InvalidOperationException("S20 toon and rim shader did not import.");

        Material toon = MakeMaterial(Root + "/Mat_S20_MyToonRimAbs.mat", shader);
        toon.SetColor("_BaseColor", new Color(0.20f, 0.34f, 0.78f, 1));
        toon.SetFloat("_Ambient", 0.18f);
        toon.SetColor("_SpecularColor", new Color(1f, 0.93f, 0.68f, 1));
        toon.SetFloat("_Shininess", 12f);
        toon.SetColor("_RimColor", new Color(0.25f, 0.9f, 0.88f, 1));
        toon.SetFloat("_RimThreshold", 0.28f);
        EditorUtility.SetDirty(toon);

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) throw new InvalidOperationException("URP Lit shader is unavailable.");
        Material floorMaterial = MakeMaterial(Root + "/Mat_S20_ShadowFloor.mat", litShader);
        floorMaterial.SetColor("_BaseColor", new Color(0.36f, 0.39f, 0.47f, 1));
        floorMaterial.SetFloat("_Smoothness", 0.05f);
        EditorUtility.SetDirty(floorMaterial);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.27f, 0.29f, 0.37f, 1);

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Shadow_Floor";
        floor.transform.position = new Vector3(0f, -0.025f, 0.6f);
        floor.transform.localScale = new Vector3(1f, 1f, 0.8f);
        floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

        GameObject diamond = new GameObject("S19_FacetedDiamond");
        diamond.transform.position = new Vector3(-2.4f, 0.02f, -0.2f);
        diamond.transform.localScale = Vector3.one * 1.7f;
        diamond.transform.rotation = Quaternion.Euler(0f, -28f, 0f);
        diamond.AddComponent<MeshFilter>();
        diamond.AddComponent<MeshRenderer>();
        diamond.AddComponent<S19_DiamondMesh_Faceted>();
        diamond.GetComponent<MeshRenderer>().sharedMaterial = toon;
        diamond.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        diamond.GetComponent<MeshRenderer>().receiveShadows = true;

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "Sphere";
        sphere.transform.position = new Vector3(1.45f, 0.91f, 0.1f);
        sphere.transform.localScale = Vector3.one * 1.8f;
        sphere.GetComponent<Renderer>().sharedMaterial = toon;
        sphere.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
        sphere.GetComponent<Renderer>().receiveShadows = true;

        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.94f, 0.84f, 1);
        light.intensity = 1.35f;
        light.shadows = LightShadows.Hard;
        light.shadowStrength = 1f;
        lightObject.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        RenderSettings.sun = light;

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.045f, 0.07f, 0.12f, 1);
        camera.orthographic = true;
        camera.orthographicSize = 2.15f;
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 50f;
        cameraObject.transform.position = new Vector3(0f, 2.5f, -7.4f);
        cameraObject.transform.LookAt(new Vector3(0f, 0.82f, 0.25f));

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "S20 Toon Rim Abs";
        AssetDatabase.SaveAssets();
        Debug.Log("S20 Abs scene built with faceted S19 diamond, sphere, toon-rim shader and shadow floor.");
    }

    [MenuItem("S20 Abs/Verify scene")]
    public static void Verify()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Material diamond = GameObject.Find("S19_FacetedDiamond")?.GetComponent<Renderer>()?.sharedMaterial;
        Material sphere = GameObject.Find("Sphere")?.GetComponent<Renderer>()?.sharedMaterial;
        if (diamond == null || sphere != diamond || diamond.shader.name != "CG/S20_MyToonRimAbs")
            throw new InvalidOperationException("The diamond and sphere must share the S20 material.");
        if (GameObject.Find("S19_FacetedDiamond")?.GetComponent<MeshFilter>()?.sharedMesh == null)
            throw new InvalidOperationException("Faceted diamond mesh was not generated.");
        if (GameObject.Find("Directional Light")?.GetComponent<Light>()?.shadows == LightShadows.None)
            throw new InvalidOperationException("The directional light must cast shadows.");
        Debug.Log("S20 Abs verified: shared toon-rim material, generated faceted mesh, and shadow-casting light.");
    }

    private static Material MakeMaterial(string path, Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        return material;
    }
}
