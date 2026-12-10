using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Renders still previews of Final_AcornClub from the walker camera (edit mode) into Recordings/.
public static class FinalPreview
{
    [MenuItem("Final/Render preview stills")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Final/Scenes/Final_AcornClub.unity");
        var cam = GameObject.Find("SceneWalker").GetComponentInChildren<Camera>();
        string dir = Path.GetFullPath("Recordings"); Directory.CreateDirectory(dir);
        Shot(cam, new Vector3(0f, 1.5f, -6.5f), new Vector3(0f, 1.2f, 4.5f), Path.Combine(dir, "Final_Preview_Entrance.png"));
        Shot(cam, new Vector3(1.8f, 1.5f, -0.6f), new Vector3(0f, 1.3f, 4.6f), Path.Combine(dir, "Final_Preview_Crowd.png"));
        Shot(cam, new Vector3(-6f, 5.2f, -6f), new Vector3(0f, 0.5f, 2f), Path.Combine(dir, "Final_Preview_Overview.png"));
    }

    static void Shot(Camera cam, Vector3 pos, Vector3 look, string path)
    {
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt; cam.aspect = 16f / 9f;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
    }
}
