using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Verification only: renders the character wrapper prefabs under neutral light (front and 3/4 view).
public static class FinalCharacterPreview
{
    public static void Render()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var l = new GameObject("L", typeof(Light)).GetComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f;
        l.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
        RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);
        var cam = new GameObject("C", typeof(Camera)).GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.25f, 0.25f, 0.3f); cam.fieldOfView = 30f;
        string[] names = { "Final_AcornMob", "Final_DJ_Usagi", "Final_Hachiware" };
        Directory.CreateDirectory("Recordings/CharPreview");
        foreach (var n in names)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Final/Prefabs/Characters/" + n + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
            float h = 0f; foreach (var r in go.GetComponentsInChildren<Renderer>()) h = Mathf.Max(h, r.bounds.max.y);
            for (int v = 0; v < 3; v++)
            {
                float a = v == 0 ? 0f : v == 1 ? 40f : 90f;
                var dir = Quaternion.Euler(12f, 180f + a, 0f) * Vector3.back;       // camera in front (+Z side)
                cam.transform.position = new Vector3(0f, h * 0.55f, 0f) + new Vector3(dir.x, -dir.y, dir.z) * h * 2.6f;
                cam.transform.LookAt(new Vector3(0f, h * 0.55f, 0f));
                var rt = new RenderTexture(600, 600, 24); cam.targetTexture = rt; cam.Render(); cam.Render();
                RenderTexture.active = rt; var t = new Texture2D(600, 600, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, 600, 600), 0, 0); t.Apply();
                File.WriteAllBytes($"Recordings/CharPreview/{n}_{v}.png", t.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
            }
            Object.DestroyImmediate(go);
        }
    }
}
