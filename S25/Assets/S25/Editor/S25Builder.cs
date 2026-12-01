using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Builds the S25 scene from the user's own pavilion landscape:
// wave shield (click -> ring), missions A/B material, Reflection Probe (baked) and click/drag decal puddles.
public static class S25Builder
{
    const string Root = "Assets/S25/";
    const string ScenePath = Root + "S25_Landscape.unity";

    [MenuItem("S25/Build S25 scene")]
    public static void Build()
    {
        EnsureDecalFeature();
        var (original, missions) = MakeShieldMaterials();
        var puddle = AssetDatabase.LoadAssetAtPath<Material>(Root + "FromCourse/Mat_SG_Decal_Puddle.mat");
        // water is a dielectric: almost no metallic, fully smooth, dark base -> the probe reflection shows (Fresnel at low angles)
        puddle.SetColor("_PuddleColor", new Color(0.04f, 0.07f, 0.09f, 1f));
        puddle.SetFloat("_Metaliic", 0.05f);
        puddle.SetFloat("_Smoothness", 1f);
        EditorUtility.SetDirty(puddle);

        var scene = EditorSceneManager.OpenScene("Assets/S23/S23_PavilionVineCanopy.unity");
        EditorSceneManager.SaveScene(scene, ScenePath, false);
        scene = EditorSceneManager.OpenScene(ScenePath);

        GameObject shield = MakeShield(original);
        MakePuddlePainter();
        ReflectionProbe probe = MakeProbe();
        EditorSceneManager.SaveScene(scene);

        // bake the probe: only "Reflection Probe Static" objects are captured
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (r.gameObject == shield) continue;
            var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags | StaticEditorFlags.ReflectionProbeStatic);
        }
        // Generate Lighting for this scene: bakes the Reflection Probe into S25_Landscape/LightingData
        // (the scene was copied from S23, so first drop the S23 lighting data reference)
        AssetDatabase.DeleteAsset(Root + "S25_Landscape");
        Lightmapping.lightingDataAsset = null;
        bool ok = Lightmapping.Bake();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"S25 scene built. lighting baked={ok}, probe texture={probe.texture}, data={AssetDatabase.GetAssetPath(Lightmapping.lightingDataAsset)}, shield at {shield.transform.position}, bounds {shield.GetComponent<Renderer>().bounds.size}");
    }

    static void EnsureDecalFeature()
    {
        foreach (string path in new[] { "Assets/S23/Settings/PC_Renderer.asset", "Assets/S23/Settings/Mobile_Renderer.asset" })
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (data == null) continue;
            var feature = data.rendererFeatures.OfType<DecalRendererFeature>().FirstOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                feature.name = "DecalRendererFeature";
                AssetDatabase.AddObjectToAsset(feature, data);
                data.rendererFeatures.Add(feature);
            }
            // same as the course project: DBuffer, Albedo + Normal + MAOS, so the puddle's smoothness reaches lighting
            var so = new SerializedObject(feature);
            so.FindProperty("m_Settings.technique").intValue = 1;
            so.FindProperty("m_Settings.dBufferSettings.surfaceData").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            data.SetDirty();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log("S25 added Decal Renderer Feature to " + path);
        }
    }

    static (Material, Material) MakeShieldMaterials()
    {
        var source = AssetDatabase.LoadAssetAtPath<Material>(Root + "FromS24/Mat_SG_Shield.mat");
        AssetDatabase.DeleteAsset(Root + "Mat_S25_Shield_Original.mat");
        AssetDatabase.DeleteAsset(Root + "Mat_S25_Shield_Missions.mat");
        var original = new Material(source) { name = "Mat_S25_Shield_Original" };
        original.SetFloat("_Opacity", 0.5f);
        original.SetFloat("_WaveSpeed", 0.8f);    // slower than the class value (5) so the ring is visible crossing this 0.9 m shield
        original.SetFloat("_WaveWidth", 0.12f);
        AssetDatabase.CreateAsset(original, Root + "Mat_S25_Shield_Original.mat");

        var graph = AssetDatabase.LoadAssetAtPath<Shader>(Root + "SG_S25_Shield.shadergraph");
        var missions = new Material(graph) { name = "Mat_S25_Shield_Missions" };
        missions.CopyMatchingPropertiesFromMaterial(original);
        missions.SetFloat("_Opacity", 0.5f);
        missions.SetFloat("_RingLifetime", 2.0f);
        missions.renderQueue = original.renderQueue;
        AssetDatabase.CreateAsset(missions, Root + "Mat_S25_Shield_Missions.mat");
        return (original, missions);
    }

    static GameObject MakeShield(Material mat)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "FromS24/Shield.fbx");
        var shield = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(shield, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        shield.name = "S25_WaveShield";
        // beside the stepping-stone path, in view of the walker's start position
        shield.transform.position = new Vector3(1.15f, 0.8f, -10.2f);   // stands on the ground
        shield.transform.rotation = Quaternion.Euler(0f, 180f - 12f, 0f);
        var mr = shield.GetComponentInChildren<MeshRenderer>();
        mr.sharedMaterial = mat;
        GameObject meshObject = mr.gameObject;
        var col = meshObject.GetComponent<MeshCollider>();
        if (col == null) col = meshObject.AddComponent<MeshCollider>();
        col.sharedMesh = meshObject.GetComponent<MeshFilter>().sharedMesh;
        var actor = meshObject.AddComponent<Actor_SetImpactProperty>();
        var so = new SerializedObject(actor);
        so.FindProperty("targetRenderer").objectReferenceValue = mr;
        so.ApplyModifiedPropertiesWithoutUndo();
        var trigger = meshObject.AddComponent<Trigger_OnClickPoint>();
        trigger.OnClick ??= new UnityEngine.Events.UnityEvent<Vector3>();
        UnityEventTools.AddPersistentListener(trigger.OnClick, actor.Actor_SetImpact);
        return meshObject;
    }

    static void MakePuddlePainter()
    {
        var painter = new GameObject("S25_PuddlePainter");
        var spawn = painter.AddComponent<Actor_SpawnDecal>();
        spawn.DecalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "FromCourse/Decal_Puddle.prefab");
        spawn.AlignToPath = true;
        // the deck (Pavilion mesh collider) and the ground accept click and drag
        foreach (string surface in new[] { "Pavilion", "Pavilion_Stair", "Sunset Ground" })
        {
            Collider c = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).FirstOrDefault(k => k.name == surface);
            GameObject go = c ? c.gameObject : null;
            if (go == null) { Debug.LogWarning("S25 no collider on " + surface); continue; }
            var click = go.AddComponent<Trigger_OnClickSurface>();
            click.OnClick ??= new UnityEngine.Events.UnityEvent<Vector3, Vector3>();
            UnityEventTools.AddPersistentListener(click.OnClick, spawn.SpawnAt);
            var drag = go.AddComponent<Trigger_OnDragSurface>();
            drag.Spacing = 0.35f;
            drag.OnDrag ??= new UnityEngine.Events.UnityEvent<Vector3, Vector3>();
            drag.OnDragEnd ??= new UnityEngine.Events.UnityEvent();
            UnityEventTools.AddPersistentListener(drag.OnDrag, spawn.SpawnAt);
            UnityEventTools.AddPersistentListener(drag.OnDragEnd, spawn.EndPath);
        }
    }

    static ReflectionProbe MakeProbe()
    {
        var go = new GameObject("S25_ReflectionProbe_Deck");
        go.transform.position = new Vector3(-0.5f, 1.6f, -3.2f);    // over the front deck, at eye height
        var probe = go.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Baked;
        probe.size = new Vector3(7f, 5f, 8f);
        probe.boxProjection = true;
        probe.resolution = 256;
        probe.importance = 2;
        return probe;
    }
}
