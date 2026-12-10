using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Verification only: all character prefabs in a row, front view, to compare sizes.
public static class FinalLineup
{
    public static void Render()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var l = new GameObject("L", typeof(Light)).GetComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(30f, 180f, 0f);
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
        var paths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Final/Prefabs/Characters" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
        float x = 0f;
        foreach (var p in paths)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
            go.transform.position = new Vector3(x, 0f, 0f); x += 1.15f;
        }
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.localScale = new Vector3(3f, 1f, 1f); floor.transform.position = new Vector3(x / 2f, 0f, 0f);
        var cam = new GameObject("C", typeof(Camera)).GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.22f, 0.22f, 0.27f); cam.orthographic = true; cam.orthographicSize = 1.1f;
        cam.transform.position = new Vector3((x - 1.15f) / 2f, 0.9f, 6f); cam.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var rt = new RenderTexture(2400, 600, 24); cam.targetTexture = rt; cam.aspect = 4f; cam.Render(); cam.Render();
        RenderTexture.active = rt; var t = new Texture2D(2400, 600, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 2400, 600), 0, 0); t.Apply();
        Directory.CreateDirectory("Recordings/CharPreview"); File.WriteAllBytes("Recordings/CharPreview/Lineup.png", t.EncodeToPNG());
        Debug.Log("[Lineup] " + string.Join(", ", paths.Select(Path.GetFileNameWithoutExtension)));
    }
}
