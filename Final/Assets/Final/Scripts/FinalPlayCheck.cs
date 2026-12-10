using System.Collections;
using System.IO;
using UnityEngine;

// Verification only (added at runtime by the editor FinalPlayCheckRunner): starts the club music like pressing E,
// then saves frames of the lights, VFX, decal, camera path and name tags.
public class FinalPlayCheck : MonoBehaviour
{
    public string outDir;
    public static bool Done;

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var walker = FindFirstObjectByType<SceneWalker>(); walker.enabled = false;
        var cam = walker.cameraTransform.GetComponent<Camera>();
        var music = FindFirstObjectByType<ClubMusic>();
        yield return new WaitForSeconds(1f);
        Shot(cam, new Vector3(0f, 1.6f, -5.5f), new Vector3(0f, 1.6f, 4.5f), "Play_01_MusicOff.png");
        music.Play();                                   // same call DJBooth makes on E
        yield return new WaitForSeconds(4f);
        Shot(cam, new Vector3(0f, 1.6f, -5.5f), new Vector3(0f, 1.8f, 4.5f), "Play_02_MusicOn_Lights.png");
        yield return new WaitForSeconds(1.3f);
        Shot(cam, new Vector3(-2.5f, 1.9f, -3.5f), new Vector3(0.5f, 2.2f, 4f), "Play_03_Lights_VFX.png");
        Shot(cam, new Vector3(0f, 2.6f, -1.6f), new Vector3(0f, 0f, 1.6f), "Play_04_Decal.png");
        var acorn = GameObject.Find("DJ_Acorn").transform;
        Shot(cam, acorn.position + new Vector3(0.9f, 0.5f, -1.4f), acorn.position, "Play_05_DJ_Acorn.png");
        NameTag.SetAllVisible(true);
        yield return null;
        Shot(cam, new Vector3(0f, 2.2f, -6.5f), new Vector3(0f, 1.8f, 3f), "Play_06_NameTags.png");
        NameTag.SetAllVisible(false);
        // camera path: sample the path camera at three points
        var path = FindFirstObjectByType<SplineCameraPath>();
        var pc = path.pathCamera;
        for (int i = 0; i < 3; i++)
        {
            float t = 0.15f + i * 0.3f;
            pc.transform.position = path.path.EvaluatePosition(t);
            pc.transform.LookAt(GameObject.Find("DJ_StandPoint").transform.position + Vector3.up);
            Shot(pc, pc.transform.position, pc.transform.position + pc.transform.forward, $"Play_07_Path_{i}.png");
        }
        Done = true;
    }

    void Shot(Camera cam, Vector3 pos, Vector3 look, string file)
    {
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
        var rt = RenderTexture.GetTemporary(1600, 900, 24);
        var prev = cam.targetTexture; bool en = cam.enabled;
        cam.targetTexture = rt; cam.aspect = 16f / 9f;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        Directory.CreateDirectory(outDir);
        File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
        cam.targetTexture = prev; cam.ResetAspect(); RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt); Destroy(tex);
    }
}
